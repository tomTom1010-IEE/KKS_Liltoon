# KK / KKS · Vector 移植审计 01

[用户手册](VectorGuide.zh-CN.md) · [逐变体矩阵（CSV）](VectorMatrix.csv)

**用途**：区分「Inspector 做了换算」「同样的值却按另一种算法执行」「当前通道根本没读」。适用原版 lilToon 2.4.1 的 BRP 路径、KK v0.2.0-test Hotfix 2、KKS 1.0.5。这里只记录本次静态审计，不改变默认值、序列化、着色或插件。没有把编译宏、场景光照或贴图采样差异当成实机已复现的错误。

## 1. 口径与结果

- 固定来源：[上游 2.4.1](https://github.com/lilxyzw/lilToon/blob/e698a2f791bd28dd1aabf227c74f14bedeca3587/Assets/lilToon/Shader/lts.shader)、[KKS e931617](https://github.com/tomTom1010-IEE/KKS_Liltoon/blob/e9316172bf97761e8a20eec1b78777989b036e57/manifest.xml)、[KK 36c37d1](https://github.com/tomTom1010-IEE/KKS_Liltoon/blob/36c37d1ad8250e20af192be38d11abd0f6125458/Generated/manifest.xml)。对照 65 个上游 .shader 文件与两个发布分支各 30 个 Shader，按 **变体名 + 属性名** 关联 ShaderLab Properties 和 MaterialEditor XML。核过两个本地 zipmod 的 MaterialEditor 节点，均与对应清单相同。
- **功能向量**：每端 39 个唯一名、902 条声明、881 条 ME 行，全部以 Color 暴露；有声明无入口的 21 条都在 Gem。两端功能向量逐变体名称、默认值、ME 类型、分类与可见性一致。37 个同名上游向量的声明默认值也一致。原版其余 9 项见下文。
- **默认值复核**：逐项比对 KKS 的 30 个 m_*.mat 和 KK 的 Generated/defaults.json。KKS 有 730 条显式保存，172 条没有显式覆盖；已保存项及 KK 902 条功能向量与声明值相符（绝对误差不超过 0.000001）。未把未保存项算作全零。ME 旧卡、场景和用户改值不在这项比对中。
- **KK 物理存储**：再加 27 个 HDR 颜色名（558 条）和 11 个内部索引名（218 条），共 77 个 ShaderLab Vector 名、1678 条声明。不能按 ShaderLab 类型直接决定是否换算。多通道纹理、普通 Color、自动绑定的 ST、TexelSize 以及 HLSL 临时变量不属于这里的功能向量。调试副本不计入发布数。

### 两个独立维度

| 面板输入 → 原始值 | 数量 | 着色实现 | 数量 |
|---|---:|---|---:|
| 直填（含枚举、开关） | 24 | 对应：常用路径分量计算相符 | 12 |
| 换算（至少一项有单位或非线性转换） | 13 | 条件：分支、输入坐标或适用通道不同 | 18 |
| 专用（无上游面板） | 2 | 不同：关键公式或语义不同 | 6 |
| | | 未接入：仅声明 / 仅有入口 | 1 |
| | | 扩展：游戏专用 | 2 |

两个维度各自合计 39，不可相加。**“换算”只说明原版面板如何生成原始值，不表示将其粘贴到 ME 就能还原效果。** 例如 Blink 两项既需要换算又存在语义差异。分类以正常取值、开启对应功能且具备该 Pass 为前提；极值保护和不支持的变体另列。ME 列是可见数 / 声明数，不是实机生效数。

13 个需要换算的向量为：主图、描边、两个副层、两张发光图及两张发光蒙版的 ScrollRotate 共 8 项，ShadowAOShift 两项、GlitterParams1 一项、Blink 两项。三组溶解噪声的原版面板只有滚动，归为直填。GlitterSensitivity、TexAngle 是关联 Float，不重复计数。

## 2. 功能向量逐项索引

| ME 属性 | Category | ME | 声明默认 RGBA | 面板 | 运行时 | 证据与注意点 |
|---|---|---:|---|---|---|---|
| `LightDirectionOverride` | Base | 25/25 | 0.001,0.002,0.001,0 | 直填 | 对应 | L · 光向 / 物体跟随 |
| `MainTex_ScrollRotate` | Main | 29/29 | 0,0,0,0 | 换算 | 对应 | U · 主纹理 |
| `MainTexHSVG` | Main | 24/24 | 0,1,1,1 | 直填 | 不同 | H · A：Gamma → 校色权重 |
| `OutlineTexHSVG` | Outline | 23/24 | 0,1,1,1 | 直填 | 不同 | H · A：Gamma → 校色权重 |
| `OutlineTex_ScrollRotate` | Outline | 28/29 | 0,0,0,0 | 换算 | 对应 | U · 描边纹理 |
| `Main2ndTex_ScrollRotate` | Main2nd | 24/24 | 0,0,0,0 | 换算 | 条件 | D · B：副层独立角 / 叠加角 |
| `Main3rdTex_ScrollRotate` | Main3rd | 24/24 | 0,0,0,0 | 换算 | 条件 | D · B：副层独立角 / 叠加角 |
| `Main2ndTexDecalAnimation` | Main2nd | 23/24 | 1,1,1,30 | 直填 | 条件 | D · IsDecal 门控 / 镜像判断 |
| `Main3rdTexDecalAnimation` | Main3rd | 23/24 | 1,1,1,30 | 直填 | 条件 | D · IsDecal 门控 / 镜像判断 |
| `Main2ndTexDecalSubParam` | Main2nd | 23/24 | 1,1,0,1 | 直填 | 条件 | D · 同图集；A 保留 |
| `Main3rdTexDecalSubParam` | Main3rd | 23/24 | 1,1,0,1 | 直填 | 条件 | D · 同图集；A 保留 |
| `ShadowAOShift` | Shadow | 24/25 | 1,0,1,0 | 换算 | 对应 | S · Min、Max → 倍率、偏移 |
| `ShadowAOShift2` | Shadow | 24/25 | 1,0,1,0 | 换算 | 对应 | S · Min、Max → 倍率、偏移 |
| `MatCapBlendUV1` | MatCap | 29/30 | 0,0,0,0 | 直填 | 条件 | M · 权重相同，基准投影不同 |
| `MatCap2ndBlendUV1` | MatCap 2nd | 24/25 | 0,0,0,0 | 直填 | 条件 | M · 权重相同，基准投影不同 |
| `GlitterAtras` | Glitter | 24/24 | 1,1,0,0 | 直填 | 对应 | G · 分格数；须启用形状 |
| `GlitterParams1` | Glitter | 24/24 | 256,256,0.16,50 | 换算 | 对应 | G · 缩放、大小、密度联动灵敏度 |
| `GlitterParams2` | Glitter | 24/24 | 0.25,0,0,0 | 直填 | 对应 | G · 速度、角度、光向、随机度 |
| `EmissionMap_ScrollRotate` | Emission | 29/29 | 0,0,0,0 | 换算 | 条件 | E · Skin 第一层绕过此 UV |
| `Emission2ndMap_ScrollRotate` | Emission 2nd | 24/24 | 0,0,0,0 | 换算 | 对应 | E · 第二层发光贴图 |
| `EmissionBlendMask_ScrollRotate` | Emission | 23/24 | 0,0,0,0 | 换算 | 条件 | E · 动画蒙版基准 UV 不同 |
| `Emission2ndBlendMask_ScrollRotate` | Emission 2nd | 23/24 | 0,0,0,0 | 换算 | 条件 | E · 动画蒙版基准 UV 不同 |
| `EmissionBlink` | Emission | 29/29 | 0,0,3.141593,0 | 换算 | 不同 | B · 波形、强度基线、分量不同 |
| `Emission2ndBlink` | Emission 2nd | 24/24 | 0,0,3.141593,0 | 换算 | 不同 | B · 波形、强度基线、分量不同 |
| `DissolveParams` | Dissolve | 24/24 | 0,0,0.5,0.1 | 直填 | 对应 | A · 模式、形状、阈值、边宽 |
| `Main2ndDissolveParams` | Main2nd Dissolve | 23/24 | 0,0,0.5,0.1 | 直填 | 对应 | A · 模式、形状、阈值、边宽 |
| `Main3rdDissolveParams` | Main3rd Dissolve | 23/24 | 0,0,0.5,0.1 | 直填 | 对应 | A · 模式、形状、阈值、边宽 |
| `DissolvePos` | Dissolve | 24/24 | 0,0,0,0 | 直填 | 条件 | A · UV 线：无噪声分支不同 |
| `Main2ndDissolvePos` | Main2nd Dissolve | 23/24 | 0,0,0,0 | 直填 | 条件 | A · UV 线：无噪声分支不同 |
| `Main3rdDissolvePos` | Main3rd Dissolve | 23/24 | 0,0,0,0 | 直填 | 条件 | A · UV 线：无噪声分支不同 |
| `DissolveNoiseMask_ScrollRotate` | Dissolve | 24/24 | 0,0,0,0 | 直填 | 条件 | A · 原版只用 XY；移植也用 ZW |
| `Main2ndDissolveNoiseMask_ScrollRotate` | Main2nd Dissolve | 23/24 | 0,0,0,0 | 直填 | 条件 | A · 原版只用 XY；移植也用 ZW |
| `Main3rdDissolveNoiseMask_ScrollRotate` | Main3rd Dissolve | 23/24 | 0,0,0,0 | 直填 | 条件 | A · 原版只用 XY；移植也用 ZW |
| `DistanceFade` | Distance Fade | 23/24 | 0.1,0.01,0,0 | 直填 | 未接入 | F · 全局变量没有消费者 |
| `Main2ndDistanceFade` | Main2nd | 23/24 | 0.1,0.01,0,0 | 直填 | 不同 | F · 降序区间失效 |
| `Main3rdDistanceFade` | Main3rd | 23/24 | 0.1,0.01,0,0 | 直填 | 不同 | F · 降序区间失效 |
| `FurVector` | Fur | 6/6 | 0,0,1,0.02 | 直填 | 条件 | R · 先后变换空间不同 |
| `LiquidUVTransform` | KKS Skin / Liquid | 1/1 | 0,0,2,2 | 专用 | 扩展 | K · 偏移 XY，缩放 ZW |
| `LiquidTiling` | KKS Liquid | 1/1 | 0,0,2,2 | 专用 | 扩展 | K · 偏移 XY，缩放 ZW |

## 3. 需要优先处理的差异

**B · 闪烁，两个参数。** 原版面板 (强度 s, 方波开关 h, 速度 v, 相位 p) 保存为 (s, h, πv, πp)。原版将正弦压到 0…1，按 h 决定是否取整，再按 s 与 1 混合。当前 KK/KKS（含 Lite）按 `1 + R × saturate(A) × sin((t + B) × max(G, 0))` 计算。G = 0 时原版平滑、移植版恒定；A = 0 也会使移植版恒定。原版方波没有一一映射。平滑 v > 0 时可把均值移入 Blend，具体见手册 02。Lite 没有该 Blend；上游 Lite 是 RGB × TriMask.B × Blink，而本版还乘发光 Alpha。

核对：[原版抽屉](https://github.com/lilxyzw/lilToon/blob/e698a2f791bd28dd1aabf227c74f14bedeca3587/Assets/lilToon/Editor/lilToonPropertyDrawer.cs#L165) · [原版公式](https://github.com/lilxyzw/lilToon/blob/e698a2f791bd28dd1aabf227c74f14bedeca3587/Assets/lilToon/Shader/Includes/lil_common_functions.hlsl#L619) · [原版 Lite](https://github.com/lilxyzw/lilToon/blob/e698a2f791bd28dd1aabf227c74f14bedeca3587/Assets/lilToon/Shader/Includes/lil_common_frag.hlsl#L1873) · [KK](https://github.com/tomTom1010-IEE/KKS_Liltoon/blob/36c37d1ad8250e20af192be38d11abd0f6125458/Generated/Port/Includes/LTSKKSEmission.cginc#L4) · [KKS](https://github.com/tomTom1010-IEE/KKS_Liltoon/blob/e9316172bf97761e8a20eec1b78777989b036e57/Shader/Includes/LTSKKSEmission.cginc#L4) · [Lite](https://github.com/tomTom1010-IEE/KKS_Liltoon/blob/e9316172bf97761e8a20eec1b78777989b036e57/Shader/Includes/LTSKKSLiteForward.cginc#L48)。

**H · HSVG，两个参数。** Inspector 直接保存色相、饱和度、明度、Gamma。上游先做 `pow(abs(rgb), W)` 再转 HSV；移植版不做此幂运算，最后用 `saturate(W)` 在原图和 HSV 结果之间插值。W = 1 时通常接近；W > 1 当前都取 1。不存在一组对所有输入颜色等价的固定 HSV 值。主图还受颜色调整蒙版影响。

核对：[原版](https://github.com/lilxyzw/lilToon/blob/e698a2f791bd28dd1aabf227c74f14bedeca3587/Assets/lilToon/Shader/Includes/lil_common_functions.hlsl#L347) · [KK](https://github.com/tomTom1010-IEE/KKS_Liltoon/blob/36c37d1ad8250e20af192be38d11abd0f6125458/Generated/Port/Includes/LTSKKSCommon.cginc#L164) · [KKS](https://github.com/tomTom1010-IEE/KKS_Liltoon/blob/e9316172bf97761e8a20eec1b78777989b036e57/Shader/Includes/LTSKKSCommon.cginc#L164) · [主图入口](https://github.com/tomTom1010-IEE/KKS_Liltoon/blob/e9316172bf97761e8a20eec1b78777989b036e57/Shader/Includes/LTSKKSMain.cginc#L47) · [描边入口](https://github.com/tomTom1010-IEE/KKS_Liltoon/blob/e9316172bf97761e8a20eec1b78777989b036e57/Shader/Includes/LTSKKSOutline.cginc#L203)。

**F · 距离渐变，三个参数。** 全局 `_DistanceFade` 在两端仅声明，没有调用原版颜色、Alpha、背面及物体距离的合成逻辑。其关联的全局 Mode、Color、Rim 设置也不能替代。副层读取 XYZ，两边都不使用副层 W。原版保留 `end - start` 符号；本版除以 `max(end - start, 0.00001)`，还会限制 Z 在 0…1。默认 Z = 0 掩盖了问题。给 (3, 1, 1, 0)，深度为 1 / 2 / 4 时，原版系数为 1 / 0.5 / 0，移植版为 0 / 0 / 1。深度和阴影辅助路径也复用这个函数。

核对：[原版全局](https://github.com/lilxyzw/lilToon/blob/e698a2f791bd28dd1aabf227c74f14bedeca3587/Assets/lilToon/Shader/Includes/lil_common_frag.hlsl#L2014) · [原版副层](https://github.com/lilxyzw/lilToon/blob/e698a2f791bd28dd1aabf227c74f14bedeca3587/Assets/lilToon/Shader/Includes/lil_common_frag.hlsl#L796) · [全局声明](https://github.com/tomTom1010-IEE/KKS_Liltoon/blob/e9316172bf97761e8a20eec1b78777989b036e57/Shader/Includes/LTSKKSInput.cginc#L557) · [KK 副层](https://github.com/tomTom1010-IEE/KKS_Liltoon/blob/36c37d1ad8250e20af192be38d11abd0f6125458/Generated/Port/Includes/LTSKKSCommon.cginc#L143) · [KKS 副层](https://github.com/tomTom1010-IEE/KKS_Liltoon/blob/e9316172bf97761e8a20eec1b78777989b036e57/Shader/Includes/LTSKKSCommon.cginc#L143) · [辅助 Alpha](https://github.com/tomTom1010-IEE/KKS_Liltoon/blob/e9316172bf97761e8a20eec1b78777989b036e57/Shader/Includes/LTSKKSAlpha.cginc#L112)。

## 4. 条件差异与换算证据

**U · 主图与描边。** R/G 是 UV 每秒增量，B 是度数 × π/180，A 是圈/秒 × 2π。两端常规路径都是 ST、中心旋转、加 frac(速度 × 时间)。描边由顶点阶段计算坐标；上游常规描边在片元阶段处理。Lite 与 Fur 的背面 UV 处理也不保证与主表面一致。不能仅凭四个值相同断言整个画面逐像素一致。

核对：[原版 UV 抽屉](https://github.com/lilxyzw/lilToon/blob/e698a2f791bd28dd1aabf227c74f14bedeca3587/Assets/lilToon/Editor/lilToonPropertyDrawer.cs#L333) · [原版 UV 计算](https://github.com/lilxyzw/lilToon/blob/e698a2f791bd28dd1aabf227c74f14bedeca3587/Assets/lilToon/Shader/Includes/lil_common_functions.hlsl#L455) · [移植 UV 计算](https://github.com/tomTom1010-IEE/KKS_Liltoon/blob/e9316172bf97761e8a20eec1b78777989b036e57/Shader/Includes/LTSKKSCommon.cginc#L34) · [描边](https://github.com/tomTom1010-IEE/KKS_Liltoon/blob/e9316172bf97761e8a20eec1b78777989b036e57/Shader/Includes/LTSKKSOutline.cginc#L155)。

**D · 二、三层贴花。** 原版副层界面将角度单独写入 TexAngle（度转弧度），ScrollRotate 只调 XY 和 W；渲染时 Z 由 TexAngle 替代。本版把 TexAngle 和 Z 相加。把静态角写到独立项、Z 清零可避免叠加。图集公式在合法正整数分格、非负帧速下基本一致；本版要求 IsDecal 开启才走动画和贴花 UV。原版由 FEATURE_DECAL / ANIMATE_DECAL 编译开关决定路径，IsDecal 另控制越界裁切。原版镜像左右判断看切线手性（存在切线时），本版看 U > 0.5。固定帧时，原版速度严格等于零，本版还把绝对值小于 0.00001 当作零。

关联项：原版贴花定位界面的每个轴，非零显示缩放 s、位置 p 写为 Scale = 1/s，Offset = 0.5 - p/s。它是纹理 ST，不是 DecalSubParam，也不计入 39 项。

核对：[原版贴花面板](https://github.com/lilxyzw/lilToon/blob/e698a2f791bd28dd1aabf227c74f14bedeca3587/Assets/lilToon/Editor/lilEditorGUI.cs#L480) · [动画抽屉](https://github.com/lilxyzw/lilToon/blob/e698a2f791bd28dd1aabf227c74f14bedeca3587/Assets/lilToon/Editor/lilToonPropertyDrawer.cs#L402) · [原版图集](https://github.com/lilxyzw/lilToon/blob/e698a2f791bd28dd1aabf227c74f14bedeca3587/Assets/lilToon/Shader/Includes/lil_common_functions.hlsl#L533) · [原版分支](https://github.com/lilxyzw/lilToon/blob/e698a2f791bd28dd1aabf227c74f14bedeca3587/Assets/lilToon/Shader/Includes/lil_common_functions.hlsl#L738) · [手性](https://github.com/lilxyzw/lilToon/blob/e698a2f791bd28dd1aabf227c74f14bedeca3587/Assets/lilToon/Shader/Includes/lil_pass_forward_normal.hlsl#L341) · [移植分支](https://github.com/tomTom1010-IEE/KKS_Liltoon/blob/e9316172bf97761e8a20eec1b78777989b036e57/Shader/Includes/LTSKKSMain.cginc#L15) · [移植图集](https://github.com/tomTom1010-IEE/KKS_Liltoon/blob/e9316172bf97761e8a20eec1b78777989b036e57/Shader/Includes/LTSKKSCommon.cginc#L93)。

**E · 发光图和混合蒙版。** 普通发光图按 U 节换算。Skin 第一层只采样 UV0 经 EmissionMask_ST 变换后的 EmissionMask；构造过的第一层发光 UV 未进入这次采样。第二层正常。原版开启动画的两层 BlendMask 都从 UV0 起算，未开动画时从 uvMain 取样；移植版两层都从 uvMain 起算再套动画。主贴图 ST、滚动、视差及背面偏移会传给蒙版。

核对：[原版一层](https://github.com/lilxyzw/lilToon/blob/e698a2f791bd28dd1aabf227c74f14bedeca3587/Assets/lilToon/Shader/Includes/lil_common_frag.hlsl#L1837) · [原版二层](https://github.com/lilxyzw/lilToon/blob/e698a2f791bd28dd1aabf227c74f14bedeca3587/Assets/lilToon/Shader/Includes/lil_common_frag.hlsl#L1921) · [移植一二层](https://github.com/tomTom1010-IEE/KKS_Liltoon/blob/e9316172bf97761e8a20eec1b78777989b036e57/Shader/Includes/LTSKKSEmission.cginc#L36)。

**A · 溶解。** 正常整数模式和正宽度可直接填。移植版把模式、形状取整，宽度用绝对值并设下限；原版判断精确枚举值。原版有噪声分支和移植版的 UV 线均按 XY 单位向量点乘；上游无噪声分支却对绕中心旋转 W 弧度后的 U 做比较。分支由编译条件选择，噪声强度为 0 不代表一定走无噪声路径。要迁移后者，令 `n = (cos W, -sin W)`，把 n 写入 RG，并改阈值为 `原阈值 - 0.5 + 0.5 × (n.x + n.y)`，噪声强度置零。移植版归一化时加微小偏移，边界可能有微差。

原版三组噪声图 Inspector 只给 XY，HLSL 也只使用 XY；移植版读取完整 ScrollRotate，所以 B/A 保持零。KK 插件还读三组 DissolveParams.x，在小于 0.5 时停用对应缓存输入；不要连续插值枚举，动画请改 B。全局在普通不透明 Forward 中跳过，毛壳单独调用；Gem 的全局 Alpha 有计算但默认加法混合不等于镂空。分层使用 UV0，不随副层贴花 UV 移动。

核对：[原版溶解两路径](https://github.com/lilxyzw/lilToon/blob/e698a2f791bd28dd1aabf227c74f14bedeca3587/Assets/lilToon/Shader/Includes/lil_common_functions.hlsl#L626) · [原版面板](https://github.com/lilxyzw/lilToon/blob/e698a2f791bd28dd1aabf227c74f14bedeca3587/Assets/lilToon/Editor/lilInspector/lilMainInspectorGUI.cs#L1235) · [移植溶解](https://github.com/tomTom1010-IEE/KKS_Liltoon/blob/e9316172bf97761e8a20eec1b78777989b036e57/Shader/Includes/LTSKKSDissolve.cginc#L14) · [渲染模式](https://github.com/tomTom1010-IEE/KKS_Liltoon/blob/e9316172bf97761e8a20eec1b78777989b036e57/Shader/Includes/LTSKKSAlpha.cginc#L250) · [KK 路由](https://github.com/tomTom1010-IEE/KKS_Liltoon/blob/36c37d1ad8250e20af192be38d11abd0f6125458/Runtime/Layout.cs#L125) · [KK 门控](https://github.com/tomTom1010-IEE/KKS_Liltoon/blob/36c37d1ad8250e20af192be38d11abd0f6125458/Runtime/PageCache.cs#L491)。

**G · 闪粉。** 原版实际面板在属性组里直接换算，不要只读旧的 lilGlitParam1 抽屉或属性标签 Contrast。缩放下限 0.0000001，密度 D、大小 S 和灵敏度 Q 写成 `(256/X, 256/Y, S², 1/(1.5D)²)` 与独立 Float `max(QD, 0.25)`。反查 D 用 `1/(1.5√A)`，若灵敏度触及下限就无法唯一还原最初的 Q。Params2 不做角度单位换算；Atras 在两端都仅使用 XY。核心分量一致，但移植版对分母设下限并额外归一化混合后的相机方向和法线；中间视差或法线权重下不保证逐点相同。

核对：[实际面板](https://github.com/lilxyzw/lilToon/blob/e698a2f791bd28dd1aabf227c74f14bedeca3587/Assets/lilToon/Editor/lilInspector/lilPropertyGroupDrawerNormalMapAndReflectionSetting.cs#L226) · [Params2](https://github.com/lilxyzw/lilToon/blob/e698a2f791bd28dd1aabf227c74f14bedeca3587/Assets/lilToon/Editor/lilToonPropertyDrawer.cs#L1075) · [原版计算](https://github.com/lilxyzw/lilToon/blob/e698a2f791bd28dd1aabf227c74f14bedeca3587/Assets/lilToon/Shader/Includes/lil_common_functions.hlsl#L1212) · [原版输入](https://github.com/lilxyzw/lilToon/blob/e698a2f791bd28dd1aabf227c74f14bedeca3587/Assets/lilToon/Shader/Includes/lil_common_frag.hlsl#L1763) · [移植计算](https://github.com/tomTom1010-IEE/KKS_Liltoon/blob/36c37d1ad8250e20af192be38d11abd0f6125458/Generated/Port/Includes/LTSKKSGlitter.cginc#L69)。

**S · 阴影重映射。** 从 Min/Max 面板迁移时，若相等先把 Max 加 0.001，再算 scale = 1/(Max - Min)、offset = -Min × scale。反算 Min = -offset/scale，Max = (1 - offset)/scale，原版显示会取整到六位并限制到 [-0.01, 1.01]。两端均分别对 R、G、B 遮罩做 saturate(mask × scale + offset)。第三组只用 ShadowAOShift2.xy；原版重写时 ZW 清零，声明初值却是 (1, 0)，不影响结果。Skin 有替代输入，见手册 05。

核对：[面板](https://github.com/lilxyzw/lilToon/blob/e698a2f791bd28dd1aabf227c74f14bedeca3587/Assets/lilToon/Editor/lilInspector/lilPropertyGroupDrawerColorSetting.cs#L182) · [换算](https://github.com/lilxyzw/lilToon/blob/e698a2f791bd28dd1aabf227c74f14bedeca3587/Assets/lilToon/Editor/lilEditorGUI.cs#L951) · [原版](https://github.com/lilxyzw/lilToon/blob/e698a2f791bd28dd1aabf227c74f14bedeca3587/Assets/lilToon/Shader/Includes/lil_common_frag.hlsl#L1011) · [移植](https://github.com/tomTom1010-IEE/KKS_Liltoon/blob/e9316172bf97761e8a20eec1b78777989b036e57/Shader/Includes/LTSKKSShadow.cginc#L175)。

**M · MatCap。** 两端都用 XY 分轴混合 UV1，ZW 不读。原版非立体透视使用视线方向，正交使用相机方向；移植版用 Perspective × VRParallaxStrength 作为插值权重。原版 Lite 在顶点计算，移植 Lite 在片元计算。主系列上游采样 MatCap 用 Repeat，当前用 Clamp，超出 UV 边界时也可能改变观感。这些差异不能通过换算 BlendUV1 消除。

核对：[原版坐标](https://github.com/lilxyzw/lilToon/blob/e698a2f791bd28dd1aabf227c74f14bedeca3587/Assets/lilToon/Shader/Includes/lil_common_functions.hlsl#L550) · [非立体](https://github.com/lilxyzw/lilToon/blob/e698a2f791bd28dd1aabf227c74f14bedeca3587/Assets/lilToon/Shader/Includes/lil_common_macro.hlsl#L696) · [原版采样](https://github.com/lilxyzw/lilToon/blob/e698a2f791bd28dd1aabf227c74f14bedeca3587/Assets/lilToon/Shader/Includes/lil_common_frag.hlsl#L1542) · [移植坐标](https://github.com/tomTom1010-IEE/KKS_Liltoon/blob/e9316172bf97761e8a20eec1b78777989b036e57/Shader/Includes/LTSKKSCommon.cginc#L197) · [采样器](https://github.com/tomTom1010-IEE/KKS_Liltoon/blob/e9316172bf97761e8a20eec1b78777989b036e57/Shader/Includes/LTSKKSSampling.cginc#L84) · [KK 布局](https://github.com/tomTom1010-IEE/KKS_Liltoon/blob/36c37d1ad8250e20af192be38d11abd0f6125458/Runtime/Layout.cs#L138)。

**L / R · 光向和毛发。** 光向 W 用 0/1，原版按非零、本版按 > 0.5；本版还对接近零的变换方向做保护。Lite 没有上游的 LightDirectionOverride 属性。Fur 先混合方向与法线图，原版在物体空间乘长度再变到世界，移植版先构造归一化的世界切线基。原版沿 Z 加 0.001，当前加 0.0001。缩放和近零方向不能假定等效。

核对：[原版光向](https://github.com/lilxyzw/lilToon/blob/e698a2f791bd28dd1aabf227c74f14bedeca3587/Assets/lilToon/Shader/Includes/lil_common_functions.hlsl#L799) · [移植光向](https://github.com/tomTom1010-IEE/KKS_Liltoon/blob/e9316172bf97761e8a20eec1b78777989b036e57/Shader/Includes/LTSKKSOpenLit.cginc#L47) · [原版毛发](https://github.com/lilxyzw/lilToon/blob/e698a2f791bd28dd1aabf227c74f14bedeca3587/Assets/lilToon/Shader/Includes/lil_common_vert_fur.hlsl#L166) · [移植毛发](https://github.com/tomTom1010-IEE/KKS_Liltoon/blob/e9316172bf97761e8a20eec1b78777989b036e57/Shader/Includes/LTSKKSFur.cginc#L96)。

**K · 液体。** 两个移植专用项在两端均按 `uv × ZW + XY` 计算，再套各贴图的 ST。区域遮罩另走输入 UV，自身不受这两个向量控制。[Skin](https://github.com/tomTom1010-IEE/KKS_Liltoon/blob/e9316172bf97761e8a20eec1b78777989b036e57/Shader/Includes/LTSKKSKKSLiquid.cginc#L10) · [Overlay](https://github.com/tomTom1010-IEE/KKS_Liltoon/blob/e9316172bf97761e8a20eec1b78777989b036e57/Shader/Includes/LTSKKSLiquidOverlay.cginc#L72)。

## 5. 变体与存储边界

- [矩阵](VectorMatrix.csv)每行一个完整属性名。KK+KKS 行在两端均为功能向量。KKHdrColor 行只统计 KK 把 HDR 声明改成 Vector 的实例；其他变体里即使同名属性是普通 Color，也不计入这些行。KKPrivate 行是隐藏的缓存数据。`ME` 表示有声明且有 ME 入口，`hidden` 表示有 Vector 声明无入口，`-` 表示该类声明不存在。默认列只列功能向量。
- 每端 30 个变体：普通主系列及衍生项 16 个（含 Hair / HairFront、Gem、Skin）、Fur 6 个、Lite 5 个、折射 2 个和 LiquidOverlay 1 个。Hair 会通过 UsePass 复用其他变体，不可仅按本文件里有没有函数判断。Gem 36 项中只暴露 15 项；Lite 每个 5 项，LiquidOverlay 6 项。
- [毛壳渲染](https://github.com/tomTom1010-IEE/KKS_Liltoon/blob/e9316172bf97761e8a20eec1b78777989b036e57/Shader/Includes/LTSKKSFur.cginc#L321)不走普通 Emission、Glitter、MatCap、Outline；FurOnly 的 3 个变体即使 ME 中列出这些参数，也没有普通底层可承接。非 Only 的 Fur 底层和毛壳分开看。路径可见性不改变上表的清单计数。 反过来，上游 [Fur 片元入口](https://github.com/lilxyzw/lilToon/blob/e698a2f791bd28dd1aabf227c74f14bedeca3587/Assets/lilToon/Shader/Includes/lil_pass_forward_fur.hlsl#L139) 主要调主纹理和毛发逻辑，本版毛壳还显式调用 Main2nd / Main3rd 及全局 Dissolve，不能把毛壳上的这些效果视为上游保证。
- 原版有但两端都未移植的 9 个 Vector：`AudioLinkDefaultValue`、`AudioLinkLocalMapParams`、`AudioLinkMask_ScrollRotate`、`AudioLinkStart`、`AudioLinkUVParams`、`AudioLinkVertexStart`、`AudioLinkVertexStrength`、`AudioLinkVertexUVParams`、`FakeShadowVector`。不应将这些值塞入其他槽位。
- KK 的 [HDR 存储转换](https://github.com/tomTom1010-IEE/KKS_Liltoon/blob/36c37d1ad8250e20af192be38d11abd0f6125458/Build/stage.py#L144)用来保持 Linear 下的原始值，ME 仍按颜色编辑。27 个名称：`BackfaceColor`、`BacklightColor`、`Color`、`Color2nd`、`Color3rd`、`DissolveColor`、`DistanceFadeColor`、`DistanceFadeRimColor`、`Emission2ndColor`、`EmissionColor`、`FurRimColor`、`GemEnvColor`、`GemParticleColor`、`GlitterColor`、`LiquidColor`、`Main2ndDissolveColor`、`Main3rdDissolveColor`、`MatCap2ndColor`、`MatCapColor`、`OutlineColor`、`OutlineLitColor`、`PreColor`、`ReflectionColor`、`ReflectionCubeColor`、`RimColor`、`RimIndirColor`、`ShadowBorderColor`。其中 9 条 Gem 颜色未暴露，共 549 条 ME 颜色入口。这部分不是 XYZW 控制器，颜色 A 的作用由所在模块决定。
- KK 的 `_LTKKIndex0` 到 `_LTKKIndex8` 用于 24 个非 Lite、非 LiquidOverlay 变体；Skin 另有 `_LTKKIndex9` 和 `_LTKKIndex10`。由 [PageCache](https://github.com/tomTom1010-IEE/KKS_Liltoon/blob/36c37d1ad8250e20af192be38d11abd0f6125458/Runtime/PageCache.cs#L573) 管理，不属于材质创作输入，不能当作贴图槽或颜色保存。

- 逐项颜色用途见[手册 08](VectorGuide.zh-CN.md)。这些名称是颜色而非已打包的滑条。上游 [lilHDR](https://github.com/lilxyzw/lilToon/blob/e698a2f791bd28dd1aabf227c74f14bedeca3587/Assets/lilToon/Editor/lilToonPropertyDrawer.cs#L31) 以 max(1, RGB 最大分量) 归一化显示 Hex；只记录 Hex 会丢失高亮信息和 A。KK 与 KKS 的颜色名相同不等于每条路径都读 A，例如 [溶解](https://github.com/tomTom1010-IEE/KKS_Liltoon/blob/e9316172bf97761e8a20eec1b78777989b036e57/Shader/Includes/LTSKKSDissolve.cginc#L110) 只读 RGB，[MatCap](https://github.com/tomTom1010-IEE/KKS_Liltoon/blob/36c37d1ad8250e20af192be38d11abd0f6125458/Generated/Port/Includes/LTSKKSMatCap.cginc#L41) 使用 Alpha 混合，[Lite Rim](https://github.com/tomTom1010-IEE/KKS_Liltoon/blob/e9316172bf97761e8a20eec1b78777989b036e57/Shader/Includes/LTSKKSLiteForward.cginc#L155) 只取 RGB。

## 6. 后续验证建议

1. 固定无后处理的光照与相机，先测试全局 DistanceFade 的 RGB / Alpha、分层的升序与降序、关闭强度和相等端点。保留未修改的旧卡作为对照。
2. 对两层 Blink 分别采样整周期，比较平滑最低点、最高点、时长、相位和硬切。HSVG 用多阶灰度图测 A = 0.5、1、2，避免把曝光截断当成校色差异。
3. 对照 UV0 与已变换主图、切线镜像、蒙版动画和 UV 线两种编译路径；用非均匀缩放网格测 Fur，正交 / 透视各测 MatCap。分别检查底层和子 Pass。
4. 换算工具可以处理面板单位，不能补齐未执行的路径。若将来改着色公式，先约定旧存档、默认值和 Timeline 动画的兼容办法；当前没有选定工具或着色器改造方案。
