"""MaterialAPI.SetShader keeps the source material's saved render state.

Supply the selected template's state at switch time only. Never enforce this
from the plugin: explicit card and scene edits must be able to override it.
"""
from xml.etree import ElementTree as ET
import json
from stage import require


SWITCH = frozenset("""
    SrcBlend DstBlend SrcBlendAlpha DstBlendAlpha BlendOp BlendOpAlpha
    ZWrite ZTest Cull Cutoff AlphaToMask
    PreCutoff PreCull PreZWrite PreSrcBlend PreDstBlend
    OutlineSrcBlend OutlineDstBlend
    StencilRef StencilComp OutlineStencilRef OutlineStencilComp PreStencilRef PreStencilComp
""".split())


def numeric(value):
    # ME 4.0.3 uses Single.Parse with the current culture. Integer mantissas
    # parse the same in comma and dot locales, unlike the string "0.001".
    if abs(value-0.001)<1e-9:
        return "1E-3"
    if value==0.5:
        return "5E-1"
    require(value==int(value),"Unknown ME switch value: "+str(value))
    return str(int(value))


def manifest(build):
    xml=ET.parse(build/"manifest.xml").getroot()
    materials=json.loads((build/"defaults.json").read_bytes())["entries"]
    values={m["name"]:{f["key"][1:]:f["value"] for f in m["floats"]} for m in materials}
    seen=set()
    for shader in xml.findall("MaterialEditor/Shader"):
        params=values[shader.get("Name")]
        for prop in shader:
            key=prop.get("Name")
            if key not in SWITCH:
                continue
            require(prop.get("Type")=="Float" and "DefaultValue" not in prop.attrib,key)
            prop.set("DefaultValue",numeric(params[key]))
            seen.add(key)
    require(seen==SWITCH,"Unknown property in ME switch preset")
    return ET.tostring(xml,encoding="utf-8",xml_declaration=True)+b"\n"
