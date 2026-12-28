"""Generate an isolated Unity 5.6 source tree from the exact KKS release."""
from argparse import ArgumentParser
from pathlib import Path
from hashlib import sha256
from zipfile import ZipFile
import json
import re
import sys
from xml.etree import ElementTree as ET

BASE = Path(__file__).resolve().parents[1]
BUNDLE = "chara/tom/liltoon/shaders/liltoon.unity3d"
VERSION = "0.2.0"


def require(ok, error):
    if not ok:
        raise ValueError(str(error))


def put(path, data):
    path.parent.mkdir(parents=True, exist_ok=True)
    if isinstance(data, str):
        data = data.replace("\r\n", "\n").encode("utf-8")
    if not path.is_file() or path.read_bytes() != data:
        path.write_bytes(data)


def release(root, source, target):
    sys.path.insert(0, str(root/"CodexBridge/Dependencies/BSDFBuildAudit-1.25.4"))
    import UnityPy
    kks = root/"Build/LightAB83/lilToon_KKS_v1.0.5.zipmod"
    require(sha256(kks.read_bytes()).hexdigest() ==
            "5e0b66272affeffb021dd3c3296a1875a124a9ad36d5188406f4201e74cba9cf", "Unexpected KKS reference")
    with ZipFile(kks) as z:
        manifest = ET.fromstring(z.read("manifest.xml"))
        original = z.read("abdata/"+BUNDLE)
    current = ET.parse(source/"manifest.xml").getroot()
    for doc in (current, manifest):
        for elem in doc.iter():
            elem.tail = None
            if not (elem.text or "").strip():
                elem.text = None
    require(ET.tostring(current) == ET.tostring(manifest), "KKS manifest and package disagree")
    entries = manifest.findall("MaterialEditor/Shader")
    require(len(entries)==30 and len({e.get("Asset") for e in entries})==30, "Incomplete manifest")
    shaders = {e.get("Name"):e for e in entries}
    manifest.find("guid").text="tom.lilToon.KK"
    manifest.find("version").text=VERSION
    manifest.find("name").text="lilToon KK (test)"
    manifest.find("game").text="Koikatu"
    manifest.find("description").text="KK Windows D3D11. Requires KK_LilToon and LilToon.KK.Runtime 0.2.0."
    for entry in entries:
        require(entry.get("AssetBundle")==BUNDLE and entry.get("Asset")=="a_"+entry.get("Name"), entry.attrib)
        for field in list(entry):
            if field.get("Name","").endswith("ZClip"):
                entry.remove(field)
    ET.indent(manifest)
    put(target/"manifest.xml",ET.tostring(manifest,encoding="utf-8",xml_declaration=True)+b"\n")
    textures, materials, properties = {}, {}, {}
    for obj in UnityPy.load(original).objects:
        if obj.type.name=="Texture2D":
            t=obj.read_typetree()
            textures[obj.path_id]=t["m_Name"]
        if obj.type.name=="Material":
            m=obj.read_typetree()
            materials[m["m_Name"][2:]]=m
        if obj.type.name=="Shader":
            sh=obj.read_typetree()["m_ParsedForm"]
            properties[sh["m_Name"]]={p["m_Name"]:p["m_Type"] for p in sh["m_PropInfo"]["m_Props"]}
    require(set(textures.values())=={"LiquidNormalPacked","LiquidPatternRG"}, textures)
    require(set(materials)==set(shaders), "KKS template mismatch")
    defs=[]
    for name,m in sorted(materials.items()):
        props=properties[name]
        require(not m["m_ShaderKeywords"] and not m["disabledShaderPasses"], name)
        p=m["m_SavedProperties"]
        floats=[dict(key=k,value=v) for k,v in p["m_Floats"] if k in props]
        colors=[dict(key=k,value=v,vector=props[k]==1) for k,v in p["m_Colors"] if k in props]
        maps=[dict(key=k,source=textures.get(t["m_Texture"]["m_PathID"],""),offset=t["m_Offset"],scale=t["m_Scale"])
              for k,t in p["m_TexEnvs"] if k in props]
        defs.append(dict(name=name,queue=m["m_CustomRenderQueue"],floats=floats,colors=colors,textures=maps))
    require(sum(bool(t["source"]) for m in defs for t in m["textures"])==6,"Missing liquid bindings")
    put(target/"defaults.json",json.dumps({"entries":defs},ensure_ascii=False))
    return shaders


