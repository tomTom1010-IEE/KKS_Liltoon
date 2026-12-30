# lilToon KK / KKS · ME 向量参数手册

**初版 01　｜　KK 0.2.0-test Hotfix 2　·　KKS 1.0.5　·　对照 lilToon 2.4.1**

[English](VectorGuide.en.md) · **简体中文**

在 Material Editor（ME）里搜索参数名，不带开头的 `_`。如果原版是四个控件，ME 却只有一排 RGBA 输入框，先在下表找功能。这里的 **R / G / B / A 通常是 X / Y / Z / W 四个数，不是颜色。** 请直接填数字，不用调色盘，不要除以 255。

| 你要调什么 | 搜索这些名字 | 最容易踩的坑 |
|---|---|---|
| 闪粉大小、密度 | `GlitterParams1` | 密度越大，填入 A 的数反而越小 |
| 自发光闪烁 | `EmissionBlink` | 当前 G 是角速度，A 是混合权重 |
| 溶解进度 | `DissolveParams` | R 选模式，B 控进度，A 是亮边宽度 |
| 贴图移动、旋转 | `ScrollRotate` | 角度要用弧度；副层静态角另填 |
| 阴影范围 | `ShadowAOShift` | 填倍率和偏移，不要填 Min 和 Max |
| 主色、描边调色 | `HSVG` | 当前 A 是校色混合权重，不是 Gamma |
| 远近渐变 | `DistanceFade` | 全局项未生效，第二、三层只建议正向 |
| 图集、光向、毛发 | `Decal`、`LightDirection`、`FurVector` | 先确认变体和开关 |

### 先分清数值来源

- **看 Unity 面板截图**：按各节的“换算”填写。即使按 Alt 显示了 `.x` 等名称，数值仍可能是面板换算过的。
- **读原版材质的原始 Vector**：通常跳过面板换算；遇到“逻辑不同”仍须调整。已有 KK / KKS 的 ME 值不要再换算一次。
- **真正的颜色**：`GlitterColor`、`EmissionColor`、`DissolveColor`、`MatCapColor` 等照常调色。A 是否控制强度看具体效果，不是统一的材质透明度。

> 手册中的四元组一律按 **R、G、B、A** 排列。开关填 0 或 1。未使用的分量保留默认值。先在材质副本上试，尤其是已有 Timeline 动画的场景。

## 01　闪粉 Glitter

先设 `UseGlitter = 1`。闪粉分布用 `GlitterUVMode` 选 UV0 或 UV1，颜色和区域由 `GlitterColor`、`GlitterColorTex` 控制。调大小与密度时，不要改颜色贴图下面的 Scale。

### GlitterParams1　从原版面板换算

| ME | 原版面板值 | 填入的数 | 直接在 ME 调节时 |
|---|---|---|---|
| R | 横向缩放 X | `256 / X` | 增大后横向格子更细 |
| G | 纵向缩放 Y | `256 / Y` | 增大后纵向格子更细 |
| B | 颗粒大小 S | `S × S` | 越大，单颗覆盖越大 |
| A | 密度 D | `1 / (1.5 × D)²` | 越大，同时亮起的点越少 |

**联动参数**：`GlitterSensitivity = max(0.25, 面板灵敏度 × D)`。这是单独的数值框。修改密度时记得一起重算。原版 S 范围 0 到 2，D 范围 0.001 到 1，X、Y 应为正数。

### GlitterParams2 和 GlitterAtras　直接填

| 参数 | R | G | B | A |
|---|---|---|---|---|
| `GlitterParams2` | 闪烁速度 | 角度限制 | 光向影响 | 颜色随机度 0 到 1 |
| `GlitterAtras` | 图集列数 | 图集行数 | 不用 | 不用 |

`GlitterParams2.R = 0` 只停止时间动画，移动镜头仍可能改变闪点。G 为 0 时不做角度限制，B 也不会通过这项限制产生影响。名称确实拼作 `Atras`。只在 `GlitterApplyShape = 1` 时按 `GlitterShapeTex` 的分格设置，普通闪粉用 `(1, 1, 0, 0)`。

### 示例　还原面板上的细长闪粉

原版缩放 (0.1, 100)、大小 1、密度 0.03、灵敏度 15、速度 0.25。把下面三行一起填入：

| 参数 | ME 数值 |
|---|---|
| `GlitterParams1` | **(2560, 2.56, 1, 493.82716)** |
| `GlitterSensitivity` | **0.45** |
| `GlitterParams2` | **(0.25, 0, 0, 0)** |

