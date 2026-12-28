"""Fail closed on stale tests, mismatched release inputs, missing paths or bad renders."""
import base64
import csv
from io import StringIO
import json
import math
from pathlib import Path
import re
import sys
from xml.etree import ElementTree as ET
from zipfile import ZipFile

from audit import check_bundle
from package import BASE, BUNDLE, DLL, MOD, STEM, VERSION, digest, sources, unpack
from presets import SWITCH
from stage import require

COMMON={"series":60,"effects":74,"passes":51,"normals":26,"layers":39,"mixed":12,
        "queues":18,"light":64,"probes":40,"defaults":0}
INTEGRATION={"switching":3,"matrix":31,"plugin":6,"events":6,"native":6,"nativehair":6,"encoding":8,
             "persistWrite":60,"persistRead":60}
HOST=set(INTEGRATION)-{"encoding"}
FRONT="lilToonKKSHairFront"


def lines(path):
    return path.read_text(encoding="utf-8-sig").splitlines()


def table(path):
    with path.open(encoding="utf-8-sig",newline="") as f:
        return list(csv.DictReader(f))


def export(rows):
    out=StringIO(newline="")
    writer=csv.DictWriter(out,fieldnames=rows[0],lineterminator="\n")
    writer.writeheader()
    writer.writerows(rows)
    return out.getvalue().encode("utf-8-sig")


def sha(path):
    return digest(path.read_bytes())


def file_hash(path):
    row,=table(path)
    return row["Hash"].lower()


def tests(path,kk):
    files=[p for p in (BASE/"Tests").iterdir() if p.is_file()]+[BASE/"Build/Editor/PlayerLab.cs"]
    stamp=",".join(sorted((p.name+":"+sha(p).upper() for p in files),key=str.casefold))
    require((path/"tests.txt").read_text()==stamp,"Stale test sources: "+path.name)
    if kk:
        require(re.fullmatch(re.escape(stamp)+r";Assembly-CSharp.dll:[A-F0-9]{64}",
                             (path/"inputs.txt").read_text()),"No standalone test build")


def registry(path):
    data={}
    for row in lines(path/"passes.tsv"):
        name,q,n,*stages=row.split("\t")
        require(name not in data and int(n)==len(stages)>0,name+" passes")
        data[name]=(int(q),stages)
    require(len(data)==30 and sum(len(v[1]) for v in data.values())==193,"Incomplete library")
    return data


def compare(a,b):
    # Analyze the original previews. Do not resample, crop, align or recolor the frames.
    from PIL import Image,ImageChops,ImageStat
    with Image.open(a) as x,Image.open(b) as y:
        require(x.mode==y.mode=="RGB" and x.size==y.size==(256,256),a.name)
        d=ImageChops.difference(x,y)
    s=ImageStat.Stat(d)
    r,g,b=d.split()
    hist=ImageChops.lighter(r,ImageChops.lighter(g,b)).histogram()
    return dict(mae=round(sum(s.mean)/3,6),rmse=round(math.sqrt(sum(s.sum2)/sum(s.count)),6),
                peak=max(e[1] for e in s.extrema),over32pct=round(100*sum(hist[33:])/sum(hist),6))


def foreground(first,second):
    # Disabled liquid has no foreground in either engine. Only use this
    # reference for fixtures sharing its camera, target and static backdrop.
    from PIL import Image,ImageChops,ImageStat
    blank=("series","lilToonKKSLiquidOverlay","default")
    require(compare(first[blank],second[blank])["peak"]==0,"Unequal reference backdrops")
    def maximum(rgb):
        r,g,b=rgb.split()
        return ImageChops.lighter(r,ImageChops.lighter(g,b))
    rows=[]
    with Image.open(first[blank]) as bg:
        for k,path in second.items():
            if k[0] not in ("series","layers","effects","probes"):continue
            with Image.open(first[k]) as a,Image.open(path) as b:
                change=ImageChops.lighter(ImageChops.difference(a,bg),ImageChops.difference(b,bg))
                mask=maximum(change).point(lambda v:255 if v else 0)
                count=mask.histogram()[255]
                if k==blank:
                    require(count==0,"Expected an empty overlay")
                    continue
                require(count>0,"No visible test surface: "+str(k))
                diff=ImageChops.difference(a,b)
            err=sum(ImageStat.Stat(diff,mask).mean)/3
            above=sum(maximum(diff).histogram(mask)[33:])
            rows.append(dict(group=k[0],shader=k[1],case=k[2],pixels=count,
                             mae=round(err,6),over32pct=round(100*above/count,6)))
    return rows


