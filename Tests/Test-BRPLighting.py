"""Check Unity 2019 D3D11 vertex-light bindings in a built lilToon zipmod.

Run: python Tests/Test-BRPLighting.py path/to/lilToon.zipmod (UnityPy 1.25.4).
"""

import argparse
from xml.etree import ElementTree
from zipfile import ZipFile

import UnityPy


BASE_PASSES = {"FORWARD", "FORWARD_BACK", "FORWARD_EYE", "OUTLINE", "FORWARD_FUR", "FORWARD_FUR_PRE"}
STAGES = ("progVertex", "progHull", "progDomain", "progGeometry", "progFragment")
LIGHT_DATA = {
    "unity_4LightPosX0", "unity_4LightPosY0", "unity_4LightPosZ0",
    "unity_4LightAtten0", "unity_LightColor", "_VertexLightStrength",
}


def check_pass(name, shader_pass, errors):
    label = shader_pass["m_State"]["m_Name"]
    names = {index: key for key, index in shader_pass["m_NameIndices"]}
    lit = 0
    for stage in STAGES:
        for sub in shader_pass[stage]["m_SubPrograms"]:
            keywords = {names[i] for i in sub["m_GlobalKeywordIndices"]}
            bindings = {
                names[param["m_NameIndex"]]
                for buffer in sub["m_ConstantBuffers"]
                for param in buffer["m_VectorParams"]
            }
            expected = (
                label in BASE_PASSES and stage == "progVertex"
                and {"LIGHTPROBE_SH", "VERTEXLIGHT_ON"} <= keywords
            )
            actual = LIGHT_DATA & bindings
            if actual != (LIGHT_DATA if expected else set()):
                errors.append(f"{name}/{label}/{stage} {sorted(keywords)}: bindings {sorted(actual)}")
            lit += int(expected)
    if label in BASE_PASSES and not lit:
        errors.append(f"{name}/{label}: no vertex-light variant")
    return lit


def check_package(path):
    with ZipFile(path) as package:
        manifest = ElementTree.fromstring(package.read("manifest.xml"))
        shaders = manifest.findall("./MaterialEditor/Shader")
        bundle, = {shader.attrib["AssetBundle"] for shader in shaders}
        env = UnityPy.load(package.read("abdata/" + bundle))
    remaining = {shader.attrib["Name"] for shader in shaders}
    errors = []
    checked = set()
    inherited = set()
    lit = 0
    for obj in env.objects:
        if obj.type.name != "Shader":
            continue
        shader = obj.read_typetree()["m_ParsedForm"]
        name = shader["m_Name"]
        if name not in remaining:
            continue
        remaining.remove(name)
        # Hair shares its compiled passes with the transparent shaders.
        passes = shader["m_SubShaders"][0]["m_Passes"]
        uses = {p["m_UseName"] for p in passes if p["m_UseName"].split("/")[-1] in BASE_PASSES}
        inherited.update(uses)
        for p in passes:
            count = check_pass(name, p, errors)
            if count:
                checked.add(name + "/" + p["m_State"]["m_Name"])
            lit += count
        if not uses and not any(p["m_State"]["m_Name"] in BASE_PASSES for p in passes):
            errors.append(f"{name}: missing BRP base lighting")
    if inherited - checked:
        errors.append(f"Unchecked UsePass targets: {sorted(inherited - checked)}")
    if remaining:
        errors.append(f"Missing shaders: {sorted(remaining)}")
    if errors:
        raise SystemExit(f"{len(errors)} errors, first 5:\n" + "\n".join(errors[:5]))
    print(f"PASS: {len(shaders)} shaders, {lit} vertex-light programs, no unexpected bindings.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("zipmod")
    check_package(parser.parse_args().zipmod)
