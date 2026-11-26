# BK desert foliage regional compatibility

Baseline: feature/zone01-world-blockout, 910295a1. Original imports are Assets/BK/PureNature_Oasis and Assets/BK/PureNature_MesaDesert; shared source shaders/managers are in Assets/BK/Pure_Common. The source audit covers 101 vegetation prefabs / 280 renderer slots. New assets are under Assets/FoliageRegions/BK. No production scene or Terrain prototype is replaced.

## Why these adapters retain the BK surface models

The preferred TriForge regional Grass/Tree Branch/Tree Bark shaders are not appearance-equivalent replacements for these materials. BK grass blends Color01/Color02 through its own noise, supports world-space normal/noise UVs, has a UV-height alpha ramp and vertex-red smoothness. BK leaves retain gradient, variation, vertex occlusion and transmission settings. BK trunks have distinct surface-layer and channel-dependent shading. Losing those features to standardize shader names would violate desert palette preservation.

The four generated adapters retain BK's surface expressions, properties, textures, front/back handling, cutout, shadow/depth passes and impostor atlas logic. They reuse Assets/FoliageRegions/Shaders/FoliageRegions.hlsl and the existing WR_Foliage arrays, TF global defaults and regional clocks. They introduce no runtime owner, update loop or MaterialPropertyBlock. A single existing TriForge controller and FoliageEnvironment serve both families. Multiplicative regional tint is supported; TriForge-specific native hue-variance controls are not imposed on BK's authored palettes.

BK grass wind uses UV0.y and vertex red. Tree base bending uses green with authored position/contrast, leaf flutter uses red; blue/alpha are also used for shading. Some grasses have entirely white vertex colors. Therefore original colors are never repurposed. Project-owned mesh copies retain geometry, indices, UV0, normals and colors, adding a smooth bottom-15%-height anchor in UV3 (Unity uv4). Already-used UV3 is rejected. Source bottom vertices have zero movement. Bounds receive 2m total expansion for deformation; LODGroup thresholds remain intact.

BK's existing authored per-material wind multipliers remain editable. Regional strength replaces BK global wind strength; regional integrated time and gusts modulate native deformation. World-space direction is applied before transforming the displacement back to object space. Root anchoring deliberately improves on source UV-only anchoring; this is not a claim of identical original wind trajectories. Large trunks retain authored green-channel masks and material multipliers. Inspect high winds and unusual scales before using additional assets.

BK_EnvironmentManager also changes sun/fog/ambient/cloud presentation. It is preserved, not disabled or installed. Converted foliage does not read its wind uniforms. Do not add a second environment manager to Zone 01 merely to animate these variants.

## Designer workflow

1. Open Tools > Windrunner > Environment > BK Foliage Compatibility.
2. Select original Oasis/Mesa prefab assets or materials in Project. Click Inspect selected assets (dry run). Read the shader mappings and exclusions. For prefabs, switch Original preview / Proposed regional preview to render the first selection in an isolated preview scene; no assets are saved.
3. Generate compatible copies, then explicitly confirm. Original assets and existing output files are never overwritten. Multiple selected audited prefabs share material and mesh copies by source GUID/local ID.
4. Prefer the generated linked prefab variants in Assets/FoliageRegions/BK/Library/Prefabs. Material-only outputs need a mesh prepared with the anchor channel; assigning them directly to an original mesh is not a complete conversion.
5. Open the disposable BK Foliage Comparison scene. Original row is Z=0; regional row is Z=12. Select an example and Frame Selected. Existing TriForge grass is beside the regional row. Original samples are a static reference unless their BK uniforms are explicitly driven; no BK manager is installed in this scene.
6. Use the existing Foliage Wind Volumes window and existing Zone01 profile copies to inspect strength, direction, gusts and tint. Do not edit production profiles for a temporary experiment.
7. Environment Authoring Studio > Sources > Register approved folder: name BK regional foliage; folder Assets/FoliageRegions/BK/Library/Prefabs; enable it. This is explicit source registration, not a silent change to your palette preferences. Then rescan and use normal previews, favorites and placement.
8. For suitable root MeshFilter/MeshRenderer grasses, assign the generated prefab to a disposable mesh-detail prototype with instancing. For mesh trees, use the linked tree variant. Terrain Prototype Transfer continues to transfer prototypes from a prepared source Terrain to an explicit destination through its preview/append workflow; it does not convert arbitrary prefabs itself.

Never alter existing prototype indices or repaint Zone 01 as part of conversion. This tool intentionally has no automatic placed-object migration operation.

## Provenance and maintenance

