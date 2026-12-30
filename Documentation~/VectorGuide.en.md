# lilToon KK / KKS · ME Vector Guide

**Edition 01 | KK 0.2.0-test Hotfix 2 · KKS 1.0.5 · Reference: lilToon 2.4.1**

**English** · [简体中文](VectorGuide.zh-CN.md)

Search Material Editor (ME) for the property name without the leading `_`. When Unity shows several controls but ME shows one row of RGBA fields, **R, G, B and A usually mean X, Y, Z and W**, not color channels. Enter the numbers directly. Do not use the color picker or divide them by 255.

| To adjust | Search for | Watch out for |
|---|---|---|
| Glitter size and density | `GlitterParams1` | Higher density means a smaller A |
| Emission pulses | `EmissionBlink` | G is angular speed; A is mix |
| Dissolve progress | `DissolveParams` | R selects the mode, B controls progress, A sets edge width |
| Texture motion | `ScrollRotate` | Use radians. Extra layers have separate angles |
| Shadow range | `ShadowAOShift` | Enter scale and offset, not min and max |
| Main and outline tint | `HSVG` | A blends the correction, not gamma |
| Distance fades | `DistanceFade` | Global fade is inactive. Use increasing distances on extra layers |
| Decals, lighting and fur | `Decal`, `LightDirection`, `FurVector` | Check the variant and feature switch first |

### Which numbers do you have?

- **A screenshot of the original Unity Inspector:** Follow the conversions below. Holding Alt to show names like `.x` does not turn the displayed numbers into raw values.
- **A raw Vector from an original material:** Skip the Inspector conversion, but check for differences in shader behavior. Never convert values already entered in KK or KKS a second time.
- **An actual color:** Use the color controls for `GlitterColor`, `EmissionColor`, `DissolveColor` and `MatCapColor`. A is not always material opacity. See section 08.

> All tuples use **R, G, B, A** order. Enter 0 or 1 for switches. Keep unused channels at their defaults. Try changes on a duplicate material first, especially in scenes with Timeline animation.

## 01 Glitter

Set `UseGlitter = 1`. Choose UV0 or UV1 with `GlitterUVMode`. Use `GlitterColor` and `GlitterColorTex` for tint and coverage. Leave the color texture's Scale alone when adjusting particle size or density.

### GlitterParams1 · Convert from the Inspector

| ME | Inspector value | Enter | Effect of increasing the ME value |
|---|---|---|---|
| R | Scale X | `256 / X` | Narrower cells |
| G | Scale Y | `256 / Y` | Shorter cells |
| B | Particle size S | `S × S` | Larger particles |
| A | Density D | `1 / (1.5 × D)²` | Fewer particles light up at once |

**Also set** `GlitterSensitivity = max(0.25, Q × D)`, where Q is the Inspector sensitivity. Recalculate this separate field whenever you change density. The original ranges are 0 to 2 for S and 0.001 to 1 for D. Use positive values for X and Y.

### GlitterParams2 and GlitterAtras · Copy directly

| Property | R | G | B | A |
|---|---|---|---|---|
| `GlitterParams2` | Blink speed | Angle limit | Light influence | Color variation, 0 to 1 |
| `GlitterAtras` | Atlas columns | Atlas rows | Unused | Unused |

`GlitterParams2.R = 0` stops time-based motion. Moving the camera can still change the sparkles. G = 0 disables the angle limit, so B has no effect through that limit. The name really is `Atras`. Only specify the grid of `GlitterShapeTex` when `GlitterApplyShape = 1`. Otherwise use `(1, 1, 0, 0)`.

### Example: long, narrow sparkles

For Inspector scale (0.1, 100), size 1, density 0.03, sensitivity 15 and speed 0.25, enter all three rows:

| Property | ME value |
|---|---|
| `GlitterParams1` | **(2560, 2.56, 1, 493.82716)** |
| `GlitterSensitivity` | **0.45** |
| `GlitterParams2` | **(0.25, 0, 0, 0)** |

