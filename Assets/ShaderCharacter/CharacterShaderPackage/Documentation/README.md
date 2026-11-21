# TestingCharacter TCP2 material package

Open `Scenes/CharacterMaterialValidation.unity`, then **Tools > Character Material Package > Preview**. Select Front, Back, Side, Face or Clothing, orbit/zoom, and select Neutral/Warm/Cool/Dark/Rim lighting. The window only operates in this isolated scene. Camera/light changes support Undo and remain scene edits until explicitly saved. Materials are shared assets: duplicate a material before experimenting. No animation controller, movement or gameplay code is included.

## Contents and controls

Three reusable native Shader Generator 2 URP outputs: Opaque, Cutout, Transparent; seven materials covering the three original atlases and distinct eye-card render states. All 15 skinned renderers / 16 slots are assigned. The configured prefab is a variant of the copied FBX. Model bytes, bones, geometry and blendshapes are preserved. The copied importer remaps materials; the original importer and missing material GUID references remain untouched.

Select a material to use TCP2's native inspector: Color, Highlight/Shadow Color, Ramp Threshold/Smoothing, Specular Color Range (highlight multiplier), Rim Color/Strength/Min/Max, Bump Scale, Occlusion Range (1 = authored AO, 0 = none), Emission Range and cutout threshold. Keep Occlusion Range within 0–1; the generic generated range also permits extrapolation above 1. Opaque materials cull backfaces; hair/lash and eye cards are double-sided. Transparent eye cards disable depth writes and shadow casting to avoid solid-card shadows. Do not enable outlines to conceal geometry issues.

Shaders contain their native TCP_DATA generator configuration. Open an output shader in TCP2 Shader Generator 2 to modify/regenerate with the installed URP template; do not hand-edit generated HLSL. The Windrunner-only build adapter is outside this export and uses the installed generator's internal API through reflection, pinned to the inspected version. Regeneration from that adapter overwrites this task's derived assets and material tuning; it is not an artist preview command.

## Import into another project

1. Use Unity 6000.6.2f1, URP 17.6.0, and a licensed TCP2 installation. This installation's changelog says 2.9.22 while the generator's version constant is 2.9.21. Other versions are unverified.
2. Configure a normal URP pipeline/renderer in that project. No Windrunner render settings are exported or required. Use linear color space for comparable results.
3. Import `TestingCharacter_TCP2_ShaderPackage.unitypackage` through Assets > Import Package > Custom Package, preserving GUIDs and folder paths. Do not simultaneously import a second copy with rewritten GUIDs.
4. Open the included validation scene. Inspect the prefab and materials, then the front/back/face views and lighting presets. Destination lighting/exposure will affect the result.
5. Place `Prefabs/TestingCharacter_TCP2.prefab` in your own scene. Its rig is the original Generic import with no Avatar supplied. This package does not claim Humanoid retargeting or production-player animation integration.

Generated HLSL references URP package includes only. Native material drawers and CustomEditor require TCP2. No TCP2 source, Windrunner gameplay scripts, production scenes, terrain or pipeline settings are redistributed. The copied model and artist textures are included for the user's requested local transfer; their source artist licensing was not supplied. This does not establish rights to publicly redistribute the character. Retain the appropriate artist and TCP2 licenses in destination projects.

## Known visual/source limitations

The source FBX references three missing material assets, so original numerical material settings cannot be reconstructed. The material values here are a restrained new interpretation of the supplied maps, not claimed artist-exact settings.

A small dark rectangular patch below the chin remains in the Face mesh. A ray through the rendered patch hits Face triangle 15 at UV approximately (1.59, 0.84), repeating into a mouth-colored atlas island. It is also present with Unity URP Unlit using only the artist base-color map; disabling eye-card shadows and backface culling do not remove it. This rules out TCP2 lighting, normal/specular/AO maps and eye-card shadows as the cause. Model/UV editing was explicitly excluded; neither original nor copied geometry was altered to hide it. This requires source-asset author review before final visual sign-off.

The supplied atlases combine skin/clothing/leather/fur in Body and face/eyes/ears in Head. No separate metal/accessory material slots exist. Packed-map red is interpreted as metallic and converted to specular F0, supported by its sparse material-region distribution; no author channel legend was supplied. TCP2 SG2 uses a specular workflow, so this is a stylized specular conversion, not a claim of physically exact metallic energy conservation.

GPU Resident Drawer does not batch these SkinnedMeshRenderers; they use the supported skinned rendering path. SRP Batcher compatibility is checked after rendering. No global GPU drawer or pipeline changes are made. No thick outlines, root motion, extra pose authority or IK are added. Static inspection and a deformation test do not replace artist acceptance of animated extreme poses or platform-specific transparency sorting.

See MaterialSlots.tsv, MaterialInputs.tsv and TextureAudit.md for actual paths and assignments. Validation results are recorded in the repository character report and local Logs/CharacterShader. Images are actual URP renders, not generated mockups.

