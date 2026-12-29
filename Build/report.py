"""Publish only the exact installation archive the isolated players consumed."""
from argparse import ArgumentParser
import json
from pathlib import Path
import re
from statistics import mean
from zipfile import ZipFile
from io import BytesIO

from package import STEM, VERSION, DLL, BUNDLE, archive, unpack
from stage import BASE, put, require
from verify import COMMON, chain_results, digest, export, lines, sha, validate

ZIP=STEM+".zip"
SOURCE=STEM+"-source.zip"
REFERENCE="Build/LightAB83/lilToon_KKS_v1.0.5.zipmod"
TONES={"series":"全系列基准与组合","effects":"效果开关、皮肤、液体","passes":"深度、模板、投影、GrabPass",
       "normals":"法线和默认贴图","layers":"图层、反射、SDF 与高光","mixed":"混合尺寸与寻址",
       "queues":"前发队列与眼部模板","light":"光照与雾","probes":"盒投影与双探针"}


def json_bytes(value):
    return (json.dumps(value,ensure_ascii=False,sort_keys=True,indent=2)+"\n").encode("utf-8")


def source_package(root,build,author,stage,tomlab,r):
    out={}
    def add(prefix,path):
        key=prefix+path.name
        require(key not in out and path.is_file() and not path.is_symlink(),key)
        out[key]=path.read_bytes()
    for sub,patterns in [("Build",("*.py","*.ps1","*.cs","Gallery.html")),("Build/Editor",("*.cs",)),
            ("Plugin",("*.cs",)),("Runtime",("*.cs",)),("Shaders",("*.cginc","*.shader")),
            ("Tests",("*.cs","*.shader")),("Inputs",("ltkkpack.unity3d",))]:
        for pattern in patterns:
            for f in (BASE/sub).glob(pattern):
                add(sub+"/",f)
    for doc in ("LICENSE","README.zh-CN.md","DEVELOPMENT.zh-CN.md"):
        add("",BASE/doc)
    # Only our checked-in source inputs. The stock KK materials and DLLs used
    # for local integration tests do not belong in a source distribution.
    for sub,pattern in [("","manifest.xml"),("","LICENSE"),("Shader/","*.shader"),
                        ("Shader/Includes/","*.cginc"),("Texture/KKS/Skin/","*.png")]:
        for f in (root/"Assets/Mods/liltoon"/sub).glob(pattern):
            add("Reference/Assets/Mods/liltoon/"+sub,f)
    add("Reference/Tools/LilToonP0/",root/"Tools/LilToonP0/Audit.py")
    add("Reference/ProjectSettings/",root/"ProjectSettings/ProjectVersion.txt")
    add("Reference/FeatureCheck56/ProjectSettings/",tomlab/"FeatureCheck56/ProjectSettings/ProjectVersion.txt")
    require(b"5.6.2f1" in out["Reference/FeatureCheck56/ProjectSettings/ProjectVersion.txt"],"Wrong KK editor")
    target=author/"Assets/Port"
    require(sha(author/"Output"/BUNDLE)==r["hashes"]["liltoon.unity3d"],"Wrong author workspace")
    for f in ("origin.json","defaults.json","slots.csv","manifest.xml"):
        require(sha(author/"Input"/f)==sha(build/f),"Stale author inputs "+f)
        add("Generated/",(stage if f=="manifest.xml" else build)/f)
    names=set(r["registry"])
    require({f.stem for f in target.glob("*.shader")}==names,"Author shader count")
    for f in target.glob("*.shader"):
        require(f.read_text(encoding="utf-8-sig").startswith("// KK dependency "+r["audit"]["digest"]+"\n"),
                "Mismatch: "+f.name)
        add("Generated/Port/",f)
    for f in (target/"Includes").glob("*.cginc"):
        add("Generated/Port/Includes/",f)
    require(sum(k.startswith("Generated/Port/Includes/") for k in out)==38,"Missing includes")
    for tex in ("LiquidNormalPacked.png","LiquidPatternRG.png"):
        f=target/"Texture"/tex
        require(f.read_bytes()==out["Reference/Assets/Mods/liltoon/Texture/KKS/Skin/"+tex],"Liquid inputs")
        add("Generated/Port/Texture/",f)
    require(not any(name.endswith((".dll",".exe",".zipmod",".meta",".unity",".prefab",".mat",".asset"))
                    for name in out),"Unexpected source artifacts")
    out["SOURCE-SHA256.txt"]="".join(f"{digest(data)}  {key}\n" for key,data in sorted(out.items())).encode()
    raw=archive(out)
    with ZipFile(BytesIO(raw)) as check:
        require(check.testzip() is None and set(check.namelist())==out.keys(),"Source integrity")
    return raw