For a baseline, try the shader defaults `(256, 256, 0.16, 50)` and sensitivity `0.25`. A card with A = 200 uses a different density. There is no need to reset it.

## 02 Emission

Turn on `UseEmission`. On standard variants, assign `EmissionMap` and check that `EmissionColor.A`, `EmissionBlend` and `EmissionBlendMask` do not reduce the effect to zero. For Add, use `EmissionBlendMode = 1`. The second layer has its own switch, `UseEmission2nd`.

### EmissionBlink / Emission2ndBlink · Different behavior

| Channel | Original Unity Inspector | Current KK / KKS |
|---|---|---|
| R | Strength s | Amplitude. Try 0.5 |
| G | Smooth 0 or square wave 1 | Angular speed in radians per second |
| B | Speed v | Time offset in seconds |
| A | Phase p | Pulse mix, 0 to 1 |

For a period of T seconds, set G to `6.283185 / T`. Try **(0.5, 3.141593, 0, 1)** for a two-second cycle. A zero in R, G or A stops the pulse. B is not speed. If highlights clip, lower Blend first.

### Match a smooth pulse from the original shader

Use this conversion only for smooth pulses with v > 0. Start from **Inspector values**, not a raw material vector. Let π ≈ 3.141593. Note the original blend amount L before changing it.

| Field | Enter in ME |
|---|---|
| Blink R, G, B, A | `s / (2 - s)`, `π × v`, `p / v`, `1` |
| `EmissionBlend` or `Emission2ndBlend` | `L × (1 - s / 2)` |

**Example:** For strength 0.8, smooth mode, speed 0.5, phase 0.1 and blend 1, use `EmissionBlink = (0.666667, 1.570796, 0.2, 1)` and `EmissionBlend = 0.6`. Keep the original tint and alpha. This matches a four-second cycle with a factor of 0.2 to 1, not absolute brightness under different lighting.

- **Square waves:** There is no equivalent switch. Use stepped Timeline keys on the blend amount instead of setting G to 1.
- **Lite:** There is no separate Blend for compensation. The result also depends on `TriMask.B` and emission alpha.
- **KKSSkin:** The first layer uses `EmissionMask`, `EmissionIntensity` and `EmissionMaskMode`. Use the second layer for an independent scrolling emission map.

## 03 Dissolve

Start with a standard **Cutout** material and a grayscale gradient in `DissolveMask`. Set `DissolveNoiseStrength = 0` and **DissolveParams = (1, 0, 0.5, 0.1)**. Only areas with red above 0.5 should remain. A solid white mask can make the entire surface disappear at once.

### DissolveParams · Copy all four values directly

| Channel | Meaning | Values |
|---|---|---|
| R | Mode | 0 off, 1 Alpha mask, 2 UV, 3 object space |
| G | Shape | 0 point, 1 line. Ignored in mask mode |
| B | Threshold | Increase to hide more. For masks animate from -1 to 2 |
| A | Bright edge width | Try 0.1. Not opacity or soft clipping |

Both `DissolveMask` and `DissolveNoiseMask` read **red**, not texture alpha. Noise adds `(noise R - 0.5) × DissolveNoiseStrength`. The RGB of `DissolveColor` lights the edge without enabling emission.

**Example:** For Alpha mode, threshold -1, width 0.15 and noise strength 0.1, enter `(1, 0, -1, 0.15)` and set `DissolveNoiseStrength = 0.1`. This usually starts fully visible. To preview the middle of the transition, set B, not A, to 0.5.

### DissolvePos · Center or direction

| Mode | How to use R, G, B | Example |
|---|---|---|
| UV point | U and V set the center. B unused | `(0.5, 0.5, 0, 0)` |
| UV line | U and V set direction. B unused | `(1, 0, 0, 0)` along U |
| Object point or line | Local X, Y, Z set a center or direction | `(0, 1, 0, 0)` along local Y |

A is unused in these ports. Avoid a zero direction. For UV lines, the original shader compiled **without noise support** uses W for rotation. Adjust direction and threshold when migrating that case. The original noise-enabled path and these ports project onto a direction.

### Dissolve only the second or third layer

