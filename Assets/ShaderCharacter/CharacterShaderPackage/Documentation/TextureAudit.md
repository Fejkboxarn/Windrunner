# Source and texture audit

Source: Assets/ShaderCharacter/TestingCharacter/. One binary FBX version 7700; 15 PNGs, all 2048 square RGBA with fully opaque alpha. The original Materials folder is empty. Missing source GUIDs: Body 1b92b6dc8d4b3704aa3b7677266fde0e, Hair 8f2abc384de73f04dbb4b84e7d36c2fd, Head b12b3e436208e964e9bf0c3e5a5d78fb. Slot mapping was recovered from binary FBX material/model connections and validated through the copied import's explicit remaps.

15 SkinnedMeshRenderers, 16 slots, no static MeshRenderers. All meshes have UV0, normals and tangents. Vertex colors exist on Eyelashes1/2, Eyeshade, Eyeshine, Face, HairFlyoffs and Stockings; no original shader exists to establish their intended use, so they are preserved but not multiplied into colors arbitrarily. The Generic rig has no supplied Avatar. Face includes Head then Body slots, which remain in that order. UVs exceed 0–1, so Repeat wrapping is intentional.

Original artist PNGs and their original importer settings are unchanged. Byte-identical copies under SourceTextures have corrected linear data imports; normals remain NormalMap, all copies keep 2048 resolution and mipmaps, with HQ platform compression. DerivedTextures contains linear specular F0 PNGs and a shared black emission fallback.

Every filename begins `FoxGirl_low_v2_`. Exact source path is `Assets/ShaderCharacter/TestingCharacter/Textures/<filename>.png`; exact portable path is `Assets/ShaderCharacter/CharacterShaderPackage/SourceTextures/<filename>.png`.

|Suffix|Count|Use/import|
|---|---:|---|
|Body_BaseColor, Hair_BaseColor, Head_BaseColor|3|sRGB base color, RGB; alpha is uniformly 255|
|Body_Normal, Hair_Normal, Head_Normal|3|Tangent-space normals, Unity NormalMap, linear; preserve source green-channel convention|
|Body_Roughness, Hair_Roughness, Head_Roughness|3|Linear R (RGB equal), native GGX roughness input|
|Body_MaskMap, Hair_MaskMap, Head_MaskMap|3|Linear: G occlusion; R interpreted metallic -> derived specular F0; B uniformly zero; A redundant inverse roughness|
|Hair_Opacity2, Head_Opacity2|2|Linear grayscale R, NOT alpha; hair/lashes cutout and eye-card blending|
|Head_Emissive|1|sRGB RGB emission on Eyeshine only, controlled intensity; no full-face glow|

Mask A versus 255-minus-roughness over pixels where both are nonzero: Body MAE 0 across 3,302,792 pixels; Hair MAE 0 across 2,933,063; Head MAE 0.1704/255 across 3,177,204. Unused atlas regions explain large whole-image error; explicit roughness is used rather than combining redundant sources. G contains smooth crevice/occlusion structure. R is mostly zero on skin and localized on material regions; its metallic meaning remains an evidence-based interpretation without the absent author material. B has no signal and is unused. No separate height, thickness, detail, color-mask, AO or specular image was supplied.

Specular conversion: lerp(linear dielectric 0.04, linear artist albedo, mask.R), stored in linear RGB PNG. Native TCP2 GGX evaluates it with the explicit roughness map and a tunable intensity. Base color details are retained. All 15 supplied textures are included; redundant packed A and empty B are documented rather than silently assigned to unrelated effects.

Eye/eyelash cards use the shared Head atlas and opacity map. EyeShade and EyeShine use separate transparent materials, Eyes opaque, lashes cutout. Body atlas includes blue/white fabric, skin, leather-like brown corset/belt, stockings/shoes and tail fur. Hair atlas includes hair cards. No new anatomical surface categories are invented.
