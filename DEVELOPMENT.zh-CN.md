# lilToon KK | 生成和验证

这是 KK 独立移植。KKS 主项目、KK 旧试作和 P1 基准不需要改动。用户安装请用带 BepInEx 和 mods 目录的成品 ZIP，不安装源码包。验证结果见同目录 REPORT.zh-CN.md。

## 源码结构

- Build/stage.py 从 KKS 1.0.5 源码、发布清单和材质提取默认值，补 5.6 BRP 宏、Tessellation 接口、法线与 HDR 储存适配。KK 前发队列 2850，普通头发 2475。
- Build/Editor/Port.cs 依据 Runtime/Layout.cs 的索引、通道和寻址声明生成着色器。材质、预制和包均在隔离项目中通过 UnityEditor API 创建。Generated/Port 是最后一次构建的完整 Shader 源码快照；不直接修改这个副本。
- Runtime/Plan.cs、PageCache.cs、Upload.cs：按需选页、合并标量槽、GPU 上传、去重和回收。直接读图与私有页共存。用户公开纹理槽和 ST 保持独立，无需手工改图。仅对已有 mip 尝试降级。显存统计只包括派生页；临时 RT、原贴图和驱动分配不在预算内。
- ME 4.0.3 的导入 Blit 可能把新图留作当前渲染目标。Unity 5.6 此时还未生成自动 mip，直接 CopyTexture 会把错误的低分辨率层固化进缓存。Upload 仅在源是当前自动 mip 目标时临时解绑，复制后恢复。回归用例 plugin / events 在同一帧导入并替换，再和直采比较；encoding 逐层检查 Main / Skin 原尺寸和跳过两级的缓存。
- Runtime/DirectSamplers.cs 和 Shaders/LTKKSampling.cginc 负责 Unity 5.6 的实际采样器、显式梯度与 LOD。主布局标识 56201，皮肤 56202。Lite 与 LiquidOverlay 不要求缓存页，但仍使用插件绑定的采样器。液体预设只补空槽。
- Plugin/KK_LilToon.cs：BepInEx 5 入口，场景扫描与可选 Harmony 事件。外部脚本在原对象内更新像素可在主线程调用 LilToon.KK.Plugin.Invalidate(texture)，或用 SetLive(texture,true) 登记持续变化的纹理，结束时改回 false。SetEncoding 只给确知输入编码的 Texture2D 使用。Notify(gameObject) 可加速发现。Stats 用于诊断。
- Hotfix 2：默认在 ME 4.0.3 的 GetMaterials / SetMaterials 返回时仅登记渲染器，LateUpdate 合并读取最终 sharedMaterials。旧 MaterialEditorEvents 开关优先，两项均关则不装 ME 补丁。Discovery 每帧检查已知渲染器的 enabled、activeInHierarchy 和首个 sharedMaterial，不遍历全材质数组。没有通知的非首槽变更仍依赖增量扫描。隐藏期间不锁定私有页，两个完整扫描周期未出现仍回收。
- 已通知的新实例或重新启用的材质不等静默帧。优先队列每帧最多新建两页以同时恢复颜色和蒙版，常规队列仍为一页；两者共享原有上传、时间、驻留与规划预算，体积超过单帧预算的独立切片仍允许单独提交。encoding 中的 VisibilityCase 验证首帧和回收，plugin / events 比较复制后同帧改图的实际渲染，native 验证无补丁回退。
- 首次规划的优先材质若总上传量超出单帧字节预算，默认尝试用源贴图现有的 mip 组建最长边 256 的过渡页。仅在 LowerMipsOnPressure 开启、无可复用的目标页、路由一致且临时开销与目标页均在预算内时使用。完整页逐页就绪后替换，替换期间 Ready 仍为 false。没有 mip 的贴图不做缩放。VisibilityCase 验证过渡和完整页的像素、途中换图、共享、无额外空间和无 mip 回退。
- Build/presets.py 在打包时从材质模板提取切换用数字，解决 ME 继承旧 Blend、深度、裁剪等状态。不会重置贴图或颜色。小数使用无小数点指数写法，兼容逗号小数环境。Generated/manifest.xml 是最终清单，不是中间产物。
- Build/audit.py 审计 5.6 AssetBundle、DXBC 和变体关键字；package.py 生成嵌套压缩包并做 CRC 和载荷一致性检查；verify.py 与 report.py 复核最终包、参考图和启动记录。Build/Gallery.html 只是模板，请打开成品 Comparison.html。
- Tests 是跨两个版本的运行用例。Build/ChainCheck.cs 属于独立空白 Player，不链接任何待测 DLL。所有机器专用日志、宿主依赖和原生材质图像只留在测试工作目录。
- Tests/ProbeMatrix.cs 使用方向图检验盒投影、双探针混合和覆盖。Tests/Persistence.cs 仅在 5.6 测试宿主中运行；通过游戏的 Assembly-CSharp-firstpass、KKAPI、ExtensibleSaveFormat、ME 的嵌套数据类型和内嵌贴图保存器验证参数往返。空类型只供 Mono 解析签名，测试进程不加载游戏控制器。单独复测需在一次 Run.ps1 中按顺序指定 -Case "persistWrite,persistRead"，两个独立进程在同一结果目录交换测试数据。

