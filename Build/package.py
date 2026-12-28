"""Build an allowlisted KK install zip and re-open its nested zipmod for QA."""
from argparse import ArgumentParser
from hashlib import sha256
from io import BytesIO
import json
from pathlib import Path
from zipfile import ZipFile, ZipInfo, ZIP_STORED, ZIP_DEFLATED
from stage import BASE, BUNDLE, VERSION, require, put
from audit import check_bundle
from presets import manifest

STEM=f"lilToon_KK_v{VERSION}-test"
MOD=STEM+".zipmod"
DLL=("LilToon.KK.Runtime.dll","KK_LilToon.dll")
PLUGIN="BepInEx/plugins/LilToonKK/"
MOD_PATH="mods/"+MOD
EXPECTED={MOD_PATH,"README.zh-CN.md","LICENSE",*(PLUGIN+d for d in DLL)}
INNER={"manifest.xml","abdata/"+BUNDLE}


def digest(data):
    return sha256(data).hexdigest()


def archive(files,store=()):
    buf=BytesIO()
    with ZipFile(buf,"w") as z:
        for name,content in sorted(files.items()):
            require(not name.startswith("/") and ".." not in name.split("/") and "\\" not in name and ":" not in name, name)
            info=ZipInfo(name,(2026,1,1,0,0,0))
            info.create_system=3
            info.external_attr=0o100644<<16
            z.writestr(info,content,compress_type=ZIP_STORED if name in store else ZIP_DEFLATED,compresslevel=6)
    return buf.getvalue()


def read(data,expected):
    with ZipFile(BytesIO(data)) as z:
        require(len(z.namelist())==len(expected) and set(z.namelist())==expected,"Archive has missing or additional files")
        require(z.testzip() is None,"Bad archive CRC")
        if INNER==expected:
            require(z.getinfo("abdata/"+BUNDLE).compress_type==ZIP_STORED,"Sideloader requires stored AB")
        return {name:z.read(name) for name in z.namelist()}


def unpack(path,build):
    package=path.read_bytes()
    outer=read(package,EXPECTED)
    inner=read(outer[MOD_PATH],INNER)
    payload={d:outer[PLUGIN+d] for d in DLL}
    payload.update({"manifest.xml":inner["manifest.xml"],"liltoon.unity3d":inner["abdata/"+BUNDLE]})
    for key,data in payload.items():
        expected=manifest(build) if key=="manifest.xml" else (build/key).read_bytes()
        require(data==expected,"Build mismatch "+key)
    for key in ("README.zh-CN.md","LICENSE"):
        require(outer[key]==(BASE/key).read_bytes(),"Document mismatch "+key)
    payload[MOD]=outer[MOD_PATH]
    checks={key:digest(data) for key,data in payload.items()}
    checks[path.name]=digest(package)
    return payload,checks


def scratch(path):
    path=path.resolve()
    require(not any(p.lower() in {"abdata","assets","bepinex","mods","userdata","charastudio_data","koikatu_data"}
                    for p in path.parts),"Refusing game or project assets")
    require(not path.exists() or (path/".ltkk-qa").is_file(),"New or marked QA directory only")
    put(path/".ltkk-qa","Local isolated tests\n")
    return path


def exercise(build,dest):
    """Collect the checked content for the isolated Sideloader/ME player."""
    audit=json.loads((build/"audit.json").read_bytes())
    require(audit["sha256"]==digest((build/"liltoon.unity3d").read_bytes()),"Bundle changed")
    dest=scratch(dest)
    files={"manifest.xml":manifest(build),"abdata/"+BUNDLE:(build/"liltoon.unity3d").read_bytes()}
    mod=archive(files,{"abdata/"+BUNDLE})
    outer={PLUGIN+name:(build/name).read_bytes() for name in DLL}
    outer.update({MOD_PATH:mod,"README.zh-CN.md":(BASE/"README.zh-CN.md").read_bytes(),"LICENSE":(BASE/"LICENSE").read_bytes()})
    install=dest/(STEM+".zip")
    put(install,archive(outer,{MOD_PATH}))
    payload,checks=unpack(install,build)
    # The test harness compiles against the extracted DLL and streams the
    # actual zipmod through Sideloader; no development folder on that path.
    for name,data in payload.items():
        put(dest/name,data)
    put(dest/"hashes.json",json.dumps(checks,sort_keys=True,indent=2)+"\n")
    print("Verified",install.name,install.stat().st_size,checks[install.name])


def sources(root,build):
    origin=json.loads((build/"origin.json").read_bytes())
    game=root/"Assets/Mods/liltoon"
    files=sorted((game/"Shader/Includes").glob("*.cginc"))+sorted((game/"Shader").glob("*.shader"))
    files+=sorted((BASE/"Shaders").glob("*.cginc"))+[BASE/"Runtime/Layout.cs",BASE/"Build/Editor/Port.cs",BASE/"Build/stage.py"]
    require({p.name:digest(p.read_bytes()) for p in files}==origin["files"] and
            digest(b"".join(p.read_bytes() for p in files))==origin["digest"],"Rebuild from current inputs first")
    checks=json.loads((build/"checks.json").read_bytes())
    require(checks["hashes"]["helpers"].lower()==digest((BASE/"Inputs/ltkkpack.unity3d").read_bytes()),"stale embedded helper")
    require(digest((root/"Build/LightAB83/lilToon_KKS_v1.0.5.zipmod").read_bytes())==
            "5e0b66272affeffb021dd3c3296a1875a124a9ad36d5188406f4201e74cba9cf","reference changed")
    return origin


if __name__=="__main__":
    ap=ArgumentParser()
    ap.add_argument("root",type=Path)
    ap.add_argument("build",type=Path)
    ap.add_argument("dest",type=Path)
    args=ap.parse_args()
    root=args.root.resolve()
    build=args.build.resolve()
    sources(root,build)
    check_bundle(root,build)
    exercise(build,args.dest)
