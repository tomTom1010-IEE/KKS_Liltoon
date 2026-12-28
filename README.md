# lilToon for Koikatu (KK)

**[Download KK v0.2.0-test Hotfix 1](https://github.com/tomTom1010-IEE/KKS_Liltoon/releases/download/KK-v0.2.0-test-hotfix1/lilToon_KK_v0.2.0-test-hotfix1.zip)** · [Release notes](https://github.com/tomTom1010-IEE/KKS_Liltoon/releases/tag/KK-v0.2.0-test-hotfix1) · [中文安装说明](README.zh-CN.md) · [KKS / Sunshine](https://github.com/tomTom1010-IEE/KKS_Liltoon/tree/master)

An unofficial port of [lilToon](https://github.com/lilxyzw/lilToon) for **Windows Koikatu and CharaStudio** (Unity 5.6.2f1, Direct3D 11, Linear, Forward). This branch targets classic KK, not Koikatsu Sunshine or VR.

All 30 variants from the KKS 1.0.5 port are available. The runtime packs textures into private GPU pages as needed. MaterialEditor keeps the original texture slots and independent scale and offset controls. You do not need to combine masks by hand.

## Install

**Upgrading from v0.2.0-test?** Close the game and Studio, then replace only `BepInEx/plugins/LilToonKK/LilToon.KK.Runtime.dll` from the Hotfix 1 installer. The existing zipmod, other DLL and save format are unchanged.

1. Close the game and Studio. Install the KK versions of BepInEx 5, Sideloader and MaterialEditor first.
2. Move the old KK Prototype v0.1.1 or any other zipmod with GUID `tom.lilToon.KK` **outside** the `mods` directory. Back up your cards and scenes.
3. Extract **`lilToon_KK_v0.2.0-test-hotfix1.zip`** into the folder containing `Koikatu.exe`. Merge both `BepInEx` and `mods`. Keep the inner zipmod intact. Both DLLs and the zipmod are required.
4. Restart and check for `lilToon KK texture cache 0.2.0` in the BepInEx log. Test on copies before saving. The old prototype's manually packed maps are not automatically split.

**中文：** 本分支仅适用于原版 KK。先把同 GUID 的旧包移出 `mods`，再将安装包里的 `BepInEx` 和 `mods` 一起解压到游戏根目录。不要只装 zipmod。皮肤、头发和液体变体的名称保留了 `KKS` 字样。详见[安装、回退与已知限制](README.zh-CN.md)。

## Validation

The [offline comparison and test report](https://github.com/tomTom1010-IEE/KKS_Liltoon/releases/download/KK-v0.2.0-test-hotfix1/lilToon_KK_v0.2.0-test-hotfix1-validation.zip) contains 384 paired renders. Extract it and open `Validation/Comparison.html` locally. The isolated tests use Unity 5.6.2f1 and the KKS 1.0.5 reference on Unity 2019.4.9f1. They do not replace in-game Maker, Studio or plugin compatibility testing.

## Source

- [Runtime](Runtime) and [Plugin](Plugin): texture cache, samplers and BepInEx integration.
- [Build](Build), [Shaders](Shaders) and [Tests](Tests): port generator, sampling helpers and validation suites.
- [Reference](Reference): pinned build inputs. Download the [KKS 1.0.5 zipmod](https://github.com/tomTom1010-IEE/KKS_Liltoon/releases/download/1.0.5/lilToon_KKS_v1.0.5.zipmod) separately into `Reference/Build/LightAB83/` for the build only. Do not install it in KK.
- [Generated](Generated): shader and manifest snapshots, not the editable source of the port.
- [Build instructions](DEVELOPMENT.zh-CN.md) · [Source checksums](SOURCE-SHA256.txt) · [MIT license](LICENSE)

This is an independent community port, not an official release from the game or upstream shader authors.