Enable the relevant Main layer and use `Main2ndDissolveParams` and `Main2ndDissolvePos`, or `Main3rdDissolveParams` and `Main3rdDissolvePos`. Layer masks still use UV0. See section 04 for noise motion.

> Standard Opaque, opaque Tessellation and KKSSkin skip global dissolve on the main surface. A layer dissolve does not remove the whole object. Gem and refraction use different blending, so use Cutout to check the silhouette.

## 04 Texture motion and decals

### ScrollRotate · Start with the texture name

Default: `(0, 0, 0, 0)`. R and G add U and V per second. B is the starting angle in radians. A is radians per second. Multiply Inspector degrees by `π / 180` and turns per second by `2π`. The Offset and Scale fields below a texture are separate static values.

| ME name | Usage |
|---|---|
| `MainTex_ScrollRotate` | Main texture. Use the standard conversion above |
| `OutlineTex_ScrollRotate` | Requires an outline pass and enabled outlines |
| `EmissionMap_ScrollRotate` | First emission map. KKSSkin bypasses this transform |
| `Emission2ndMap_ScrollRotate` | Second emission map. Standard conversion |
| `EmissionBlendMask_ScrollRotate` | First emission mask. Starts from transformed main UV |
| `Emission2ndBlendMask_ScrollRotate` | Second emission mask. Same rule |
| `Main2ndTex_ScrollRotate` | Set `Main2ndTexAngle` separately. Leave B at 0 |
| `Main3rdTex_ScrollRotate` | Set `Main3rdTexAngle` separately. Leave B at 0 |
| `DissolveNoiseMask_ScrollRotate` | Original uses only R and G. Leave B and A at 0 |
| `Main2ndDissolveNoiseMask_ScrollRotate` | Second layer noise. Same rule |
| `Main3rdDissolveNoiseMask_ScrollRotate` | Third layer noise. Same rule |

**Example:** U +0.1 per second, 90° initial angle, half a turn per second. For the main texture enter `(0.1, 0, 1.570796, 3.141593)`. On layer 2 enter `(0.1, 0, 0, 3.141593)` and `Main2ndTexAngle = 1.570796`. The port adds B to the separate angle. Do not enter it twice.

**Emission mask moving with the base?** The original animated mask starts from UV0, but these ports use the main UV. Compare with main Offset and motion set to zero, Scale set to 1 and parallax off. Matching values do not guarantee alignment when the starting UV differs.

### Decal atlases · Main2nd / Main3rd

Enable `UseMain2ndTex` and `Main2ndTexIsDecal`, or the equivalent layer 3 switches. Copy the atlas values directly.

| Property | R, G | B | A |
|---|---|---|---|
| `Main2ndTexDecalAnimation`, `Main3rdTexDecalAnimation` | Columns, rows | Frame count | FPS |
| `Main2ndTexDecalSubParam`, `Main3rdTexDecalSubParam` | X, Y scale | Shrink toward cell center | Keep 1 |

For 4 columns, 2 rows, 8 frames at 12 FPS, use `(4, 2, 8, 12)` and `(1, 1, 0, 1)`. At zero speed, B is the **zero-based frame index**. Use positive integers for columns and rows. Move the decal using the texture's Offset.

## 05 Lighting, shadows and MatCap

### Base · LightDirectionOverride

R, G and B are the X, Y and Z components of a light direction offset. A selects world space (0) or follows the object (1). Copy the values directly. Default: `(0.001, 0.002, 0.001, 0)`. The shader adds this offset to the main and ambient light directions. It is not an absolute light position or color. Do not normalize the vector to unit length.

### Shadow · ShadowAOShift / ShadowAOShift2

Turn on `UseShadow` and check for tonal variation in `ShadowBorderMask`. The original Inspector displays Min and Max per layer. ME expects **scale and offset** in consecutive channels.

| Property | R | G | B | A |
|---|---|---|---|---|
| `ShadowAOShift` | 1st scale | 1st offset | 2nd scale | 2nd offset |
| `ShadowAOShift2` | 3rd scale | 3rd offset | Unused | Unused |