def report(r,files):
    pairs=r["pairs"]
    ref=[a for a in pairs if a["kind"]=="paired"]
    top=max(ref,key=lambda a:a["mae"])
    totals={tag:[sum(line[k] for line in r["suites"] if line["target"]==tag)
                 for k in ("assertions","frames")] for tag in ("KK","KKS")}
    def get(mode,name,key):
        return next(v for v in pairs if v["group"]==mode and v["shader"]==name and v["case"]==key)
    def measured(mode,name,key):
        return next(v for v in r["renders"] if v["target"]=="KK" and v["group"]==mode and
                    v["shader"]==name and v["case"]==key)
    def value(mode,prefix):
        key="KK\t"+mode+"\t"+prefix
        return next(s.removeprefix(key) for s in r["checks"] if s.startswith(key))
    def maximum(data):
        return max(a["mae"] for a in data)
    audit=r["audit"]
    n1,n2=totals["KK"],totals["KKS"]
    a=get("layers","lilToon","aniso")
    directives=[x for x in pairs if x["kind"]=="ambient"]
    corrected=[x for x in pairs if x["case"]=="ambientLinear"]
    probes=[x for x in ref if x["group"]=="probes"]
    surfaces=[x for x in r["foreground"] if x["group"]=="series"]
    require(len(surfaces)==59,"Missing visible surfaces")
    hardest=max(surfaces,key=lambda x:x["mae"])
    highlight=next(x for x in r["foreground"] if x["group"]=="layers" and x["case"]=="aniso")
    missing=sum(row["missingGameScripts"] for row in r["suites"])
    output=f"""# lilToon KK {VERSION} | 隔离测试报告

**可以进入 KK 实机试用，不是正式兼容性认证。** [安装说明](README.zh-CN.md) · [离线渲染对照](Comparison.html) · [安装包]({ZIP}) · [源码包]({SOURCE})

安装包：{len(files[ZIP])/1048576:.2f} MiB。SHA-256：{r["hashes"][ZIP]}  
目标：{r["suites"][0]["engine"]}。参考：原装 lilToon KKS 1.0.5，Unity 2019.4.9f1 Editor。两边均为 Windows、Linear、BRP Forward。

## 判定

- KK {n1[0]} 项断言 / {n1[1]} 帧；KKS {n2[0]} 项断言 / {n2[1]} 帧。另有 {len(r["chain"])} 项独立启动检查。全部通过。没有编译失败、Unity 错误材质色命中或 NaN / Inf 命中。
- {len(pairs)} 对相同用例，{len(ref)} 对同条件。平均 RGB 绝对差值 {mean(x["mae"] for x in ref):.4f}/255，{sum(x['peak']==0 for x in ref)} 对每像素 RGB 相同；单帧平均差值最高 {top["mae"]:.4f}/255（{top["shader"]} / {top["case"]}）。不是所有像素都相同。
- 相机读回为 256×256 线性浮点 RGB。对照指标按限幅、转 sRGB 后的 8 位 RGB 全帧计算，**包含固定背景**，不代表材质表面或 HDR 峰值误差。程序生成的 2D 测试图对比完整 mip 数据哈希。默认、叠层、投影等用例使用同一套输入代码。
- [可见区域估算](Evidence/foreground.csv)：以未启用液体的空白覆盖层作背景，统计任一端与该背景不同的像素并集，不是几何覆盖率。29 个有画面的默认用例平均 MAE {mean(x['mae'] for x in surfaces if x['case']=='default'):.4f}/255；30 个综合效果平均 {mean(x['mae'] for x in surfaces if x['case']=='features'):.4f}/255，最高 {hardest['mae']:.4f}/255（{hardest['shader']}）。单独的[各向异性硬高光](Comparison.html#layers/lilToon/aniso)用例中，可见区域的 {highlight['over32pct']:.3f}% 至少一个通道相差超过 32。此统计用于定位差异，不套用全帧阈值。
- 本轮同条件回归阈值：单帧 MAE ≤ 2，RMSE ≤ 12，任一通道绝对差值大于 32 的像素占比 ≤ 2.5%。这是项目的测试门槛，不是视觉等价证明。另列 {len(pairs)-len(ref)} 对不同环境行为，不计入误差门槛，仍逐项验证行为。
- 审计 {audit['shaders']} 个预制入口和材质、{audit['passes']} 个绘制 Pass（{audit['standalonePasses']} 自有、{audit['usePass']} 复用），另有 {audit['grab']} 个 GrabPass。{audit['stages']} 个程序条目，{audit['ownDXBC']} 个按 Shader 去重的 DXBC 索引。单阶段最高 {audit['maxSRV']} 个 SRV、{audit['maxSampler']} 个采样器。检查的是实际 AssetBundle，非源码文字计数。

## 已知差异

- **雾：** KKS 发布包在 12 组测试中与无雾一致。KK 主动保留 Linear、Exp、Exp2，三种雾均有响应。这是有意保留的 KK 场景功能。
- **环境光：** 相同数值写入 RenderSettings.ambientLight 时，5.6 和 2019 的线性空间转换不同。四对同值输入最高 MAE {maximum(directives):.4f}/255。用等效线性输入复测，最高 {maximum(corrected):.4f}/255。不是四个 Shader 上加了额外补光。
- **高光：** 各向异性硬高光 MAE {a['mae']:.4f}，局部最大 {a['peak']}，{a['over32pct']:.3f}% 的像素至少一个通道差值超过 32。关闭 SpecularToon 后 MAE {get("layers","lilToon","anisoSmooth")['mae']:.4f}；移除强度遮罩仍有 {get("layers","lilToon","anisoNoMask")['mae']:.4f}。输入一致，不能把所有偏差归因于自动打包，仍有跨引擎高光边缘差异。
- **阴影：** 主系列、皮肤、曲面细分均检测到硬投影；独立 LiquidOverlay 在不透明基面上、队列 3050 时，和 KKS 对照一样未接收到屏幕空间主光投影。临时移到 2480 能测到变化。不是推荐更改叠加层队列。
- **探针：** 早期简单环境图在切换盒投影后立即读回，两端都没有画面差值。改用六面棋盘图、偏心探针且等待两帧，主系列、皮肤、透明与普通头发都测到[盒投影](Comparison.html#probes/lilToon/box)，关闭后恢复。两探针等权混合接近两张单独渲染的线性均值；Simple 模式和手动覆盖分别命中指定输入。{len(probes)} 组对照最大通道差 {max(x['peak'] for x in probes)}/255。无场景探针不一定等于 HDR 解码系数为零，不把该场景当作自动回退的证明。
- **适配：** KK 普通头发 2475，前发 2850（原 KKS 2475），适配眼部写模板的前后顺序。5.6 不支持的 {sum(audit['skipped'].values())} 个 ZClip 系列 ME 条目不暴露。保留 Shader 参数名；HDR 颜色在 5.6 以原始 Vector 存储，ME 仍按 Color 编辑。针对内置中性法线的 A 值校正，支持 RG、AG。

## 兼容性检查

- 安装 ZIP 解包后核对 DLL、清单和包体哈希。用本机 Sideloader 的 Manifest 解析器与 SharpZipLib 定位存储条目，从 zipmod 内偏移直接加载 UnityFS。用实际 KK_MaterialEditor 4.0.3.0 的 LoadXML 注册 {audit['ME']} 条属性，调用其贴图导入、换 Shader、复制和换图 API。
- 30 种材质填满共 {audit['textures']} 个公开纹理属性（含 Cube），检查原图引用和 2D 的 Scale/Offset。各材质之间复用测试图片，部分控制槽使用适合的测试信号。786 条缓存路由在 LOD 0 和 3 从 GPU 读回逐通道误差为 0。直采和缓存的 sRGB 及单通道遮罩另作同图对照。不是一次分配 1324 份 4K 贴图。
- **重启读回：** 两个独立 KK 测试进程。分别使用 ME 的角色和场景记录类型，各保存 30 种 Shader、186 条数值、109 条颜色、1299 条二维贴图与 UV 记录。使用本机 MessagePack 和 ME 的 SaveBundled / LoadBundled 处理内嵌贴图。新进程通过 ME API 重放公开输入，插件重新建页；60 张渲染 PNG 均与保存端逐字节一致。使用合成数据，不写真实卡；两侧施加相同的可见性条件。未执行游戏完整存档流程、贴图外链、去重存档或 Cubemap 序列化。
- MaterialAPI.SetShader 只换 Shader，不会复制整个材质。清单按目标模板设置 {len(r['presets'])} 个渲染状态默认值，测试故意污染初值，并在逗号小数区域设置下验证切换。普通透明的 DstBlend 从 10 手动改为 0 时有 {measured("switching","lilToonTransparent","oldDst")['changed']} 个像素发生变化；恢复 10 后与初始帧相同。设置只在切换时应用。
- 原生材质：读取本地 cf_m_face_00、cf_m_hair_f_01_00、cf_m_sirome_00 的引用，在测试球、蒙皮球或眼部模板平面上验证。保持主图、法线、覆盖层和液体原始槽；DetailMask 的 1-G 与独立反相图差值 {value("effects","PASS"+chr(9)+"detail G vs 1-G ")}。眼白 2801 时调整前发透明度，模板内变化 {measured('nativehair','lilToonKKSHairFront','eye2801_100')['changed']} 像素、模板外为 0；眼白 2901 时变化为 0。
- 深度探测：普通透明与硬深度对照 {value("passes","PASS"+chr(9)+"depth dither/full lilToonTransparent ")} 像素；只画 DEPTH_ONLY 时 TwoPass 为 {value("passes","PASS"+chr(9)+"depth-only dither/full lilToonTwoPassTransparent ")}。TwoPass 两者 FORWARD_BACK 写深度时均可挡住整层。三个 GrabPass 强度变化均改变画面。
- 另建无插件引用的 5.6 空白 Player，使用 BepInEx 5.4.23.5 Chainloader 和原依赖解析器。模拟 Koikatu、CharaStudio 的进程名，自动解析同目录 DLL，测试贴图由红变绿和禁用清理；OtherPlayer 被过滤。默认渲染器通知及旧版 ME 事件路径分别测试，渲染一致。原生皮肤用例关闭两套 ME 补丁，单独验证轮询回退。
- **界限：** 未执行游戏启动器、Doorstop 或真实游戏脚本。CommonLib 的资产入口由测试桩接到实包；BepInEx 启动与 ME 宿主分别验证。只读游戏预制体依赖时有 {missing} 条缺游戏脚本警告；空白宿主中 HarmonyX 探测旧运行时 API 有警告。未实例化游戏角色，不含游戏贴图或对应截图。
- 使用游戏副本验证 Maker / Studio 真实启动、多人、切换服装、保存副本和重启读回、跨插件覆盖与特殊后处理。仅检测实时 Forward，不推断 VR、其他 Unity 或渲染后端兼容性。

## 分组统计

| 测试组 | 对照数 | 同条件 | 平均 MAE | 最高 MAE | 最高 RMSE | 最大通道差 |
|---|---:|---:|---:|---:|---:|---:|"""
    for g,label in TONES.items():
        subset=[x for x in ref if x["group"]==g]
        output+=f"\n| {label} | {COMMON[g]} | {len(subset)} | {mean(x['mae'] for x in subset):.4f} | {maximum(subset):.4f} | {max(x['rmse'] for x in subset):.4f} | {max(x['peak'] for x in subset)} |"
    output+="""\n\n### 六盏点光与主光

数值是与 KKS 参考的 MAE，而非光照亮度。Pixel Light Count 控制逐像素灯分配。

| Pixel Light Count | lilToon | Skin | Transparent | Lite |
|---:|---:|---:|---:|---:|"""
    for n in (1,2,3,4,5,8):
        output+="\n| "+str(n)+" | "+" | ".join(f"{get('light','lilToon'+s,'pixel'+str(n))['mae']:.5f}"
                    for s in ("","KKSSkin","Transparent","Lite"))+" |"
    output+="""\n\n## 全部变体

入口是 ME 公开纹理数；引用、直读、缓存按原着色器所有 Pass 实际纹理引用的并集统计，和 ME 列表不同。上限列是单阶段峰值，包括系统资源。基准保留预制材质初值并指定信号主贴图，组合按槽位支持启用多项效果。覆盖层默认无液体时不应该可见。

| Shader | 队列 | 入口 | 引用 | 直读 | 缓存 | SRV 上限 | 基准 MAE | 组合 MAE |
|---|---:|---:|---:|---:|---:|---:|---:|---:|"""
    for b in r["bindings"]:
        name=b["shader"]
        numbers=[r["registry"][name][0],*(b[s] for s in ("textures","referenced","direct","cached","maxSRV")),
                 *(f"{get('series',name,k)['mae']:.4f}" for k in ("default","features"))]
        output+=f"\n| [{name}](Comparison.html#series/{name}/features) | "+" | ".join(map(str,numbers))+" |"
    return output+"""

[逐帧差值](Evidence/comparison.csv) · [ME 满槽读回](Evidence/matrix.csv) · [渲染状态](Evidence/switch.csv) · [用例与平台](Evidence/suites.csv) · [断言](Evidence/assertions.tsv) · [加载链路](Evidence/chain.csv) · [绑定与程序](Evidence/bindings.csv) · [槽位路由](Evidence/slots.csv) · [校验清单](SHA256SUMS.txt)
"""