def classify(mode,case):
    if mode=="light" and case=="ambient":
        return "ambient"
    if mode=="light" and case in ("fogLinear","fogExponential","fogExponentialSquared"):
        return "fog"
    return "paired"


def suite(path,kk,hashes,results):
    tag="KK" if kk else "KKS"
    tests(path,kk)
    if kk:
        require(file_hash(path/"archive.csv")==hashes[MOD],"Player did not test the packed zipmod")
    assethash=hashes["liltoon.unity3d" if kk else "reference"]
    baseline=registry(path/"series")
    modes=COMMON|INTEGRATION if kk else COMMON
    frames={}
    for mode,count in modes.items():
        folder=path/mode
        require(lines(folder/"complete.txt")==["PASS"],mode+" incomplete")
        require(file_hash(folder/"bundle.csv")==assethash and registry(folder)==baseline,mode+" stale bundle")
        engine,=lines(folder/"engine.txt")
        require(engine.startswith("5.6.2f1 WindowsPlayer " if kk else "2019.4.9f1 WindowsEditor ") and
                "Direct3D11 Linear=True" in engine and " SM=50" in engine and
                (not kk or " MT=True" in engine),mode+" platform: "+engine)
        log=(folder/"run.log").read_text(encoding="utf-8",errors="replace")
        require(not re.search(r"Shader (error|warning) in|error CS\d+|Crash!!!|Exception:|\[P2\] (Failed|Run FAIL)",log),
                "Engine error in "+str(folder))
        if kk:
            require({row["file"]:row["Hash"].lower() for row in table(folder/"plugin.csv")}==
                    {d:hashes[d] for d in DLL},mode+" stale plugins")
            require(re.search(r"\[P2\] Sideloader manifest tom\.lilToon\.KK "+re.escape(VERSION)+
                              r" KK streamed offset=[1-9]\d* count=30\b",log),mode+" not streamed")
            if mode in HOST:
                require("ME LoadXML registered 30 shaders, properties 10533" in log and
                        "KK_LilToon.dll" in log,mode+" missing ME or host")
        report=lines(folder/"assertions.tsv")
        passed=sum(x.startswith("PASS\t") for x in report)
        require(passed>30 and all(x.startswith(("PASS\t","DATA\t")) and not re.search(r"[a-zA-Z]:[\\/]",x)
                for x in report),mode+" invalid test results")
        verdict=f"[P2] Run PASS {mode} assertions={passed} errors=0 frames={count}"
        require(log.splitlines().count(verdict)==1,verdict)
        if not kk:
            require("[P2] Play PASS" in log,"Reference failed")
        results["checks"].extend(tag+"\t"+mode+"\t"+x for x in report)
        inputs=[x.removeprefix("DATA\tinput ") for x in report if x.startswith("DATA\tinput ")]
        require(len(inputs)>=8,mode+" unaudited texture fixtures")
        if mode in COMMON:
            if kk:
                results["inputs"][mode]=inputs
            else:
                require(inputs==results["inputs"][mode],mode+" unequal test textures")
        rows=table(folder/"renders.csv")
        require(len(rows)==count==len(list(folder.glob("*.png"))),mode+" preview count")
        results["suites"].append(dict(target=tag,group=mode,assertions=passed,frames=count,
                    inputHashes=len(inputs),missingGameScripts=log.count("is missing!"),engine=engine))
        for row in rows:
            name,case=row["shader"],row["case"]
            k=(mode,name,case)
            require(name in baseline and re.fullmatch(r"[A-Za-z0-9_]+",case) and k not in frames,k)
            p=folder/(name+"_"+case+".png")
            require(p.is_file() and int(row["invalid"])==int(row["magenta"])==0 and
                    all(math.isfinite(float(row[s])) for s in ("pixelMean","delta","maxDelta")),k)
            if (mode=="series" and case=="features") or mode=="matrix":
                require(int(row["changed"])>32,k)
            frames[k]=p
            results["renders"].append(dict(target=tag,group=mode,**row,sha256=sha(p)))
    for name in baseline:
        for key in ("default","features"):
            require(("series",name,key) in frames,name+" missing "+key)
        if kk:
            for key in ("Character","Scene"):
                before=frames["persistWrite",name,key]
                after=frames["persistRead",name,key]
                require(sha(before)==sha(after),name+" restart mismatch "+key)
    if kk:
        for key in ("Character","Scene"):
            for mode in ("persistWrite","persistRead"):
                checks=lines(path/mode/"assertions.tsv")
                for field,n in (("Shader",30),("TextureProperty",1299),("FloatProperty",186),("ColorProperty",109)):
                    require(f"DATA\t{key} Material{field} rows={n}" in checks,mode+" "+key+" "+field)
                require(f"PASS\t{key} all texture/ST 1299" in checks,mode+" "+key+" UV")
            saved=path/"persistWrite"/key
            fields={"Material"+s+"List" for s in ("Shader","TextureProperty","FloatProperty","ColorProperty")}
            require({p.stem for p in saved.glob("*.mp") if p.stat().st_size}==fields|{"TextureDictionary"},
                    "Missing saved records "+key)
    checks=lines(path/"probes/assertions.tsv")
    for shader in ("lilToon","lilToonKKSSkin","lilToonTransparent","lilToonKKSHair"):
        for test in ("parallax changed room","box restores","50/50 room and warm","two probes restored",
                     "dominant room in simple mode","force overrides two"):
            require("PASS\t"+shader+" "+test in checks,"Probe test missing: "+shader+" "+test)
    return baseline,frames


