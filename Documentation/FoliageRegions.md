# Regional foliage wind and colour

Branch: `feature/zone01-world-blockout`. Starting checkpoint: `faff45e4` (clean). The original extension was opt-in. Production Zone01 integration is now recorded in [Zone01FoliageIntegration.md](Zone01FoliageIntegration.md). No gameplay wind, player, quest, road or terrain-authoring system is coupled to it.

## What the original controller actually does

`Assets/TriForge Assets/Fantasy Worlds - Common Files/Scripts/TFFWFoliageController.cs` is an ExecuteAlways MonoBehaviour. Every Update it writes global `TF_*` shader values. There is no spatial lookup, collider, per-renderer property block or shared-material mutation. All participating shaders therefore see the same wind and colour defaults. Direction comes from the controller's right vector.

The participating families are Tree Bark, Tree Branch (`TF_TreeLeaf`) and Grass (`TF_FWGrass`). Two Layer Blend does not implement this foliage behaviour. Other vendors and TriForge billboards using different shader families are not implicitly supported.

The original controller provides wind strength, grass strength, rotation-map influence, wind enable switches, grass fading, tree/grass hue variance, brightness and masks. Individual materials also supply wind maps, strengths, UV/channel data and keywords. Regional overrides do not enable a material whose original wind is disabled or reconstruct missing vertex data. Gust frequency, integrated animation speed and multiplicative RGB tint are explicit shader extensions; they were not separate controls in the original controller.

## Ownership and rendering

Keep exactly one enabled original TFFWFoliageController and one FoliageEnvironment. The former exclusively owns the unchanged `TF_*` defaults; the latter exclusively uploads the `WR_Foliage*` arrays. The original controller remains editable and continues to drive unconverted foliage globally.

The regional evaluator uploads eight fixed slots (matrices and six vector arrays). Shader vertex world positions determine wind; fragment world positions determine colour. No player position, trigger, per-tree Update, renderer traversal, material instantiation or MaterialPropertyBlock is used each frame. Higher priority applies last; order breaks equal priorities. Every active priority/order pair must be unique, even if its volumes currently do not overlap. More than eight active configured volumes, ambiguous ordering or invalid controller ownership disables regional overrides and displays a diagnostic rather than silently selecting an arbitrary subset.

Registration follows enable/disable/destruction. Transform and profile values are read live. Legacy-controller discovery occurs on enable, scene load, explicit refresh and Editor hierarchy changes, not every frame. Runtime code that dynamically creates another legacy controller must call RefreshControllers; ordinary scenes need no such code. Multiple legacy controllers are an authoring error: disabling regional data does not stop those vendor components writing their own globals.

Box cores have full influence and a smooth exterior max-axis-distance shell; spheres use radial distance. Blend distance is in world metres. Falloff changes the smoothstep exponent and blend strength scales its weight. Volume rotation affects boxes; spheres use the largest absolute scale axis. Author volumes under unscaled/root-level parents: sheared transforms are represented by world rotation and lossy scale, not a sheared parallelepiped.

Wind direction uses shortest-yaw interpolation, with a deterministic negative arc at exactly 180 degrees and no zero vector. Outside all volumes, the original shader's direction formula is retained (including its historical diagonal-direction behaviour). Animation-speed offsets and gust phase integrate elapsed time; changing their rates does not restart phase. Moving or abruptly changing authored volumes can still visibly change the blended result; there is no additional temporal smoothing or gameplay force.

Individual override groups: direction; strength; animation speed; gust strength/frequency/variation; tint/strength; turbulence; native hue/intensity/brightness. Unchecked groups inherit. Gust parameters form one coherent override group. Native tree/grass hue min/max, mask scale, grass root influence and enable/fade defaults remain on the original controller. Turbulence maps to the original grass rotation-map influence and does not invent an equivalent bark parameter. Tint is multiplicative, preserving source texture/detail; white/zero strength is neutral. Native colour uses the original shader expressions.

## Non-destructive shader/material workflow

Three generated, project-owned variants are under `Assets/FoliageRegions/Shaders`. Original ShaderLab material layouts, texture/normal/lighting calculations, instancing declarations and source asset files are retained. Tree Bark derives from the previously corrected project-owned SRP-compatible shader, not the broken vendor version. All material buffers are regression-compared against the audited source.

`Documentation/FoliageShaderSources.json` records source hashes. `python Tools/Generate-FoliageShaders.py` recreates the variants and refuses unknown upstream source changes. Review shader pass changes before updating those hashes. Do not re-save these generated variants through Amplify: retained source graph metadata does not describe the regional injection.

The copied leaf materials retain two stale vendor saved-property entries (`_BaseMap` and `_MainTex`, GUID `389d11b0b562e20459f9d89271193424`). Neither the source nor regional leaf shader declares or samples these properties. Actual `_ColorMap` and `_NormalMap` references resolve; imported materials are not cleaned up as part of this task.