## 重建条件

1. Windows x64，可用 D3D11、SM5、线性空间和图形桌面；安装并激活 Unity 5.6.2f1 和 2019.4.9f1，均含 Windows Player 支持。不要使用无图形模式。原实验在 RTX 4070 Ti SUPER 上进行。
2. PowerShell 7.2+，.NET SDK（测试为 9.0.315），Python（测试为 3.13.5）。Python 依赖 UnityPy==1.25.4、lz4==4.4.5、Pillow==13.0.0。源码包不包含解释器、编译器、第三方程序集或游戏数据。
3. 一个本地合法的 KK 环境，含 CharaStudio_Data/Managed、BepInEx/core、BepInEx/plugins/KK_BepisPlugins 和 KK_Plugins/KK_MaterialEditor.dll 等常规依赖。仅用作只读引用。本次验证 BepInEx 5.4.23.5、HarmonyX 2.9、KK_MaterialEditor 4.0.3.0。
4. 源码压缩包的 Reference 附带对应转换输入（KKS 1.0.5 的 Shader、清单、两张液体默认图）、前期审计模块和引擎版本文本。请另外提供项目原版 [KKS 1.0.5](https://github.com/tomTom1010-IEE/KKS_Liltoon/releases/tag/1.0.5) 作为独立基准，放在 Reference/Build/LightAB83/lilToon_KKS_v1.0.5.zipmod。固定 SHA-256：5e0b66272affeffb021dd3c3296a1875a124a9ad36d5188406f4201e74cba9cf。不要把 KKS 参考包安装到 KK。使用开发目录而不是源码包时传入 -KksRoot 对应 2019 工程，-TomLab 指向含 FeatureCheck56 的 TomX 隔离目录。
5. 工作路径必须未被占用且不在源码、游戏、TomX 或 KKS 工程下。建议使用短路径；不要共享正在打开的 Unity 项目。运行期间请不要编辑测试、Shader 和 DLL 源码。

在解压后的源码根目录以 PowerShell 7 执行（替换实际路径）：

    python -m pip install UnityPy==1.25.4 lz4==4.4.5 Pillow==13.0.0
    ./Build/TestRelease.ps1 -Work D:\Scratch\LTKK01 -GameRoot 'D:\Games\Koikatu' -Unity 'D:\Unity\5.6.2f1\Editor\Unity.exe' -ReferenceUnity 'D:\Unity\2019.4.9f1\Editor\Unity.exe'

成功后，Validated 下有用户安装包、源码包、报告、SHA256SUMS.txt、对照图和数据。指定 -Dest 可改到新的空路径。输入有缓存辅助包 Inputs/ltkkpack.unity3d；只有编辑 LTKKPack.shader 或默认图时才需要先通过 Run.ps1 -Step Helper 重建它，用新结果替换这一编译输入，再重跑全套。不得手改 Unity 序列化资产或 meta。

可用 -Author 和 -Build 指向已完成的 5.6 隔离 Author 项目和对应 Results/...-Build，复用已有完整 Shader 构建；仍然要重编两个 DLL、打包并跑完两个引擎和加载测试。Quick 只缩减变体作调试，不能通过分发检查。独立 Unity 工程会分配新的资源 ID，重新生成的 AssetBundle 文件哈希不保证跨工程相同。不要把测试目录整体分发。

## 结果解读

- 可见属性数不等于编译器引用数。bindings.csv 的 textures 来自 ME，referenced、direct、cached 统计该 Shader 全部有效 Pass 的纹理并集；maxSRV 是任一阶段单个已编译程序峰值。matrix.csv 的 activeCached 是测试填满全部公开输入时实际分配的布局路由数，可能大于某个变体最终引用的缓存槽数。
- comparison.csv 记录原始预览图的整帧差值；renders.csv 中的 changed、delta 相对于该用例选定的前态或背景，不能跨用例直接比较。默认液体为空、模板区没有写入、整型开关无效等阴性对照允许零变化。
- 真实 ME 与 Sideloader 只调用加载和编辑相关 API；独立 Player 的宿主桩不是本体。ChainCheck 使用真实 BepInEx Chainloader 和 LocalResolve，模拟指定进程名，不在实际游戏中注入或启动游戏。不能据此认定所有第三方插件、存档、照明插件和后处理兼容。
- 游戏中请先测一件服装、前发与面部，再用新场景测同材质多角色、保存、重启、换装、清空贴图、还原原材质。正式发布前再验证常用硬件、插件组合和 VRAM 压力。