def include(file, text):
    if file=="LTSKKSCommon.cginc":
        # 5.6 UnpackNormal uses AG only. 2019 accepts both RG (A=1) and
        # DXT5nm AG (R=1), including packed game normals.
        text,n=re.subn(r"float3 normal = UnpackNormal\(packedNormal\);",
            """float3 normal;
    // Only Unity 5.6's neutral builtin has RGBA=(127,127,255,127).
    // Neither valid RG (A=1) nor DXT5nm (R=1) can match this sentinel.
    const float neutral = 127.0 / 255.0;
    bool builtin = all(abs(packedNormal - float4(neutral,neutral,1,neutral)) < 0.0005);
    normal.xy = float2(packedNormal.r * (builtin ? 1.0 : packedNormal.a), packedNormal.g) * 2.0 - 1.0;""",text)
        require(n==1,file+" normal conversion")
    text=re.sub(r"\bSHADOW_COORDS\(", "UNITY_SHADOW_COORDS(",text)
    text=text.replace("TRANSFER_SHADOW(o);","UNITY_TRANSFER_SHADOW(o, v.texcoord1.xy);")
    if file=="LTSKKSLiteOutline.cginc":
        text=text.replace("float4 texcoord : TEXCOORD0;","float4 texcoord : TEXCOORD0;\n    float4 texcoord1 : TEXCOORD1;")
    if file=="LTSKKSTessellation.cginc":
        # Only the inter-stage control point, not the KK mesh, can expose TEXCOORD4.
        text=text.replace("LTSKKS_TESS_APPDATA vertTess(LTSKKS_TESS_APPDATA v)\n{",
            """LTSKKS_TESS_APPDATA vertTess(appdata_full mesh)
{
    LTSKKS_TESS_APPDATA v;
    UNITY_INITIALIZE_OUTPUT(LTSKKS_TESS_APPDATA,v);
    UNITY_TRANSFER_INSTANCE_ID(mesh,v);
    v.vertex=mesh.vertex; v.tangent=mesh.tangent; v.normal=mesh.normal;
    v.color=mesh.color; v.texcoord=mesh.texcoord; v.texcoord1=mesh.texcoord1;
    v.texcoord2=mesh.texcoord2; v.texcoord3=mesh.texcoord3;""")
        require("vertTess(appdata_full mesh)" in text,file)
    if file=="LTSKKSFur.cginc":
        # In Unity 5.6 the spot and point shadow coordinates are computed
        # per fragment, while the non-screen interpolator is only float2.
        text,n=re.subn(r"    #if defined\(SHADOWS_SCREEN\).*?    #endif",
            """    #if defined(SHADOWS_SHADOWMASK)
        o._ShadowCoord = o.uv01.zw * unity_LightmapST.xy + unity_LightmapST.zw;
    #elif defined(SHADOWS_SCREEN)
        o._ShadowCoord = ComputeScreenPos(o.pos);
    #endif""", text,count=1,flags=re.S)
        require(n==1,file)
    if file=="LTSKKSSampling.cginc":
        # Leave slot dispatch to the same C# Layout that the plugin uses.
        wraps = re.findall(r"^#define LTSKKS_WRAP(_\w+) sampler_ltskks_(\w+)",text,re.M)
        require(len(wraps)>55 and len(dict(wraps))==len(wraps), "Address map missing")
        return "\n".join(f"{name} {wrap}" for name,wrap in wraps)+"\n"
    return text