def publish(root,build,author,stage,player,reference,chain,tomlab,recompiled,dest):
    require(not dest.exists(),"Choose a fresh output directory")
    require(not {s.lower() for s in dest.parts}&{"mods","assets","abdata","bepinex","userdata"},
            "Output must not be a live project or installation")
    r=validate(root,build,stage,player,reference)
    r["chain"]=chain_results(chain,r["hashes"])
    for f in DLL:
        require(sha(recompiled/f)==r["hashes"][f],"Recompiled plugin mismatch: "+f)
    require(json.loads((recompiled/"checks.json").read_bytes())==json.loads((build/"checks.json").read_bytes()),
            "Host runtime has changed")
    files={ZIP:(stage/ZIP).read_bytes(),SOURCE:source_package(root,build,author,stage,tomlab,r)}
    for key in ("README.zh-CN.md","LICENSE","DEVELOPMENT.zh-CN.md"):
        files[key]=(BASE/key).read_bytes()
    for key in ("bindings.csv","slots.csv","audit.json","checks.json","origin.json"):
        files["Evidence/"+key]=(build/key).read_bytes()
    files["Evidence/matrix.csv"]=(player/"matrix/matrix.csv").read_bytes()
    files["Evidence/foreground.csv"]=export(r["foreground"])
    for name,k in [("comparison","pairs"),("renders","renders"),("switch","presets"),("chain","chain"),("suites","suites")]:
        files["Evidence/"+name+".csv"]=export(r[k])
    files["Evidence/assertions.tsv"]=("\n".join(r["checks"])+"\n").encode("utf-8-sig")
    files["Evidence/passes.tsv"]=("shader\tqueue\tcount\tpasses\n"+"\n".join(lines(player/"series/passes.tsv"))+"\n").encode("utf-8-sig")
    files["Evidence/integrity.json"]=json_bytes(dict(hashes=r["hashes"],source=digest(files[SOURCE]),
        tests=sha(player/"tests.txt"),player=sha(player/"inputs.txt"),referenceZip=sha(root/REFERENCE)))
    files["REPORT.zh-CN.md"]=report(r,files).encode()
    template=(BASE/"Build/Gallery.html").read_text(encoding="utf-8")
    require(template.count("__LTKK_DATA__")==1,"Gallery data tag")
    data=json.dumps(dict(version=VERSION+"-test",rows=r["images"],images=r["gallery"]),
                    separators=(",",":")).replace("<",r"\u003c")
    files["Comparison.html"]=template.replace("__LTKK_DATA__",data).encode()
    for key,text in files.items():
        if key.endswith((".md",".html",".tsv",".csv",".json")):
            require(not re.search(rb"[a-zA-Z]:[\\/]Users[\\/]|[a-zA-Z]:[\\/]Document[\\/]",text,re.I),key+" local path")
    files["SHA256SUMS.txt"]="".join(f"{digest(data)}  {name}\n" for name,data in sorted(files.items())).encode()
    dest.mkdir(parents=True,exist_ok=False)
    for name,data in files.items():
        put(dest/name,data)
        require(sha(dest/name)==digest(data),"Cannot verify copied output "+name)
    unpack(dest/ZIP,build)
    print("Published local test package",dest,sha(dest/ZIP))


if __name__=="__main__":
    parser=ArgumentParser()
    for key in ("root","build","author","stage","player","reference","chain","tomlab","recompiled","dest"):
        parser.add_argument("--"+key,required=True,type=lambda path:Path(path).resolve())
    publish(**vars(parser.parse_args()))
