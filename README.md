# lilToon for Koikatu (KK)

[ME vector guide](Documentation~/VectorGuide.en.md) · [中文手册](Documentation~/VectorGuide.zh-CN.md) · [Vector audit (中文)](Documentation~/VectorAudit.zh-CN.md) · [Variant matrix](Documentation~/VectorMatrix.csv)

**[Download KK v0.2.0-test Hotfix 2](https://github.com/tomTom1010-IEE/KKS_Liltoon/releases/download/KK-v0.2.0-test-hotfix2/lilToon_KK_v0.2.0-test-hotfix2.zip)** · [Release notes](https://github.com/tomTom1010-IEE/KKS_Liltoon/releases/tag/KK-v0.2.0-test-hotfix2) · [Checksums](https://github.com/tomTom1010-IEE/KKS_Liltoon/releases/download/KK-v0.2.0-test-hotfix2/SHA256SUMS-hotfix2.txt) · [中文安装说明](README.zh-CN.md) · [KKS / Sunshine](https://github.com/tomTom1010-IEE/KKS_Liltoon/tree/master)

An unofficial port of [lilToon](https://github.com/lilxyzw/lilToon) for **Windows Koikatu and CharaStudio** (Unity 5.6.2f1, Direct3D 11, Linear, Forward). This branch targets classic KK, not Koikatsu Sunshine or VR.

All 30 variants from the KKS 1.0.5 port are available. The runtime packs textures into private GPU pages as needed. MaterialEditor keeps the original texture slots and independent scale and offset controls. You do not need to combine masks by hand.

## Install

**Upgrading from v0.2.0-test or Hotfix 1?** Close the game and Studio. Replace **both** `KK_LilToon.dll` and `LilToon.KK.Runtime.dll` in `BepInEx/plugins/LilToonKK/` with the files from Hotfix 2. Keep the existing zipmod. You do not need to reimport textures or resave cards and scenes.

For a first install:

1. Close the game and Studio. Install the KK versions of BepInEx 5, Sideloader and MaterialEditor first.
2. Move the old KK Prototype v0.1.1 or any other zipmod with GUID `tom.lilToon.KK` **outside** the `mods` directory. Back up your cards and scenes.
3. Extract **`lilToon_KK_v0.2.0-test-hotfix2.zip`** into the folder containing `Koikatu.exe`. Merge both `BepInEx` and `mods`. Keep the inner zipmod intact. Both DLLs and the zipmod are required.
4. Restart. With default settings and MaterialEditor 4.0.3, look for `Hotfix 2: ME renderer hooks 2/2` in the BepInEx log. The plugin version is still `0.2.0`. Test on copies before saving. The old prototype's manually packed maps are not automatically split.

**中文：** 本分支仅适用于原版 KK。已装 v0.2.0-test 或 Hotfix 1 的用户请同时替换两个 DLL，保留原 zipmod。首次安装请将安装包中的 `BepInEx` 和 `mods` 一起解压到游戏根目录。详见[安装、回退与已知限制](README.zh-CN.md)。

## Hotfix 2

The cache now prioritizes characters when they become visible again. This fixes the delay that could briefly turn a face white. Copied materials no longer display another instance's cached textures while MaterialEditor applies a replacement. For large maps and masks, the cache can show a lower mip while the full textures upload. Without suitable mipmaps or enough free memory, some slots may still show their defaults briefly.

## Validation

All 570 settled KK renders matched Hotfix 1 byte for byte. CharaStudio checks covered hiding and showing characters, changing textures while hidden, shared masks, and reloading a scene after restarting Studio. These checks do not cover every Maker or plugin setup.

The [offline comparison and test report](https://github.com/tomTom1010-IEE/KKS_Liltoon/releases/download/KK-v0.2.0-test-hotfix2/lilToon_KK_v0.2.0-test-hotfix2-validation.zip) includes 384 paired KK and KKS renders. Extract it and open `Validation/Comparison.html` locally, or [view the comparison online](https://tomtom1010-iee.github.io/KKS_Liltoon/).

## Source

- [Runtime](Runtime) and [Plugin](Plugin): texture cache, samplers and BepInEx integration.
- [Build](Build), [Shaders](Shaders) and [Tests](Tests): port generator, sampling helpers and validation suites.
- [Reference](Reference): pinned build inputs. Download the [KKS 1.0.5 zipmod](https://github.com/tomTom1010-IEE/KKS_Liltoon/releases/download/1.0.5/lilToon_KKS_v1.0.5.zipmod) separately into `Reference/Build/LightAB83/` for the build only. Do not install it in KK.
- [Generated](Generated): shader and manifest snapshots, not the editable source of the port.
- [Source package](https://github.com/tomTom1010-IEE/KKS_Liltoon/releases/download/KK-v0.2.0-test-hotfix2/lilToon_KK_v0.2.0-test-hotfix2-source.zip) · [Build instructions](DEVELOPMENT.zh-CN.md) · [Source checksums](SOURCE-SHA256.txt) · [MIT license](LICENSE)

This is an independent community port, not an official release from the game or upstream shader authors.