想从中性设置开始，先用声明默认值 `(256, 256, 0.16, 50)` 和灵敏度 `0.25`。现有卡里的 A = 200 是另一组密度，不必强制重置。

## 02　自发光 Emission

开启 `UseEmission`。普通版先放入 `EmissionMap`，检查 `EmissionColor.A`、`EmissionBlend` 和 `EmissionBlendMask` 不要把效果压到零。叠加模式为 `EmissionBlendMode = 1`。第二层开关为 `UseEmission2nd`。

### EmissionBlink / Emission2ndBlink　逻辑不同

| 分量 | 原版 Unity 面板 | 当前 KK / KKS 的含义 |
|---|---|---|
| R | 强度 s | 振幅，先试 0.5 |
| G | 平滑 0、硬切 1 | 角速度，单位弧度/秒 |
| B | 速度 v | 时间偏移，单位秒 |
| A | 相位 p | 闪烁混合权重 0 到 1 |

要每 T 秒循环一次，G 填 `6.283185 / T`。先试 **(0.5, 3.141593, 0, 1)**，周期 2 秒。R、G、A 任何一项为 0 都不会随时间闪烁。B 不是速度。过亮时先降低 Blend，避免亮部被截断。

### 复现原版的平滑闪烁

只适用于原版平滑模式、速度 v > 0。以下输入是**面板值**，不是材质原始值。用 π ≈ 3.141593。先记下原本的混合量 L，再填：

| 项目 | 当前 ME 数值 |
|---|---|
| Blink 的 R / G / B / A | `s / (2 - s)`，`π × v`，`p / v`，`1` |
| `EmissionBlend` 或 `Emission2ndBlend` | `L × (1 - s / 2)` |

**示例**：原版强度 0.8、平滑、速度 0.5、相位 0.1、混合量 1。填 `EmissionBlink = (0.666667, 1.570796, 0.2, 1)`，`EmissionBlend = 0.6`。保留原有颜色及 A。闪烁系数的周期为 4 秒，范围 0.2 到 1，不保证不同光照下绝对亮度一致。

- 原版硬切闪烁没有对应开关。可用 Timeline 对混合量做阶梯关键帧，不要把 G 当硬切开关。
- **Lite** 没有独立的 Blend，不能照搬补偿公式；还受 `TriMask.B` 和当前发光 Alpha 影响。
- **KKSSkin** 第一层用 `EmissionMask`、`EmissionIntensity`、`EmissionMaskMode`，不是普通发光贴图。要滚动独立发光图可用第二层。

## 03　溶解 Dissolve

先用普通 **Cutout** 变体和一张黑白渐变图验证。把图放到 `DissolveMask`，将 `DissolveNoiseStrength` 暂设 0。输入 **DissolveParams = (1, 0, 0.5, 0.1)**，应该只保留红通道大于 0.5 的区域。白底图配合固定阈值可能整片一起消失。

### DissolveParams　四个数直接填

| 通道 | 含义 | 填法 |
|---|---|---|
| R | 模式 | 0 关，1 Alpha 蒙版，2 UV，3 模型局部位置 |
| G | 形状 | 0 从中心向外，1 沿方向；蒙版模式忽略 |
| B | 阈值 | 增大时保留区域减少；蒙版动画可从 -1 扫到 2 |
| A | 亮边宽度 | 先试 0.1；不是整体透明度或裁切羽化 |

`DissolveMask`、`DissolveNoiseMask` 都读取 **R**，不是贴图 A。噪声贡献为 `(噪声 R - 0.5) × DissolveNoiseStrength`。`DissolveColor` 的 RGB 直接给亮边加色，不用打开自发光。

**示例**：原版 Alpha、阈值 -1、宽度 0.15、扰动 0.1，对应 `(1, 0, -1, 0.15)`，另填 `DissolveNoiseStrength = 0.1`。此时通常全可见。要预览中间帧，把 B 改成 0.5，不是改 A。

### DissolvePos　点与方向

| 模式 | R、G、B 的用法 | 例子 |
|---|---|---|
| UV 点 | U、V 是中心，B 不用 | `(0.5, 0.5, 0, 0)` |
| UV 线 | U、V 是方向，B 不用 | `(1, 0, 0, 0)` 沿 U |
| 位置点 / 线 | 局部 X、Y、Z 为中心或方向 | `(0, 1, 0, 0)` 沿局部 Y |

当前 A 不参与计算。线模式不要填零向量。原版**无噪声编译路径**的 UV 线用 W 旋转，迁移时需要重设方向与阈值。原版有噪声路径和当前版都按方向投影。