Tools/BKFoliageShaderSources.json pins imported shader hashes. Tools/Generate-BKFoliageShaders.py refuses unknown source versions and generates project-owned derivatives only. Retained BK shader source is subject to the original package license; no rights to redistribute the purchased assets are granted by this tool. Keep the purchased packs installed. Generated files are not editable Amplify source graphs.

The checkpoint includes the exact Unity-discovered source dependencies (1,122 files including folder metadata, about 1.59 GiB), without editing their contents. Source FBX/TGA/PNG and derived meshes use Git LFS. Imported demos, rocks and unrelated source files are not swept into the commit. SourceDependencies.txt is the explicit closure. Existing world-building edits remain uncommitted and untouched. ConversionManifest.txt maps all 101 variants; SourceAudit.json records inspected mesh channels and materials.

## Acceptance boundary

Compilation is not visual acceptance. Executed results and reviewed captures will be recorded separately. Human high-wind aesthetics, final world distances, billboard transitions and mouse-driven authoring remain manual. No production artwork, painted vegetation or wind-volume positions are changed.

## Executed results and known limits

Final combined Edit Mode **20/20 passed**, Play Mode **3/3 passed**; the final isolated Terrain-instance fixture additionally passed **1/1**. Compilation passed after the final dependency exporter. Static rendered palette comparisons for eight representative types were effectively pixel-identical; low/medium/high strength, three directions, all five authored regional profiles, LOD snapshots, and actual three-second wind sequences were captured. All four adapters reported SRP Batcher code 0, with GPU Resident Drawer disabled/enabled states asserted. A DOTS matrix-access error found during development was repaired using GetWorldToObjectMatrix().

The Terrain tree test originally left instanced grass visible when density was zero. The final fixture explicitly clears only its disposable detail map; the isolated palm image and color delta now prove the tree path independently. Tests never mutate production TerrainData. Tests also check every variant's linked parent, original geometry/channels, material texture mapping, LOD thresholds, root anchors and absence of environment-manager components. Preview lifecycle tests verify no asset/active-scene mutation. Human mouse-driven preview controls remain untested.

A 128-grass workload measured original versus regional CPU Publish+Camera.Render medians **0.5711 / 0.4206ms**, p95 **0.8163 / 0.5550ms**; both Editor draw-call snapshots were **9**. Earlier runs reversed the small median advantage. These are warmed CPU submission samples, not GPU time or complete frame duration, and do not establish a general optimization. No zero-allocation claim is made.

**Imported-content gap:** 130 saved texture references in the source materials point at absent GUIDs. Of these, 26 are declared color-variation-noise slots; the others are unused historical properties. Original files remain intact. Derived copies explicitly use the same shader-default fallback they already rendered with, preserving active tiling/offset, and omit unused broken entries. MissingSourceReferences.txt lists each occurrence. The missing authored noise textures were not fabricated or recovered. Main diffuse/normal mappings remain as imported. New project-owned assets have no unresolved GUID references after this normalization.

**Exceptions:** only the four audited BK shader families are converted. The one ordinary URP Lit renderer remains unchanged; rocks, water, environment managers, sky/clouds, built-in billboard Terrain details and unrelated shader families are not converted. Impostor atlas rendering and its regional tint/base bending are included, but final distant-transition quality remains an artist acceptance item. TriForge-native hue-variance/rotation-map controls are not substituted for BK's own palette/noise conventions; supported regional color is multiplicative tint. Tessellation and temporal-AA deformation quality are not certified.

[Actual rendered comparisons and looping frame recordings](Evidence/Motion.html), [exact validation](Validation.json), [source audit](SourceAudit.json), [serialized audit](SerializedAudit.json). Red Terrain captures intentionally exaggerate tint to prove regional participation; they are diagnostic, not a proposed desert palette.

### Manual follow-up

- Open the comparison scene, select a pair and Frame Selected; approve roots, palm trunks/fronds, bush motion and silhouette at the intended placement scale.
- Review the looping captures, then exercise gusts/direction in real time using temporary profile copies. Approve all five region transitions in the actual intended placement areas.
- Inspect close/far mesh-to-impostor transitions and shadow behavior under your final lighting and camera distances.
- Use the isolated original/proposed preview, explicitly create a copy, register its source folder in Environment Authoring Studio and place it manually. No automated scatter or production prototype replacement is included.

Final validation cleanup: Unity unloaded the saved pipeline object during disposable scene transitions, leaving one Quality Settings override cleared in the working tree. This test-only side effect was never committed. It was restored, and the fixtures now reload the original pipeline by asset path. The final BK suite rerun passed **5/5**, with **no Quality Settings diff after Editor exit**. The earlier global fallback and quality override reference the same pipeline asset, so this does not invalidate the rendered comparisons.