def shader(name, text, quick, digest):
    require(text.startswith('Shader "' + name + '"'),name)
    profile = "Direct" if "Lite" in name or "LiquidOverlay" in name else "Skin" if name.endswith("Skin") else "Main"
    if name=="lilToonKKSHairFront":
        # KK's eye stencil writers move from 2900..03 to 2800..03 when
        # foreground is enabled. Native front hair sits between the two.
        require(text.count('"Queue" = "AlphaTest+25"')==1,"HairFront render order")
        text=text.replace('"Queue" = "AlphaTest+25"','"Queue" = "Transparent-150"')
    text=re.sub(r"(?m)^[ \t]*(?:ZClip\s+\[.*?\]|#pragma require .+)\n","",text)
    text=text.replace("[MainTexture] ","").replace("[MainColor] ","")
    # 5.6 applies sRGB decoding to every Color in a Linear project, even HDR.
    # The 2019 [HDR] contract is a raw float4. Keep the ME Color definition
    # and SetColor/GetColor interface, changing only its ShaderLab storage.
    text=re.sub(r'\[HDR\]\s+(_\w+\s*\("[^"]*",\s*)Color\)',r'\1Vector)',text)
    require("[HDR]" not in text,name+" unhandled HDR property")
    text=re.sub(r"#pragma target (\d\.\d)", lambda m:"#pragma only_renderers d3d11\n            #pragma target "+
                ("4.6" if m[1]=="4.6" else "4.5")+"\n            #define LTKK_"+profile.upper()+" 1",text)
    if quick:
        text=text.replace("#pragma multi_compile_fwdbase","#define DIRECTIONAL 1")
        text=text.replace("#pragma multi_compile_fwdadd_fullshadows","#define POINT 1")
        text=text.replace("#pragma multi_compile_shadowcaster","#define SHADOWS_DEPTH 1")
        text=re.sub(r"#pragma multi_compile_(fog|instancing)", "", text)
    else:
        def keywords(m):
            part=m[0]
            if "#pragma multi_compile_fwdbase" in part:
                opts="#pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap"
                opts+="\n            #pragma skip_variants LIGHTMAP_ON DYNAMICLIGHTMAP_ON DIRLIGHTMAP_COMBINED SHADOWS_SHADOWMASK LIGHTMAP_SHADOW_MIXING"
                if "LTSKKSForward.cginc" in part or "LTSKKSLiquidOverlay.cginc" in part:
                    opts+="\n            #pragma multi_compile __ UNITY_SPECCUBE_BOX_PROJECTION"
                    opts+="\n            #pragma multi_compile __ UNITY_SPECCUBE_BLENDING"
                part=part.replace("#pragma multi_compile_fwdbase",opts)
            return part
        text=re.sub(r"CGPROGRAM.*?ENDCG",keywords,text,flags=re.S)
    text=text.replace("    Properties\n    {", "    Properties\n    {\n        // LTKK_PROPERTIES_"+profile,1)
    require("LTKK_PROPERTIES_" in text,name)
    return "// KK dependency "+digest+"\n"+text


def stage(root, work, quick):
    source=root/"Assets/Mods/liltoon"
    require((work/".ltkk-build").is_file(),"Only a marked 5.6 scratch project can be staged")
    spec=work/"Input"
    names=release(root,source,spec)
    assets=work/"Assets/Port"
    files=sorted((source/"Shader/Includes").glob("*.cginc"))
    for path in files:
        output = spec/"address.txt" if path.name=="LTSKKSSampling.cginc" else assets/"Includes"/path.name
        put(output,include(path.name,path.read_text(encoding="utf-8-sig")))
    for src in (source/"Texture/KKS/Skin").glob("*.png"):
        put(assets/"Texture"/src.name,src.read_bytes())
    put(assets/"Includes/LTKKSampling.cginc",(BASE/"Shaders/LTKKSampling.cginc").read_bytes())
    files+=sorted((source/"Shader").glob("*.shader"))
    require({f.stem for f in files if f.suffix==".shader"}==set(names), "Unmapped variant")
    deps=files+sorted((BASE/"Shaders").glob("*.cginc"))+[BASE/"Runtime/Layout.cs",BASE/"Build/Editor/Port.cs",Path(__file__)]
    digest=sha256(b"".join(s.read_bytes() for s in deps)).hexdigest()
    for path in files:
        if path.suffix==".shader":
            put(spec/(path.name+".in"),shader(path.stem,path.read_text(encoding="utf-8-sig"),quick,digest))
    put(spec/"origin.json",json.dumps({"digest":digest,"quick":quick,"version":VERSION,
            "files":{s.name:sha256(s.read_bytes()).hexdigest() for s in deps}},indent=2))
    print("Prepared",len(names),"templates,",len(files),"source files. Quick:",quick,"Input:",digest)


if __name__=="__main__":
    ap=ArgumentParser()
    ap.add_argument("root",type=Path)
    ap.add_argument("work",type=Path)
    ap.add_argument("--quick",action="store_true")
    args=ap.parse_args()
    stage(args.root.resolve(),args.work.resolve(),args.quick)