def chain_results(path,hashes):
    sources={"ChainCheck.cs":sha(BASE/"Build/ChainCheck.cs"),"PlayerLab.cs":sha(BASE/"Build/Editor/PlayerLab.cs"),
             "liltoon.unity3d":hashes["liltoon.unity3d"]}
    require({r["file"]:r["Hash"].lower() for r in table(path/"inputs.csv")}==sources,"Stale ChainLab")
    rows=[]
    for process,count in [("Koikatu",14),("CharaStudio",14),("OtherPlayer",6)]:
        folder=path/process
        require(lines(folder/"complete.txt")==["PASS"],process)
        plugins=folder/"BepInEx/plugins/LilToonKK"
        require({s.name:sha(s) for s in plugins.glob("*.dll")}=={d:hashes[d] for d in DLL},"Loader DLL mismatch")
        report=lines(folder/"run.log")
        checks=[line.removeprefix("[Chain] OK ") for line in report if line.startswith("[Chain] OK ")]
        require(len(checks)==count and f"[Chain] PASS checks={count} errors=0" in report and
                "process "+process in checks,process+" startup")
        cfg=folder/"BepInEx/config/tomtom.liltoon.kk.texturecache.cfg"
        if process=="OtherPlayer":
            require(not cfg.exists() and "rejected unrelated process" in checks,"Wrong host")
        else:
            events=lines(folder/"BepInEx/LogOutput.log")
            loaded=[v for v in events if "Loading [lilToon KK texture cache "+VERSION+"]" in v]
            require(len(loaded)==1 and cfg.is_file() and "sibling runtime resolved" in checks and
                    "disabled cleanup" in checks and not any("[Error" in v for v in events),"plugin discovery")
        rows.extend(dict(process=process,check=c) for c in checks)
    return rows


