# lilToon KK v0.2.0-test Hotfix 2

**[下载 Hotfix 2 安装包](https://github.com/tomTom1010-IEE/KKS_Liltoon/releases/download/KK-v0.2.0-test-hotfix2/lilToon_KK_v0.2.0-test-hotfix2.zip)** · [更新说明](https://github.com/tomTom1010-IEE/KKS_Liltoon/releases/tag/KK-v0.2.0-test-hotfix2) · [离线对照与验证报告](https://github.com/tomTom1010-IEE/KKS_Liltoon/releases/download/KK-v0.2.0-test-hotfix2/lilToon_KK_v0.2.0-test-hotfix2-validation.zip) · [SHA-256 校验值](https://github.com/tomTom1010-IEE/KKS_Liltoon/releases/download/KK-v0.2.0-test-hotfix2/SHA256SUMS-hotfix2.txt)

适用于 Windows 版 Koikatu / CharaStudio，Unity 5.6.2f1，Direct3D 11，Linear。非官方移植，基于 KKS lilToon 1.0.5。**不是 Sunshine 安装包，不支持 KoikatuVR 5.6.3、其他引擎版本、DX9 或 OpenGL。** 本版仍为预发布，首次试用请先备份角色卡和场景。

Hotfix 2 修复了角色重新显示时因缓存恢复延迟而短暂变白，以及复制材质后换图可能短暂显示原材质贴图的问题。包含 Hotfix 1 的贴图导入修复。

面板里遇到 RGBA 数字框？查看 [ME 向量参数手册](https://github.com/tomTom1010-IEE/KKS_Liltoon/blob/KK/Documentation~/VectorGuide.zh-CN.md) · [English guide](https://github.com/tomTom1010-IEE/KKS_Liltoon/blob/KK/Documentation~/VectorGuide.en.md) · [KK / KKS 向量审计](https://github.com/tomTom1010-IEE/KKS_Liltoon/blob/KK/Documentation~/VectorAudit.zh-CN.md) · [变体对照表](https://github.com/tomTom1010-IEE/KKS_Liltoon/blob/KK/Documentation~/VectorMatrix.csv)。

## 安装

**从 v0.2.0-test 或 Hotfix 1 升级：** 退出游戏和 Studio，用新包中的文件**同时替换** `BepInEx/plugins/LilToonKK/` 下的 `KK_LilToon.dll` 和 `LilToon.KK.Runtime.dll`。保留原 zipmod。公开贴图槽和存档格式不变，无需重导贴图或重存角色卡、场景。

**首次安装：**

1. 退出游戏和 Studio。确认装有 KK 对应的 BepInEx 5、Sideloader 和 MaterialEditor。验证使用 BepInEx 5.4.23.5、HarmonyX 2.9、KK_MaterialEditor 4.0.3.0；没有附送上述第三方组件。
2. **移出旧版。** 如果装了 KK Prototype v0.1.1 或其他 GUID 为 tom.lilToon.KK 的 zipmod，请先备份到 mods 目录之外。不要同时加载，不要只改文件名。若试装过开发 DLL，也先移走旧的同名 DLL 和同一插件 GUID 的副本。
3. 将压缩包内 BepInEx 和 mods 两个目录合并到含 Koikatu.exe 的目录。不要把外层 zip 当 zipmod 使用，也不要二次解压里面的 zipmod。核对三份文件：
   - BepInEx/plugins/LilToonKK/KK_LilToon.dll
   - BepInEx/plugins/LilToonKK/LilToon.KK.Runtime.dll
   - mods/lilToon_KK_v0.2.0-test.zipmod
4. 重启。插件版本仍显示为 `0.2.0`。默认配置搭配 ME 4.0.3 时，BepInEx 日志应包含 `Hotfix 2: ME renderer hooks 2/2`，MaterialEditor 中应有 lilToon 等 30 项。只装 zipmod 可能显示基础色但丢失叠层或采样状态。
5. 回退：退出游戏，移走以上三份文件，恢复原来的包和卡/场景副本。配置文件 BepInEx/config/tomtom.liltoon.kk.texturecache.cfg 可保留。不需要修改游戏原文件。

## 先试这几项

- 普通衣物用 lilToon 或 lilToonCutout。开启 UseEmission2nd，独立导入 Emission2ndMap 和 Emission2ndBlendMask。分别测试换图、平铺、偏移、清空、复制材质和切换服装。法线仍用 BumpMap；Scale 25×30 时需使用可平铺的贴图。贴图、比例和偏移留在原公开槽，无需自行打包通道。
- 切换 Shader 时，ME 会按对应模板初始化混合、裁剪、深度、剔除和模板测试的关键状态，保留贴图与 UV。之后可以手动调整。读旧卡时，卡内保存的覆盖可能再次生效。普通 Transparent / TwoPassTransparent 出现黑色渐变时请先查 SrcBlend=1、DstBlend=10、Cutoff=0.001，TwoPass 还需 PreCutoff=0.001。两种 FullDepth 是硬深度版本；深度与透明度不是同一功能。Refraction、RefractionBlur、Gem 使用 GrabPass。
- 皮肤仍叫 lilToonKKSSkin。先确认主贴图、Col0..3 和继承的颜色。阴影要开启 UseShadow；接收投影还要设 ShadowReceive，并检查投影物、灯光和场景阴影。ShadowPostAO 与 UseDetailMaskForShadowPost 同开时读取 DetailMask 的 1-G；默认不开。普通法线用 NormalMap/NormalMapDetail。
- 普通头发 lilToonKKSHair 默认 2475。前发 lilToonKKSHairFront 默认 **2850**，适配 KK 的眼部模板顺序。启用游戏透眼并调 KKSFrontHairOpacity；如果卡里存了旧的 2475 覆盖，请在 ME 重置前发队列。自定义眼材质需在前发之前向模板写入 Ref 2。自定义睫毛/眼 Shader 不一定满足此条件。
- lilToonKKSLiquidOverlay 是额外的透明覆盖材质。需要区域遮罩及对应 liquid 参数。默认队列 3050，在本次 BRP 测试中和 KKS 原包一样不接收屏幕空间主光投影；不要据此判断所有变体的接收阴影都失效。
- 使用点光时先检查 Pixel Light Count，建议从 4 开始。多盏灯的分配、探针、其他 Shader 的模板以及后处理都可能影响实机观感。

## 范围与限制

这是 KK 安装包，保留 KKS 的材质名和大部分接口，不等于两款游戏的卡或场景可以直接互读。旧 KK 试作版的手工合图输入（如 AnisotropyPackedTex、GlitterPackedTex）不会自动拆分，请使用原独立贴图重设。Unity 5.6 不支持的 ZClip 系列没有暴露；本包面向实时 Forward，不包含专门烘焙光照贴图变体。ReflectionCubeTex 需要实际 Cubemap，普通二维 PNG 不能替代。

插件按需生成私有纹理数组，不重写原图，不接管其他 shader。Hotfix 2 优先恢复重新显示的角色、替换的主材质和 ME 副本。长时间隐藏仍会回收缓存。大图与蒙版需要分帧上传时，条件允许会先用原图已有的低分辨率 mip，再恢复目标清晰度。多角色一起显示、冷启动、没有 mip 或预算不足时仍可能暂用默认值。其他插件在同一纹理对象内重绘时仍需调用 Invalidate / SetLive。

默认 `FastMaterialRefresh=true`，只监听 ME 的 GetMaterials / SetMaterials，首次加载有一次性补丁开销。旧配置 `MaterialEditorEvents=true` 会改用旧版四个 ME 事件，不会同时启用两套。遇到插件冲突时可将两个选项都设为 false 并重启，保留场景轮询、已知渲染器重新显示和主材质替换检测，ME 新增槽位的发现可能变慢。

单材质最多 8 组缓存页，单种寻址最多 7 组；尺寸、格式、色彩空间、mip 链和寻址差异会增加组数。默认缓存预算按显存分档 256/512/768 MiB，只统计派生页，不含原图或游戏资源。超限会尝试已有低 mip，仍无法容纳的槽会退回默认值并警告。遇到缺图可先减少同一材质的异形分辨率、关闭不用的特效，检查日志。实时动态图、特殊 RT 格式和极端混合尺寸不是无限制支持。

独立 Unity Player 中的 570 张稳定渲染图与 Hotfix 1 逐字节一致。CharaStudio 已实测角色隐藏与重新显示、隐藏时换图、双角色共享蒙版及重启后场景读回。尚未覆盖 Maker 手动换装或所有插件组合。遇到问题请提供变体名、材质名、开关、队列、分辨率、复现步骤和去除私人信息的 BepInEx 日志片段。无需发送私人角色卡。

MIT 许可见 LICENSE。非官方 lilToon / KK 移植，与游戏和上游作者无隶属关系。