- Scale = `1 / (Max - Min)`. Offset = `-Min × scale`. If both endpoints are equal, the original Inspector first adds 0.001 to Max.
- Example: for Min = 0.2 and Max = 0.8 on layer 1, leaving layer 2 unchanged, use `ShadowAOShift = (1.666667, -0.333333, 1, 0)`. This maps 0.2 to 0 and 0.8 to 1.
- Both vectors default to `(1, 0, 1, 0)`. Negative offsets are valid. Copy raw scale and offset values as they are.

**KKSSkin:** With both `ShadowPostAO` and `UseDetailMaskForShadowPost` enabled, all three layers remap `1 - DetailMask.G` independently. Turn off the second switch to return to `ShadowBorderMask`. This does not enable shadows cast by other objects.

### MatCap · BlendUV1

For `MatCapBlendUV1` and `MatCap2ndBlendUV1`, R and G set how much UV1 contributes horizontally and vertically. Use 0 to 1 and leave B and A at 0. Enable `UseMatCap` or `UseMatCap2nd`.

| Desired result | Value |
|---|---|
| Follow the normal and view | `(0, 0, 0, 0)` |
| Follow the view horizontally, use UV1 vertically | `(0, 1, 0, 0)` |
| Use the mesh's UV1 on both axes | `(1, 1, 0, 0)` |

Start with zeros if the mesh has no usable UV1. These values blend coordinates, not brightness or color. For perspective differences, check `MatCapPerspective` and `MatCapVRParallaxStrength` first.

## 06 Color correction and distance fade

### MainTexHSVG / OutlineTexHSVG · A works differently

Adjust the main texture and outline separately. Both default to **(0, 1, 1, 1)**. Enter four numbers rather than picking a color.

| ME | Original | Current KK / KKS |
|---|---|---|
| R | Hue shift | Copy directly. One full turn is 1. Inspector range: -0.5 to 0.5 |
| G | Saturation multiplier | Copy directly. 0 removes color; 1 preserves it |
| B | Value multiplier | Copy directly. 1 preserves brightness. Output is capped |
| A | Gamma exponent | **Blend between the original and corrected colors**, clamped to 0 to 1 |

For pure HSV correction, keep A at 1. Try `(0, 0, 1, 1)` for grayscale or `(0, 0, 1, 0.5)` for half desaturation. The main texture also uses `MainColorAdjustMask`. Setting A to 0 bypasses this HSV correction.

**There is no exact conversion for original gamma values other than 1.** Gamma 2 maps a gray value of 0.5 to 0.25 in the original. In the ports, `(0, 1, 1, 2)` still gives about 0.5. To match a specific texture, apply gamma to a separate copy first and keep your original.

### Distance Fade · Global versus extra layers

| ME property | Current behavior |
|---|---|
| `DistanceFade` | Visible in ME but not read by the active shader paths |
| `Main2ndDistanceFade` | Adjusts layer 2 alpha |
| `Main3rdDistanceFade` | Adjusts layer 3 alpha |

Enter **(start distance, end distance, strength, unused)** in scene units. Copy R, G and B directly. Keep A at 0. The default `(0.1, 0.01, 0, 0)` has no effect because B is 0.

**Example:** Enable layer 2, set `Main2ndTexAlphaMode = 0` and enter `Main2ndDistanceFade = (1, 3, 1, 0)`. This hides the layer up to distance 1, shows it at half strength at 2 and at full strength from 3 onward.

> **Use an end distance greater than the start.** Reversing the endpoints may cause a sudden jump rather than a fade into the distance. Do not just raise B on the default vector. For a distant fade, try animating the layer color's alpha in Timeline alongside camera keys.

## 07 Fur, liquid and variant limits

### Fur · FurVector

Use **(tangent, bitangent, normal, length)** for `FurVector`. Only the six Fur variants expose it. The default `(0, 0, 1, 0.02)` grows along the normal. Try `(0.3, 0, 1, 0.02)` to tilt the fur, then increase A for length.

