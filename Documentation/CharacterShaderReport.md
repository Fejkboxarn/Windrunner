# TestingCharacter TCP2 implementation and validation — 2026-11-21

Branch: feature/zone01-world-blockout. Started at d3fadd33 with existing user modifications to production World_Zone01.unity and CentralBasin working.asset. Those edits are preserved byte-for-byte and excluded from the character checkpoint. No production player, gameplay, animation, UI, terrain, road, volume or vegetation change was made.

## Delivered

`Assets/ShaderCharacter/CharacterShaderPackage/` contains three native TCP2 Shader Generator 2 URP shaders (opaque/cutout/transparent), seven materials, copied model and 15 byte-identical artist textures with corrected data import settings, three derived linear specular maps, black emission fallback, a configured prefab variant, a separate preview scene, preview window and complete material-slot/input/texture documentation. All 15 skinned renderers and 16 slots resolve. Shader configuration is embedded in each generated shader; no manual generated-HLSL edits or TCP2 plugin edits were made.

Use **Tools > Character Material Package > Preview**, then Open isolated preview scene. Front/back/side/face/clothing views, orbit/distance/height and five lighting presets are available. The window is Editor-only and not bundled with any Windrunner gameplay dependencies. Native material controls remain in TCP2's inspector. Shared material changes are persistent; duplicate materials before experimenting.

Export: `Logs/CharacterShader/Export/TestingCharacter_TCP2_ShaderPackage.unitypackage`, 36,469,714 bytes, SHA256 `27fa7f8d9ecf5124ae2a9c27cff364e22c0ee43eb90d4502f43b9e219dbe46d4`. 38 asset files, all within the portable package root. Export first computes and validates AssetDatabase dependency closure, then exports only owned paths. Unity's IncludeDependencies option was found to bundle URP package source as well, so the final export explicitly excludes that external prerequisite. Archive paths were independently inspected. No proprietary TCP2 source or unrelated Windrunner content is included.

## Executed validation

- Unity 6000.6.2f1 compilation and generator execution succeeded.
- Final Edit Mode **13/13 passed**, zero failures: `Logs/CharacterShader/edit-release.xml` and `.log`.
- Actual URP renders captured and visually inspected: front, back, side, face/hair, clothing/belt, warm, cool, dark, rim; additional unlit diagnostic. Images in `Logs/CharacterShader/`.
- Render tests check character coverage/no pink, all three shaders supported/error-free and SRP Batcher compatibility code 0, plus normal/AO/cutout/rim pixel response. Additional point lighting and shadow reception changed the evaluated image as expected. Skinning responds to a disposable bone rotation. All portable serialized GUID references resolve.
- Source preservation: SHA256 comparison of **798 files**, including source model/textures/metas, original TCP2 package and the two user-edited production assets: **zero changes**. Full baseline: `Logs/CharacterShader/source-preservation.json`.
- Actual import and URP rendering in disposable project `Logs/CharacterShader/PortableImport`, with separately installed local licensed TCP2 and URP17.6.0, passed. All 15 renderers/16 slots/bones/material textures and shader/dependency checks passed. `portable-validation-02.log`, `portable-result.txt`, `portable-front.png`.
- Initial portability attempt failed because -quit preceded asynchronous import completion. The second imported the assets but lost its completion delegate during script reload; only that disposable process was stopped. Reload-safe retry `portable-import-03` completed successfully. No user's Editor process was stopped. `Tools/CharacterShaderPortableImport.cs.txt` preserves the disposable harness (copy as .cs only into a disposable project's Assets/Editor; paths deliberately point at this local export). The guarded runner supports -ManagedExit for such asynchronous methods.
- Git diff review: source/tool/document whitespace checks are clean. Full added-asset whitespace checking reports native Unity metadata and TCP2-generated formatting; these are preserved rather than bulk-normalized or hand-editing generator output. No production assets are staged.
- No standalone player build or animated production-player integration was performed or claimed; neither is introduced by this isolated material package.

## Source and visual limitations

Three original source materials are missing; original scalar settings are unknown. Their GUIDs and recovered FBX slot mapping are documented inside the package. Original unresolved importer references are intentionally retained in the untouched source; the portable copied importer uses complete explicit remaps.

A dark rectangular patch below the chin persists with URP Unlit using only the artist's BaseColor, with backface culling enabled and eye-card shadows disabled. Ray inspection identifies the Face surface and repeated UV approximately (1.59,0.84) in the mouth-colored atlas region. This is not a TCP2 lighting/normal/AO/specular defect. Model and UV edits were explicitly excluded, so the patch is documented rather than hidden by changing the source geometry or painting over the original. Final character art acceptance remains pending this source-asset review.

Mask alpha is demonstrably inverse roughness on valid Body/Hair texels (MAE0) and almost exact on Head (MAE0.1704/255). Green is interpreted as occlusion from its crevice pattern. Red is interpreted as metallic from the material-region distribution and converted to specular F0; an author channel legend was not supplied, so this interpretation is explicit. Blue is uniformly zero. Every supplied image and unused/redundant channel is accounted for in TextureAudit.md and MaterialInputs.tsv. The seven material split does not invent separate skin/metal slots where the artist used combined atlases.

The source rig is Generic with no supplied Avatar. No Humanoid compatibility, production-player replacement, root-motion system, extra pose writer, outline or IK is claimed. Skinned meshes use the normal skinning rendering path; GPU Resident Drawer is not a skinned-mesh optimization. Existing unrelated compiler warnings were not altered. Materials remain a new stylized interpretation, not a reconstruction of absent original materials.

## Manual acceptance

1. Open the isolated preview scene and inspect the five lighting presets and all camera angles. Confirm preferred shadow softness, highlights, skin/hair tone and transparent-card edges.
2. Ask the source artist to review the chin UV/geometry patch and packed red-channel convention; no source modification was made.
3. Before animation adoption, check extreme poses, facial deformation and eye-card sorting using the destination project's actual rig/animations. No production animation wiring was changed.
4. Import the package into the intended licensed URP destination and review under its actual exposure, lighting and target platform. The tested disposable project verifies dependency portability, not artistic equivalence under arbitrary lighting.

Package usage/asset tables: `Assets/ShaderCharacter/CharacterShaderPackage/Documentation/README.md`, `TextureAudit.md`, `MaterialSlots.tsv`, `MaterialInputs.tsv`. Exact machine-readable evidence: `Documentation/CharacterShaderValidation.json`.