def validate(root,build,stage,player,reference):
    sys.path.insert(0,str(root/"CodexBridge/Dependencies/BSDFBuildAudit-1.25.4"))
    origin=sources(root,build)
    check_bundle(root,build)
    payload,hashes=unpack(stage/(STEM+".zip"),build)
    require(hashes==json.loads((stage/"hashes.json").read_bytes()) and
            all(sha(stage/k)==hashes[k] for k in payload),"Staging files changed")
    with ZipFile(root/"Build/LightAB83/lilToon_KKS_v1.0.5.zipmod") as z:
        hashes["reference"]=digest(z.read("abdata/"+BUNDLE))
    audit=json.loads((build/"audit.json").read_bytes())
    require(audit["sha256"]==hashes["liltoon.unity3d"] and audit["digest"]==origin["digest"],"audit mismatch")
    r=dict(suites=[],checks=["target\tgroup\tstatus\tdata"],inputs={},renders=[],pairs=[],hashes=hashes,
           audit=audit,bindings=table(build/"bindings.csv"),presets=[],gallery={},images=[])
    kk,first=suite(player,True,hashes,r)
    kks,second=suite(reference,False,hashes,r)
    require(set(kk)==set(kks)=={b["shader"] for b in r["bindings"]},"library mismatch")
    require(set(second)=={k for k in first if k[0] in COMMON},"unpaired input")
    r["foreground"]=foreground(first,second)
    r["registry"]=kk
    for name,(q,ps) in kk.items():
        rq,rs=kks[name]
        require(ps==rs and ((q,rq)==(2850,2475) if name==FRONT else q==rq),name+" queue/pass drift")
    rows=table(player/"matrix/matrix.csv")
    visible={s["shader"]:int(s["textures"]) for s in r["bindings"]}
    require(len(rows)==30 and {s["shader"]:int(s["slots"]) for s in rows}==visible,"ME slots")
    require(sum(visible.values())==1324 and sum(int(s["activeCached"]) for s in rows)==786 and
            all(float(s["level0MaxError"])==float(s["level3MaxError"])==0 for s in rows),"ME mip roundtrip")
    for e in ET.fromstring(payload["manifest.xml"]).findall("MaterialEditor/Shader"):
        for f in e:
            if "DefaultValue" in f.attrib:
                name=f.get("Name")
                require(name in SWITCH and f.get("Type")=="Float","unexpected switch value")
                r["presets"].append(dict(shader=e.get("Name"),name=name,value=f.get("DefaultValue")))
    require(len(r["presets"])==528 and "DATA\tME state preset count 528" in lines(player/"switching/assertions.tsv"),
            "incomplete switch matrix")
    for (mode,name,case),p in second.items():
        row=dict(group=mode,shader=name,case=case,kind=classify(mode,case))
        q=first[mode,name,case]
        row.update(compare(q,p))
        if row["kind"]=="paired":
            require(row["mae"]<=2 and row["rmse"]<=12 and row["over32pct"]<=2.5,row)
        if mode=="light" and case=="ambientLinear":
            require(row["mae"]<=.04,row)
        if mode=="light" and case in ("pixel2","pixel3","pixel4","pixel5","pixel8"):
            require(row["peak"]==0,row)
        if mode=="probes":
            require(row["mae"]<=.05 and row["peak"]<=3,row)
        r["pairs"].append(row)
        for path in (q,p):
            key=sha(path)
            if key not in r["gallery"]:
                r["gallery"][key]=base64.b64encode(path.read_bytes()).decode("ascii")
        r["images"].append(dict(**row,kk=sha(q),kks=sha(p)))
    require([sum(x["kind"]==tag for x in r["pairs"]) for tag in ("paired","fog","ambient")]==[368,12,4],"unexpected comparisons")
    require(all(compare(first["plugin","lilToon",key],first["events","lilToon",key])["peak"]==0
                for m,_,key in first if m=="plugin"),"ME hooks altered rendering")
    print("Player/reference checks passed:",len(first),len(second),"frames,",len(r["pairs"]),"matches")
    return r
