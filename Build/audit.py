"""Audit the shipped 5.6 BRP programs, including the passes shared by Hair."""
from argparse import ArgumentParser
from collections import Counter
import csv
from hashlib import sha256
from itertools import product
import json
from pathlib import Path
import sys
from xml.etree import ElementTree as ET
from zipfile import ZipFile

from stage import BUNDLE, VERSION, require, put

STAGES = ("Fragment","Vertex","Geometry","Hull","Domain")
FOG = ("","FOG_LINEAR","FOG_EXP","FOG_EXP2")
ADD = ("POINT","DIRECTIONAL","SPOT","POINT_COOKIE","DIRECTIONAL_COOKIE","SHADOWS_DEPTH SPOT",
       "SHADOWS_DEPTH SHADOWS_SOFT SPOT","DIRECTIONAL SHADOWS_SCREEN","DIRECTIONAL_COOKIE SHADOWS_SCREEN",
       "POINT SHADOWS_CUBE","POINT SHADOWS_CUBE SHADOWS_SOFT","POINT_COOKIE SHADOWS_CUBE",
       "POINT_COOKIE SHADOWS_CUBE SHADOWS_SOFT")


def combinations(shader,name,stage):
    if name.startswith("DEPTH"):
        axes=[("",)]
    elif name.startswith("SHADOW_CASTER"):
        axes=[("SHADOWS_CUBE","SHADOWS_DEPTH")]
    elif name.startswith("FORWARD_ADD"):
        axes=[ADD,FOG]
    elif stage=="Geometry":
        # 5.6 shares the shadowed GS across fog states. VS/PS keep all combinations.
        return {frozenset(("DIRECTIONAL "+k).split()) for k in (*FOG,"SHADOWS_SCREEN")}
    else:
        axes=[FOG,("DIRECTIONAL","DIRECTIONAL SHADOWS_SCREEN")]
        if stage=="Vertex":
            axes.append(("","VERTEXLIGHT_ON"))
        if name in ("FORWARD","FORWARD_EYE","FORWARD_BACK") and "Lite" not in shader:
            axes.extend([("","UNITY_SPECCUBE_BOX_PROJECTION"),("","UNITY_SPECCUBE_BLENDING")])
    return {frozenset(" ".join(c).split()) for c in product(*axes)}


def shape(sh):
    return {p["m_Name"]:p for p in sh["m_PropInfo"]["m_Props"]}


def active(p):
    return [s for s in STAGES if p["prog"+s]["m_SubPrograms"]]


def state(p):
    if p["m_Type"]!=0:
        return (p["m_Type"],p["m_UseName"],p["m_TextureName"])
    d=dict(p["m_State"])
    for key in ("gpuProgramID","zClip"):
        d.pop(key,None)
    d["m_Tags"]={k:v for k,v in d["m_Tags"]["tags"] if k!="SHADOWSUPPORT"}
    return (0,active(p),d)


def resources(p,stage):
    ids={i:k for k,i in p["m_NameIndices"]}
    return {ids[t["m_NameIndex"]] for v in p["prog"+stage]["m_SubPrograms"] for t in v["m_TextureParams"]}