Existing material/prefab GUIDs are never redirected automatically. The window's **Create regional copy of selected prefab asset** makes a new project-owned prefab plus material copies, replacing only supported shader families. Textures and meshes continue referencing original imported assets. Materials are shared across renderers within a copy; they are not instantiated per tree. Separate copy operations can produce separate material sets. The demo shares one material map across its three source prefabs. Unsupported materials in a copied prefab retain their existing shader and global behaviour.

For already painted Terrain, changing a prototype can change all its existing instances. Use the existing Terrain Studio editable working-copy and Terrain Prototype Transfer preview/Undo workflow deliberately. This feature does not change any Terrain prototype lists, painting, tree indices, terrain heights, manual overrides or road rules in production.

## Authoring steps

1. Open **Tools > Windrunner > Environment > Foliage Wind Volumes**. In a disposable scene, use **Open Foliage Demonstration** first to learn the controls.
2. Select the existing global environment, or explicitly create one in the current scene. Assign the sole original global controller. Use **Select global controller** for fallback settings. Resolve any ownership diagnostic before continuing.
3. Select a project-owned regional-compatible prefab, or create a regional copy of a selected imported prefab. Place it manually or explicitly add its compatible prototype to editable Terrain. Merely adding a volume does not convert existing global-only materials.
4. Choose a profile and box/sphere, then **Create region**. New regions start at the Scene view pivot. The normal Transform tools move/rotate it; visible Scene handles resize it, and the direction disc/arrow sets wind yaw. Gizmos are Editor-only.
5. In the volume Inspector, choose the override groups and values. Lower priority blends first. Set blend distance/strength/falloff and a distinct priority/order pair. Unchecked groups retain surrounding/global values.
6. Six editable presets are included: Calm Forest, Gentle Woodland, Open Grassland, Windy Highlands, Coastal Breeze and Sheltered Valley. They contain no geographic positions. Duplicate a profile before creating a unique variation; Edit Mode edits explicitly affect every region sharing that asset.
7. Keep the window open for live Edit Mode preview updates. **Preview** toggles regional evaluation; the original global controller continues operating. Save the scene and intentionally authored profile assets normally.
8. During Play Mode, the volume Inspector edits its temporary profile clone. These changes are discarded on disable/exit and never silently written back to the source profile. Transform changes follow normal Unity Play Mode rules. There is no implicit “apply runtime changes” operation.

Volume creation, handles and Inspector edits participate in Undo/Redo. Creating new profile/prefab/material assets is an explicit asset operation, not an asset-deletion Undo promise. Existing paths are not overwritten by the copy workflow or demo builder.

## Demonstration and supported paths

`Assets/FoliageRegions/Demo/FoliageRegions.unity` is a deliberately plain, editable test scene. It has three placed trees/bushes/grass prefabs, twelve painted Terrain trees, 387 mesh-detail instances and three overlapping coloured volumes. The detail scattering mode is explicitly InstanceCountMode; coverage-mode samples are not interchangeable with instance counts. The demo uses enlarged grass instances for visibility. No example objects were added to Zone01.

Validated rendering paths: individually placed mesh trees/bushes/grass, Terrain-painted mesh tree LODs, and Terrain instanced mesh details with a root MeshFilter/MeshRenderer and regional Grass material. Terrain details remain Terrain instances, not converted GameObjects. The original mesh's wind channels remain required.

**Exceptions:** built-in billboard details, other vendors' shaders, and tree/bush billboard LODs using separate shader families remain global-only. Tree billboard transitions can therefore lose regional coloration/motion. The demo deliberately keeps trees on mesh LODs with a long billboard distance. Do not claim regional billboard support. Existing source motion-vector passes that do not perform foliage deformation are unchanged; temporal-AA/motion-vector quality is not certified by these checks. GPU Resident Drawer compatibility is validated for supported shaders, not a claim that Unity renders every Terrain path through the drawer.

## Validation and remaining acceptance

See `FoliageValidation.json` for executed results, preserved-content hashes, CPU submission measurements and known historical gate failures. Evidence images/logs are under `Logs/FoliageRegions` and test XML under `Logs/ProductionMigration`.

The graphics tests separately isolate placed prefabs, Terrain trees and Terrain details, with actual GPU Resident Drawer disabled/enabled state asserted. They inspect shader errors, SRP Batcher compatibility and magenta pixels. Further checks compare original/global fallback appearance, sustained wind over three seconds, disabled/moved-region restoration, material buffer preservation, smooth CPU falloff, antipodal direction, phase continuity, ownership/cap recovery, scene reload references and temporary Play Mode edits.

Performance numbers are measured Editor main-thread Publish + Camera.Render submission, with warmup and no screenshot readback in timed samples. They are not GPU duration or complete frame latency. The managed allocation API failed an intentional allocation calibration; allocation totals are unavailable, not zero. No claim of performance equivalence or leak-free behaviour follows from that counter.

Remaining manual checks: Scene handles/window ergonomics, artist approval of blending/falloff/tint, production camera distances and LOD/billboard transitions, temporal rendering quality, and target-hardware GPU/frame timing in the final authored forest. No mouse/keyboard desktop control was used. Supported production Zone01 prototypes have now been explicitly migrated; see the integration report.