### 只溶解第二层或第三层

用 `Main2ndDissolveParams`、`Main2ndDissolvePos` 或 `Main3rdDissolveParams`、`Main3rdDissolvePos`，并开启相应 Main 层。层蒙版仍看 UV0。全局与分层噪声的滚动见下一节。

> 普通 Opaque、Opaque Tessellation 和 KKSSkin 的主表面不做全局溶解。分层溶解不等于整个物体消失。Gem 和折射有独立合成，也不要拿它们验证普通镂空。

## 04　贴图滚动、旋转与贴花

### ScrollRotate　先看是哪张贴图

普通滚动参数默认 `(0, 0, 0, 0)`。R、G 是每秒增加的 U、V；B 是初始角度（弧度）；A 是角速度（弧度/秒）。Unity 面板的角度乘 `π / 180`，每秒圈数乘 `2π`。贴图下方的 Offset 和 Scale 是另一组静态数值。

| ME 名称 | 注意事项 |
|---|---|
| `MainTex_ScrollRotate` | 主贴图，普通四分量换算 |
| `OutlineTex_ScrollRotate` | 描边贴图；需有描边通道并开启描边 |
| `EmissionMap_ScrollRotate` | 第一层发光；KKSSkin 第一层不读此变换结果 |
| `Emission2ndMap_ScrollRotate` | 第二层发光，普通四分量换算 |
| `EmissionBlendMask_ScrollRotate` | 第一层发光蒙版，基于已变换的主 UV |
| `Emission2ndBlendMask_ScrollRotate` | 第二层发光蒙版，同上 |
| `Main2ndTex_ScrollRotate` | 副层角度另填 `Main2ndTexAngle`，B 留 0 |
| `Main3rdTex_ScrollRotate` | 副层角度另填 `Main3rdTexAngle`，B 留 0 |
| `DissolveNoiseMask_ScrollRotate` | 原版只填 R、G；建议 B、A 留 0 |
| `Main2ndDissolveNoiseMask_ScrollRotate` | 第二层噪声，规则同上 |
| `Main3rdDissolveNoiseMask_ScrollRotate` | 第三层噪声，规则同上 |

**示例**：每秒 U 加 0.1、初始 90°、每秒半圈，主贴图填 `(0.1, 0, 1.570796, 3.141593)`。换到第二层时填 `(0.1, 0, 0, 3.141593)`，再设 `Main2ndTexAngle = 1.570796`。本版会把 B 和独立角度相加，不能重复填写。

**发光蒙版跟着底图跑？** 原版开启动画时从 UV0 开始，当前从主 UV 开始。先把主图 Offset 归零、Scale 设 1、滚动清零，并关闭视差再比对。即使四个值都一样，基准 UV 不同也会错位。

### 贴花图集　Main2nd / Main3rd

开启对应的 `UseMain2ndTex` 和 `Main2ndTexIsDecal`，第三层同理。图集数字可直接填。

| 参数 | R、G | B | A |
|---|---|---|---|
| `Main2ndTexDecalAnimation`、`Main3rdTexDecalAnimation` | 列、行 | 总帧数 | 每秒帧数 |
| `Main2ndTexDecalSubParam`、`Main3rdTexDecalSubParam` | 有效横、纵缩放 | 向单格中心收缩量 | 保留 1 |

4 列 2 行、8 帧、每秒 12 帧，填 `(4, 2, 8, 12)` 和 `(1, 1, 0, 1)`。速度为 0 时 B 变成从 0 开始的**帧编号**，首帧填 0。手工填正整数列、行；移动位置用贴图自身的 Offset。

## 05　光照、阴影与 MatCap

### Base · LightDirectionOverride

R、G、B 是光向偏移 X、Y、Z，A 为是否跟随物体：0 世界空间，1 物体空间。直接填，默认 `(0.001, 0.002, 0.001, 0)`。这组值会与主光和环境方向相加，不是绝对光源位置，也不是光源颜色。不要为了凑长度 1 而做归一化。

### Shadow · ShadowAOShift / ShadowAOShift2

先开 `UseShadow`，确认 `ShadowBorderMask` 有灰度变化。Unity 原版面板给每层 Min、Max，ME 需要**倍率、偏移**。一层占两个数。

| 参数 | R | G | B | A |
|---|---|---|---|---|
| `ShadowAOShift` | 第一层倍率 | 第一层偏移 | 第二层倍率 | 第二层偏移 |
| `ShadowAOShift2` | 第三层倍率 | 第三层偏移 | 不用 | 不用 |

