"""Audit Unity 5.6 D3D11 bindings and executable instructions, not shader source."""
from pathlib import Path
import collections
import csv
import hashlib
import json
import re
import struct
import sys

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "CodexBridge/Dependencies/BSDFBuildAudit-1.25.4"))
import UnityPy
import lz4.block


def check(ok, label):
    if not ok:
        raise ValueError(label)


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def dumpcsv(path, rows):
    with path.open("w", encoding="utf-8-sig", newline="") as out:
        writer = csv.DictWriter(out, fieldnames=list(rows[0]))
        writer.writeheader()
        writer.writerows(rows)


def dxbc(shader):
    # The 5.6 bundle has one compressed subprogram table per target platform.
    i = shader["platforms"].index(4)
    start = shader["offsets"][i]
    size = shader["compressedLengths"][i]
    raw = lz4.block.decompress(bytes(shader["compressedBlob"][start:start+size]),
                               uncompressed_size=shader["decompressedLengths"][i])
    blobs = {}
    for index in range(struct.unpack_from("<I", raw)[0]):
        offset, length = struct.unpack_from("<II", raw, 4 + index * 8)
        pos = raw.find(b"DXBC", offset, offset+length)
        if pos < 0:
            continue
        nchunks = struct.unpack_from("<I", raw, pos+28)[0]
        for ci in range(nchunks):
            ptr = pos + struct.unpack_from("<I", raw, pos + 32 + ci*4)[0]
            tag, nbytes = struct.unpack_from("<4sI", raw, ptr)
            if tag not in (b"SHDR", b"SHEX"):
                continue
            words = struct.unpack_from("<%dI" % (nbytes//4), raw, ptr+8)
            check(words[1] == len(words), "Unexpected D3D token count")
            textures, samplers, ops = [], [], collections.Counter()
            ix = 2
            while ix < len(words):
                op = words[ix] & 2047
                step = (words[ix] >> 24) & 127 if op != 53 else words[ix+1]
                check(step and ix+step <= len(words), "Invalid D3D instruction")
                ops[op] += 1
                if op == 88:
                    textures.append(words[ix+2])
                if op == 90:
                    samplers.append(words[ix+2])
                ix += step
            blobs[index] = (words[0] >> 16, sorted(textures), sorted(samplers), ops)
    return blobs


def audit(work, destination):
    folder = work / "P0-Project/Bundles"
    bundle = folder / "p0.unity3d"
    baseline = folder / "featurecheck.unity3d"
    expected = {"Full": (2, 2), "Hybrid": (4, 4), "Selective": (28, 6),
                "Limit": (32, 16), "Mixed": (8, 8), "Sparse": (2, 2)}
    checked, rows, details = set(), [], {}
    names = {"_P%02d" % i for i in range(64)}
    for obj in UnityPy.load(str(bundle)).objects:
        if obj.type.name != "Shader":
            continue
        a = obj.read_typetree()
        programs = dxbc(a)
        shader = a["m_ParsedForm"]
        name = shader["m_Name"].split("/")[-1]
        props = shader["m_PropInfo"]["m_Props"]
        public = {p["m_Name"] for p in props if not p["m_Flags"] & 1 and p["m_Type"] == 4
                  and p["m_DefTexture"]["m_TexDim"] == 2}
        arrays = {p["m_Name"] for p in props if p["m_Flags"] & 1 and p["m_Type"] == 4
                  and p["m_DefTexture"]["m_TexDim"] == 5}
        if name in expected or name in {"Direct", "MixedDirect"}:
            check(public == names, name+" public interface")
        details[name] = {"public": sorted(public), "arrays": sorted(arrays), "fragment": {}}
        for sub in shader["m_SubShaders"]:
            for p in sub["m_Passes"]:
                label = p["m_State"]["m_Name"]
                ids = {v:k for k,v in p["m_NameIndices"]}
                for f in p["progFragment"]["m_SubPrograms"]:
                    ty, tx, sp, ops = programs[f["m_BlobIndex"]]
                    bindings = {t["m_Index"]:ids[t["m_NameIndex"]] for t in f["m_TextureParams"]}
                    check(ty == 0 and sorted(bindings) == tx, name+" "+label+" Unity vs DXBC")
                    st = {ids[v["m_NameIndex"]] for cb in f["m_ConstantBuffers"] for v in cb["m_VectorParams"]
                          if re.fullmatch(r"_P\d\d_ST",ids[v["m_NameIndex"]])}
                    check(len(tx) <= 32 and len(sp) <= 16, name+" "+label+" limits")
                    if label == "SUM64":
                        check(st == {n+"_ST" for n in names}, name+" independent ST")
                        check((len(tx),len(sp)) == expected[name] and ops[69] == 64, name+" actual resources or samples")
                        check(arrays <= set(bindings.values()), name+" unused array")
                        checked.add(name)
                    details[name]["fragment"][label] = {"textures":bindings,"samplerRegisters":sp,"ST":sorted(st)}
                    rows.append(dict(shader=name, fragment=label, blob=f["m_BlobIndex"],
                                     public2D=len(public), hiddenArrays=len(arrays), st=len(st),
                                     textures=len(tx), samplers=len(sp), sample=ops[69],
                                     sample_l=ops[72], ld=ops[45]))
    check(checked == set(expected), "Missing SUM64 program")
    dumpcsv(destination/"dxbc.csv",sorted(rows,key=lambda row:(row["shader"],row["fragment"])))
    result = {"SHA256": {file.name:sha(file) for file in (bundle,baseline)}, "shaders":details}
    (destination/"bindings.json").write_text(json.dumps(result,indent=2,sort_keys=True)+"\n",encoding="utf-8")
    return result["SHA256"]


if __name__ == "__main__":
    target = Path(sys.argv[2])
    target.mkdir(parents=True, exist_ok=True)
    print(audit(Path(sys.argv[1]),target))