Do not set all three direction components to zero. Vertex colors, the direction texture, gravity and the length mask also affect the result. The original transforms an object-space vector. These ports use a world-space tangent basis, so scaled meshes may need a length adjustment.

### KKS Skin / Liquid and KKS Liquid

Both ports provide these game-specific fields. Unlike Unity's internal texture ST ordering, **offset comes first, then scale**.

| Property | Variant | R, G | B, A |
|---|---|---|---|
| `LiquidUVTransform` | lilToonKKSSkin | U, V offset | U, V scale |
| `LiquidTiling` | lilToonKKSLiquidOverlay | U, V offset | U, V scale |

Both default to `(0, 0, 2, 2)`. For example, `(0.1, 0, 4, 4)` multiplies UV by 4 and then adds 0.1 to U. This moves the liquid pattern and normal map, not the region mask. The individual textures' Scale and Offset still apply.

### When a field seems to do nothing

| Variant | What to check |
|---|---|
| Lite | Only five functional vectors: main motion, first MatCap UV, emission motion, blink and outline motion |
| Gem | ME exposes 15 functional vectors. Extra layers, outlines and MatCap UV have fewer controls. Global dissolve is not ordinary clipping |
| Fur / FurOnly | The fur shell skips regular emission, glitter and MatCap. FurOnly has no regular base or outline pass |
| KKSSkin | The first emission layer uses a skin mask. Regular global dissolve is inactive |
| Hair / HairFront | Main-series controls apply. Front hair over the eyes also depends on stencil and opacity |
| KKSLiquidOverlay | Separate overlay with only light direction, two shadow vectors, two MatCap UV vectors and liquid tiling |

If a field is missing, clear the ME filter and check the variant. If nothing changes, check the feature switch, masks and pass limits. This guide reflects the source of the listed releases, not a test of every possible scene.

## 08 HDR colors stored as vectors in KK

Some KK variants declare the following 27 properties as Vector. **Treat them as colors**, just like their HDR Color counterparts in KKS. Do not use the glitter or UV conversions. Availability varies, and some variants store the same name as an ordinary Color.

### What alpha controls

| ME names | How the shader uses them |
|---|---|
| `Color`, `Color2nd`, `Color3rd` | Main and extra layer tint. Alpha depends on the mode. Skin uses Col0 and related fields for its main tint |
| `BackfaceColor`, `BacklightColor` | Alpha weights the backface tint or backlighting |
| `EmissionColor`, `Emission2ndColor` | Alpha weights emission, not object opacity |
| `GlitterColor` | Alpha weights glitter intensity |
| `MatCapColor`, `MatCap2ndColor` | RGB tints the sample. Alpha works with Blend and masks |
| `ReflectionColor`, `ReflectionCubeColor` | The first uses alpha for specular and reflection. The second uses only RGB to tint the environment |
| `RimColor`, `RimIndirColor` | Alpha weights the respective rim effects. Lite uses only RimColor RGB |
| `OutlineColor`, `OutlineLitColor` | The first affects outline alpha. The second weights the lit tint |
| `PreColor` | Alpha affects prepass opacity and clipping. Avoid setting it to zero unintentionally |
| `LiquidColor` | Alpha affects tint coverage on Skin and surface coverage on Overlay |
| `DissolveColor`, `Main2ndDissolveColor`, `Main3rdDissolveColor` | Edges use RGB only. Params controls edge location and width |
| `GemEnvColor`, `GemParticleColor`, `FurRimColor`, `ShadowBorderColor` | Gem environment, particles, fur rim and shadow border use only RGB |
| `DistanceFadeColor`, `DistanceFadeRimColor` | Global distance fade is inactive. Neither field has an effect |

### Working from a screenshot

The hex value next to an HDR swatch in lilToon's Inspector omits alpha and can omit intensity. Check HDR intensity, alpha and blend separately. Use the raw material RGBA when available. Do not split a hex color into vector controls.

> **MatCap changes brightness but not hue?** Try a Blend of 0.2 and a distinctly colored RGB tint. Highlights clipped to white can hide hue changes. Raise the blend gradually once you see the tint.