- 倍率 = `1 / (Max - Min)`，偏移 = `-Min × 倍率`。两端相等时原版先给 Max 加 0.001。
- 例如第一层 Min = 0.2、Max = 0.8，第二层不改。填 `ShadowAOShift = (1.666667, -0.333333, 1, 0)`。输入灰度 0.2 对应 0，0.8 对应 1。
- 两组声明默认值均为 `(1, 0, 1, 0)`。负偏移是正常数值。若已有 Scale、Offset 原始值，直接填，别再算一次。

**KKSSkin 例外**：同时启用 `ShadowPostAO` 和 `UseDetailMaskForShadowPost` 时，三层都取 `1 - DetailMask.G` 再各自重映射。关掉后回到独立的 `ShadowBorderMask`。这不是场景投影的接收开关。

### MatCap · BlendUV1

`MatCapBlendUV1`、`MatCap2ndBlendUV1` 的 R 表示横向采用 UV1 的比例，G 表示纵向比例。范围 0 到 1，B、A 保留 0。开对应的 `UseMatCap` 或 `UseMatCap2nd`。

| 想要的效果 | 填入值 |
|---|---|
| 正常随法线和视角变化 | `(0, 0, 0, 0)` |
| 横向随视角，纵向固定在 UV1 | `(0, 1, 0, 0)` |
| 两轴均使用模型 UV1 | `(1, 1, 0, 0)` |

没有可用 UV1 时先用全零。混合的是坐标，不是颜色或亮度。透视效果不同可先对照 `MatCapPerspective` 和 `MatCapVRParallaxStrength`，再调这两个数。

## 06　调色与距离渐变

### MainTexHSVG / OutlineTexHSVG　第四项不同

主色和描边分别调整。默认 **(0, 1, 1, 1)**。这是四个控制量，不能用调色盘混成一个颜色。

| ME | 原版含义 | 当前 KK / KKS |
|---|---|---|
| R | 色相偏移 | 直接填，按一圈为 1；原版范围 -0.5 到 0.5 |
| G | 饱和度倍率 | 直接填；0 去色，1 保持 |
| B | 明度倍率 | 直接填；1 保持，结果受上限限制 |
| A | Gamma 指数 | **校色结果与原图的混合权重**，限制为 0 到 1 |

要看纯粹的 HSV 效果，A 保持 1。试 `(0, 0, 1, 1)` 去色，或 `(0, 0, 1, 0.5)` 半去色。主贴图还受到 `MainColorAdjustMask` 影响。A 填 0 会绕过这步 HSV 校色。

**原版 Gamma ≠ 1 时不能靠换算复现。** 例如原版把中灰 0.5 以 Gamma 2 处理成 0.25；当前输入 `(0, 1, 1, 2)` 仍约为 0.5。需要精确还原时，先在纹理副本中处理 Gamma，保留未处理的原图。

### Distance Fade　分清全局与副层

| ME 参数 | 当前效果 |
|---|---|
| `DistanceFade` | 全局项有输入框，但当前着色路径未读取，调整不会生效 |
| `Main2ndDistanceFade` | 调整第二层的 Alpha |
| `Main3rdDistanceFade` | 调整第三层的 Alpha |

分层值按 **(起始距离, 结束距离, 强度, 保留)** 填。距离按场景单位。R、G、B 直接填，A 保持 0。默认 `(0.1, 0.01, 0, 0)` 因为 B = 0，不生效。

**可靠示例**：启用第二层，把 `Main2ndTexAlphaMode` 设 0，填 `Main2ndDistanceFade = (1, 3, 1, 0)`。距离 1 以内隐藏这一层，到 2 时显示一半，到 3 及以外完全显示。

> **当前只建议结束距离大于起始距离。** 反过来填不能得到原版的远处淡出，可能突然跳变。不要只把默认的 B 拉到 1。需要远处淡出时，可暂用 Timeline 按镜头关键帧调副层颜色 A。

## 07　毛发、液体和变体限制

### Fur · FurVector

`FurVector` 按 **(切线方向, 副切线方向, 法线方向, 长度)** 填。只在六个 Fur 变体中提供。默认 `(0, 0, 1, 0.02)` 沿法线生长。先用 `(0.3, 0, 1, 0.02)` 测试倾斜，想变长再增加 A。

前三个数是方向，不要全填 0。顶点色、方向贴图、重力和长度遮罩会一起影响结果。原版先在物体空间生成向量再变换，本版使用世界空间的切线基；模型有缩放时，长度可能要单独调整。

### KKS Skin / Liquid 与 KKS Liquid