def programs(name,raw,old,routes,dxbc):
    sh=raw["m_ParsedForm"]
    a,b=sh["m_SubShaders"][0],old["m_SubShaders"][0]
    expected=dict(b["m_Tags"]["tags"])
    if name=="lilToonKKSHairFront":
        require(expected["QUEUE"]=="AlphaTest+25","KKS front queue")
        expected["QUEUE"]="Transparent-150"
    require(dict(a["m_Tags"]["tags"])==expected,name+" subshader")
    require(len(a["m_Passes"])==len(b["m_Passes"]),name+" pass count")
    require(raw["platforms"]==[4],name+" not D3D11")
    props={k for k,v in shape(old).items() if v["m_Type"]==4}
    shaders=dxbc(raw)
    all_ids=set()
    records=[]
    for p,ref in zip(a["m_Passes"],b["m_Passes"]):
        pn=p["m_State"]["m_Name"]
        label=name+"/"+pn
        required=state(ref)
        if name=="lilToonKKSHairFront" and ref["m_Type"]==0:
            # Unity also emits the inherited SubShader queue into owned passes.
            tags=required[2]["m_Tags"]
            require(tags["QUEUE"]=="AlphaTest+25",label+" KKS inherited queue")
            tags["QUEUE"]=expected["QUEUE"]
        require(state(p)==required,label+" pass states or stages differ")
        if p["m_Type"]==1:
            records.append({"use":p["m_UseName"]})
            continue
        if p["m_Type"]==2:
            records.append({"grab":p["m_TextureName"]})
            continue
        ids={i:k for k,i in p["m_NameIndices"]}
        stats=dict(name=pn,bindings=0,samplers=0,stages=0,variants=0,source=set(),direct=set())
        for stage in active(p):
            who=label+" "+stage
            subs=p["prog"+stage]["m_SubPrograms"]
            actual={frozenset(ids[k] for k in s["m_KeywordIndices"]) for s in subs}
            wanted=combinations(name,pn,stage)
            require(actual==wanted and len(subs)==len(wanted),
                    who+" keyword combinations "+str((len(actual),len(wanted),list(actual^wanted)[:2])))
            orig=resources(ref,stage)&props
            direct=resources(p,stage)&props
            require(direct==orig-routes.keys(),who+" direct mismatch "+str(direct^(orig-routes.keys())))
            stats["source"]|=orig
            stats["direct"]|=direct
            stats["stages"]+=1
            stats["variants"]+=len(subs)
            route_ids={"_LTKKIndex"+str(routes[k]//4) for k in orig if k in routes}
            for sub in subs:
                index=sub["m_BlobIndex"]
                all_ids.add(index)
                require(index in shaders,who+" missing DXBC")
                kind,tex,sam,ops=shaders[index]
                require(kind==STAGES.index(stage) and ops,who+" wrong DXBC stage")
                require(len(tex)<=32 and (not tex or max(tex)<32),who+" texture overflow")
                require(len(sam)<=16 and (not sam or max(sam)<16),who+" sampler overflow")
                binds=sub["m_TextureParams"]
                require(sorted(t["m_Index"] for t in binds)==tex,who+" SRVs")
                require(sorted({t["m_SamplerIndex"] for t in binds if 0<=t["m_SamplerIndex"]<65535})==sam,who+" samplers")
                if route_ids:
                    cb={ids[i["m_NameIndex"]] for block in sub["m_ConstantBuffers"] for i in block["m_VectorParams"]}
                    require(route_ids<=cb,who+" missing routes "+str(route_ids-cb))
                    arrays={ids[t["m_NameIndex"]] for t in binds if ids[t["m_NameIndex"]].startswith("_LTKKPage")}
                    require(len(arrays)>=7,who+" missing dynamic arrays")
                stats["bindings"]=max(stats["bindings"],len(tex))
                stats["samplers"]=max(stats["samplers"],len(sam))
        records.append(stats)
    require(all_ids==set(shaders),name+" unreferenced code")
    return records,len(all_ids)


def defaults(m,entry,textures):
    name=entry["name"]
    require(m["m_Name"]=="m_"+name and m["m_CustomRenderQueue"]==entry["queue"],name+" template")
    saved=m["m_SavedProperties"]
    for section,key in (("floats","m_Floats"),("colors","m_Colors")):
        values=dict(saved[key])
        for field in entry[section]:
            k=field["key"]
            x,y=field["value"],values[k]
            if isinstance(x,dict):
                require(all(abs(x[c]-y[c])<=1e-5 for c in x),name+" color "+k)
            else:
                require(abs(x-y)<=1e-5,name+" float "+k)
    maps=dict(saved["m_TexEnvs"])
    for t in entry["textures"]:
        k=t["key"]
        v=maps[k]
        require(v["m_Offset"]==t["offset"] and v["m_Scale"]==t["scale"],name+" ST "+k)
        tid=v["m_Texture"]["m_PathID"]
        require((textures[tid] if tid else "")==t["source"],name+" default "+k)


def check_bundle(root,build):
    sys.path.insert(0,str(root/"Tools/LilToonP0"))
    from Audit import UnityPy,dxbc,dumpcsv
    origin=json.loads((build/"origin.json").read_bytes())
    require(not origin["quick"] and origin["version"]==VERSION,"Not a full build")
    checks=json.loads((build/"checks.json").read_bytes())
    for key in ["LilToon.KK.Runtime","KK_LilToon"]:
        require(sha256((build/(key+".dll")).read_bytes()).hexdigest().upper()==checks["hashes"][key],"Mismatched runtime")
    require(checks["plugins"][0]["version"]==VERSION,"plugin version")
    log=(build/"build.log").read_text(errors="replace")
    require("[P2] Build PASS shaders=30" in log and all(b not in log for b in (
            "Shader error in","Shader warning in","Crash!!!","Exception:","more than 32 textures","error CS")),"build log")
    manifest=ET.parse(build/"manifest.xml")
    require(manifest.findtext("guid")=="tom.lilToon.KK" and manifest.findtext("game")=="Koikatu"
            and manifest.findtext("version")==VERSION,"manifest identity")
    entries={e.get("Name"):e for e in manifest.findall("MaterialEditor/Shader")}
    source=root/"Build/LightAB83/lilToon_KKS_v1.0.5.zipmod"
    with ZipFile(source) as z:
        src=UnityPy.load(z.read("abdata/"+BUNDLE))
        original=ET.fromstring(z.read("manifest.xml"))
    old={}
    for o in src.objects:
        if o.type.name=="Shader":
            sh=o.read_typetree()["m_ParsedForm"]
            if sh["m_Name"] in entries:old[sh["m_Name"]]=sh
    require(len(entries)==len(old)==30,"missing KKS shaders")
    skipped=Counter()
    for e in original.findall("MaterialEditor/Shader"):
        other=entries[e.get("Name")]
        expected=[]
        for prop in e:
            if prop.get("Name").endswith("ZClip"):
                skipped[prop.get("Name")]+=1
            else:
                expected.append(prop.attrib)
        require(e.attrib==other.attrib and expected==[p.attrib for p in other],e.get("Name")+" XML drift")
    layouts={"Main":{},"Skin":{},"Direct":{}}
    for slot in csv.DictReader((build/"slots.csv").read_text().splitlines()):
        layouts[slot["profile"]][slot["name"]]=int(slot["index"])
    temp=json.loads((build/"defaults.json").read_bytes())
    templates={m["name"]:m for m in temp["entries"]}
    raw=build/"liltoon.unity3d"
    u=UnityPy.load(str(raw))
    require(str(u.assets[0].unity_version)=="5.6.2f1","engine version")
    objs={o.path_id:o for o in u.objects}
    def data(kind):
        return {i:o.read_typetree() for i,o in objs.items() if o.type.name==kind}
    ab=next(iter(data("AssetBundle").values()))
    require(ab["m_Name"]==BUNDLE and not ab["m_Dependencies"],"bundle paths")
    textures={i:t["m_Name"] for i,t in data("Texture2D").items()}
    require(sorted(textures.values())==["LiquidNormalPacked","LiquidPatternRG"],"liquid defaults")
    prefabs={Path(k).stem:v["asset"]["m_PathID"] for k,v in ab["m_Container"] if k.endswith(".prefab")}
    renderers=data("MeshRenderer")
    materials=data("Material")
    require(len(prefabs)==len(materials)==len(renderers)==30,"templates")
    records,unique,profiles,counts={},{},{},{}
    for name,e in entries.items():
        prefab=objs[prefabs[e.get("Asset").lower()]].read_typetree()
        require(prefab["m_Name"]=="a_"+name and e.get("AssetBundle")==BUNDLE,name+" asset")
        ids=[c["component"]["m_PathID"] for c in prefab["m_Component"]]
        renderer,=[renderers[i] for i in ids if i in renderers]
        material,=renderer["m_Materials"]
        m=materials[material["m_PathID"]]
        defaults(m,templates[name],textures)
        raw_shader=objs[m["m_Shader"]["m_PathID"]].read_typetree()
        sh=raw_shader["m_ParsedForm"]
        require(sh["m_Name"]==name,name+" shader")
        props=shape(sh)
        orig=shape(old[name])
        require({k for k in props if not k.startswith("_LTKK")}==orig.keys(),name+" property drift")
        for k,p in orig.items():
            kind=1 if p["m_Type"]==0 and p["m_Flags"]&16 else p["m_Type"]
            require(props[k]["m_Type"]==kind,name+" type "+k)
            if kind==4:
                require(props[k]["m_DefTexture"]==p["m_DefTexture"],name+" default texture "+k)
        names=set()
        for field in e:
            k="_"+field.get("Name")
            require(k not in names and not k.startswith("_LTKK"),name+" duplicate/private "+k)
            names.add(k)
            require(props[k]["m_Type"] in {"Color":(0,1),"Float":(2,3),"Texture":(4,)}[field.get("Type")],name+" ME ref "+k)
        counts[name]=len(e),sum(p.get("Type")=="Texture" for p in e)
        profile="Direct" if "Lite" in name or "LiquidOverlay" in name else "Skin" if name.endswith("Skin") else "Main"
        profiles[name]=profile
        if profile!="Direct":
            expect=56202 if profile=="Skin" else 56201
            require(props["_LTKKLayout"]["m_DefValue[0]"]==expect and layouts[profile].keys()<=props.keys(),name+" ABI")
        require(("_LTKKLiquidDefaults" in props)==(name.endswith(("LiquidOverlay","Skin"))),name+" liquid")
        records[name],unique[name]=programs(name,raw_shader,old[name],layouts[profile],dxbc)
    report=[]
    for name,ps in sorted(records.items()):
        all_passes=[]
        for p in ps:
            if "use" in p:
                target,pn=p["use"].split("/")
                require(profiles[name]==profiles[target],name+" incompatible UsePass")
                p,=[rec for rec in records[target] if rec.get("name")==pn]
            if "grab" not in p:all_passes.append(p)
        maps=set().union(*(p["source"] for p in all_passes))
        direct=set().union(*(p["direct"] for p in all_passes))
        report.append(dict(shader=name,layout=profiles[name],ME=len(entries[name]),textures=counts[name][1],
            passes=len(all_passes),usePass=sum("use" in p for p in ps),grab=sum("grab" in p for p in ps),
            referenced=len(maps),direct=len(direct),cached=len(maps-direct),ownDXBC=unique[name],
            stages=sum(p["variants"] for p in ps if "variants" in p),
            maxSRV=max(p["bindings"] for p in all_passes),maxSampler=max(p["samplers"] for p in all_passes)))
    dumpcsv(build/"bindings.csv",report)
    total={k:sum(r[k] for r in report) for k in ("ME","textures","passes","usePass","grab","ownDXBC","stages")}
    total.update(shaders=len(report),standalonePasses=total["passes"]-total["usePass"],
        maxSRV=max(r["maxSRV"] for r in report),maxSampler=max(r["maxSampler"] for r in report),
        skipped=dict(skipped),sha256=sha256(raw.read_bytes()).hexdigest(),digest=origin["digest"])
    put(build/"audit.json",json.dumps(total,indent=2))
    print("AUDIT PASS",total)


if __name__=="__main__":
    ap=ArgumentParser()
    ap.add_argument("root",type=Path)
    ap.add_argument("build",type=Path)
    args=ap.parse_args()
    check_bundle(args.root.resolve(),args.build.resolve())