以下两项为移植版独有，**KK 和 KKS 都可用**。与 Unity 内部的贴图 ST 顺序不同，这里先写偏移，再写缩放。

| 名称 | 变体 | R、G | B、A |
|---|---|---|---|
| `LiquidUVTransform` | lilToonKKSSkin | U、V 偏移 | U、V 缩放 |
| `LiquidTiling` | lilToonKKSLiquidOverlay | U、V 偏移 | U、V 缩放 |

两者默认 `(0, 0, 2, 2)`。例如 `(0.1, 0, 4, 4)` 表示先将 UV 乘 4，再沿 U 偏移 0.1。影响液体花纹和法线，不会一起移动区域遮罩；贴图自己的 Scale 和 Offset 仍会叠加。

### 有参数却调不出效果时

| 变体 | 先检查 |
|---|---|
| Lite 系列 | 只有主图滚动、第一层 MatCap UV、发光滚动、闪烁与描边滚动这 5 项功能向量 |
| Gem | ME 仅列 15 项功能向量，不提供完整副层、描边和 MatCap UV 控件。全局溶解不是普通裁切 |
| Fur / FurOnly | 毛壳本身不执行普通发光、闪粉和 MatCap。FurOnly 没有普通底层和描边通道 |
| KKSSkin | 第一层发光改用皮肤遮罩；普通全局溶解不可用 |
| Hair / HairFront | 沿用主系列参数，前发眼部透视另受模板和透明度控制 |
| KKSLiquidOverlay | 独立覆盖材质，只有光向、两组阴影、两组 MatCap UV 和液体平铺 |

查不到参数，先清空 ME 筛选并核对材质变体；能看到但没变化，再检查对应功能开关、蒙版和本页限制。表中填法针对上述版本，属于源码对照说明，不代表所有游戏场景已逐项实测。

## 08　KK 中以 Vector 保存的 HDR 颜色

以下 27 个名字在部分 KK 变体里也声明为 Vector，但功能是**颜色**。KKS 对应项为 HDR Color。它们不需要做闪粉、角度或向量公式换算。不是每个变体都有所有颜色；同名项在其他变体也可能是普通 Color。

### A 通道用在哪里

| ME 名称 | RGB 与 A 的用途 |
|---|---|
| `Color`、`Color2nd`、`Color3rd` | 主图或副层着色；A 参与相应 Alpha，最终由模式决定。Skin 主色另用 Col0 等 |
| `BackfaceColor`、`BacklightColor` | 背面颜色混合、逆光贡献；A 分别控制权重 |
| `EmissionColor`、`Emission2ndColor` | 发光颜色；A 影响发光贡献，不是物体透明度 |
| `GlitterColor` | 闪粉颜色；A 影响闪粉叠加强度 |
| `MatCapColor`、`MatCap2ndColor` | 采样颜色乘 RGB；A 与对应 Blend、蒙版等一起控制混合 |
| `ReflectionColor`、`ReflectionCubeColor` | 前者 A 参与高光和反射混合，后者只用 RGB 调环境贴图 |
| `RimColor`、`RimIndirColor` | 边缘光与背光侧颜色；A 为各自权重。Lite 的 RimColor 只用 RGB |
| `OutlineColor`、`OutlineLitColor` | 描边颜色 A 参与描边 Alpha，受光色 A 控制受光混合 |
| `PreColor` | 预通道颜色；A 会影响预通道 Alpha 和裁切，不要随意清零 |
| `LiquidColor` | Skin 中 A 控制液体颜色覆盖；Overlay 中参与覆盖率 |
| `DissolveColor`、`Main2ndDissolveColor`、`Main3rdDissolveColor` | 亮边只取 RGB；亮边位置与宽度由 Params 控制 |
| `GemEnvColor`、`GemParticleColor`、`FurRimColor`、`ShadowBorderColor` | 对应宝石环境、粒子、毛发边缘光和阴影边缘；这些路径只取 RGB |
| `DistanceFadeColor`、`DistanceFadeRimColor` | 全局距离渐变未接入，调这两项也不会生效 |

### 只有原版截图时

Unity 的 lilToon HDR 色块旁的十六进制值不一定包含全部亮度信息，也不包含 A。颜色很亮时，先核对 HDR 强度、Alpha 和混合量，最好直接对照材质原始 RGBA。不要把十六进制色值当作四个向量分量。

> **调 MatCap 只有明暗变化？** 先把对应 Blend 暂时降到 0.2，再换一个明显偏色的 RGB。白色高光过亮、叠加后被截到白色时，色相变化会很难看出。确认后再逐步调回强度。
