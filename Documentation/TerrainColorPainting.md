# Native Terrain Color Painting

Select a scene Terrain, open its native Paint Terrain workflow, select **Custom Brushes > Paint Terrain Color**. No additional authoring window is required. Unity supplies brush selection, size and opacity; the tool adds rotation, edge falloff and five operations.

## Setup and everyday use

1. Save the working scene. Use an independent editable TerrainData under `Assets/WindrunnerProduction/World/Terrain` or `Assets/WindrunnerTerrain`. Imported TerrainData is rejected. Existing Terrain Studio working copies are supported, but Terrain Studio is not required.
2. Select **Preview neutral color shader** to compare the project-owned shader without saving a material change. End preview before switching tools. Preview restores the original material on tool exit, selection change, scene save and assembly reload.
3. Choose the map resolution and **Create independent color map**. Save under `Assets/WindrunnerTerrain/ColorMaps`. This creates one project-owned binary asset containing its linear texture and material, plus an explicit scene binding. It does not activate the material yet, nor change any TerrainData.
4. Click **Enable color material (Undoable)**. Save the scene to retain the binding and material assignment. Disable restores the exact original material; the painted map remains available.
5. Choose Darken, Lighten, Tint, Smooth or Erase. Select any native terrain brush mask. Drag in Scene View. Opacity controls gradual buildup; repeated strokes approach the selected result. Falloff controls the additional circular edge fade. The native preview follows the chosen mask, size and rotation.
6. A complete drag is one Undo operation, including all affected prepared tiles. Map data is saved at stroke end. **Save painted data** also ends/flushes the current stroke. Undo/Redo uses Unity's asset history; use normal Save Project after undoing if that reverted state should survive restart.
7. To cross a tile boundary, prepare and activate each neighbor first. The same world-space brush is applied to every overlapping active color map. Unprepared tiles remain untouched and may show a boundary until prepared. No reliance on `Terrain.activeTerrain`.

Only standard **Universal Render Pipeline/Terrain/Lit** materials are accepted for automatic setup. Unsupported custom terrain shaders are rejected rather than converted silently. Zone 01's two current tiles use the package's standard TerrainLit material; this implementation does not activate it on either production tile.

## Encoding, ownership and performance

The color map is a linear RGBAHalf texture, not a splatmap. RGB is a multiplicative albedo influence: `(1,1,1)` is neutral; Darken approaches 0.25 and Lighten approaches 2. Tint is converted from the color picker into linear color; Erase approaches neutral. These are authoring targets, not lighting overrides. HDR-capable half floats preserve brightening beyond 1. Alpha remains 1.

Each map is tied to one TerrainData, with stable subasset references. It is independent of Terrain Studio's Manual Artistic Overrides. Native texture painting and procedural splat rebuilding do not write the map. Loaded shared maps/data and maps referenced by other saved scenes/prefabs are rejected. Dependency checks are cached for the project configuration and invalidated on asset changes; the paint loop checks captured bindings rather than scanning the project for each dab.

Memory per tile (without mipmaps): 64² = 32 KiB, 128² = 128 KiB, 256² = 0.5 MiB, 512² = 2 MiB, 1024² = 8 MiB, 2048² = 32 MiB of GPU texture storage, plus a readable CPU copy. Undo adds full texture snapshots once per changed tile per stroke; it is not a zero-allocation operation. Larger maps increase serialization/Undo costs. Resolution is selected at creation; automatic destructive resampling is intentionally absent.

## Shader maintenance

`ColorShaders` contains project-owned derivatives of URP 17.6.0 Terrain Lit, Add, Base, Input and Passes, retaining the Unity package license. Original packages, imported art and materials are untouched. The only surface change multiplies blended albedo by the map before lighting. TerrainLayer UVs, normals, material masks, holes, lighting, shadows and basemap generation remain on the URP paths. The base shader samples the same map separately so splatmap basemap rebuilds cannot bake it away or apply it twice.

Re-audit these pinned files when upgrading URP. Native Terrain SRP diagnostic limitations are reported against the original shaders in validation; no global renderer setting is disabled. Color is not inserted into the existing lightmapping Meta pass: painted albedo affects visible surfaces, not an automatic rebake of indirect lighting.

## Disposable demonstration

Open `Assets/WindrunnerTerrain/ColorMaps/Demonstration/Terrain Color Demonstration.unity`. West and East have their own data/maps and grass, dirt and rock layers. West has a darker region; East a brighter one; the central tint crosses the seam, with a neutral erased center. Select either tile and use the native tool to exercise smoothing, erasing and Undo. The scene has a normal-height camera and separate sunlight; Zone 01 is not involved.

The creation command is **Tools > Windrunner > Validation > Create Terrain Color Demonstration**. It refuses to overwrite an existing demonstration. Save any untitled scene before invoking it interactively. This command only makes the disposable scene; actual painting stays in Unity's native Terrain UI.

## Manual acceptance still needed

- Verify native tool discovery and comfortable brush dragging/rotation with your preferred brush assets.
- Try a low-opacity stroke, Undo/Redo, Save Project, close/reopen Unity and inspect it again.
- Paint across the prepared demo seam; inspect both near and distant views.
- Alternate native Paint Texture and Paint Terrain Color. Rebuild a disposable Terrain Studio tile and verify the tint remains.
- Inspect actual Zone 01 artwork in the neutral shader preview before explicitly opting any production tile in.

Automated tests call the native paint callback and render actual URP terrain. They do not constitute human mouse-driven acceptance; no desktop control was used.

API references: [Unity Terrain tool lifecycle](https://docs.unity.com/en-us/engine/6000.6/script-reference/unityeditor/terraintools/terrainpainttoolwithoverlaysbase/onscenegui), [Graphics.CopyTexture](https://docs.unity3d.com/ja/current/ScriptReference/Graphics.CopyTexture.html). Installed package source and the local 6000.6.2f1 assemblies are the implementation authority.

## Executed validation and limitations

Unity 6000.6.2f1: final color Edit Mode suite **11/11 passed** (`terrain-color-complete-edit`); fresh Editor demonstration reopen exited 0 (`terrain-color-complete-restart`). Earlier combined run passed **18/18**, including ten existing terrain regressions. Compilation succeeded. Serialized audit found no missing GUIDs in Zone 01, its catalog or the demonstration, no unresolved checked scene-local references, and unique new metadata. All nine pre-existing user files remain byte-identical. Full project suites, Play Mode and Windows builds were not run.

Coverage includes five modes, Undo/Redo, native brush mask/rotation and edits between strokes, multi-tile smoothing, ownership rejection, preview restoration, persistent subassets, native splat painting and Studio rebuild independence, near/base/add-pass rendering and neutral-shader parity. A fixture initialization defect was found and repaired: this Editor reset alpha weights when TerrainData was made persistent. The demonstration now writes and saves its grass/dirt/rock weights after asset and Terrain creation, and the final suite and fresh Editor verify those actual weights.

For a 512-square map, 2m brush and 40 dabs (32,160 changed pixels), patch upload reduced median CPU dab time from **1.601ms to 0.120ms**, p95 from **2.242ms to 0.273ms**. This does not measure the whole frame or GPU duration. The full recursive ownership preflight still took **22.0 seconds cold**, then **0.461ms cached**. Run Preflight before painting; unrelated asset changes invalidate it. Only imports from the tool's own pixel-only save retain the dependency cache. End-of-stroke persistence took **88.7ms** (previous 83.2ms); large-map Undo/save stalls remain possible. The allocation counter was unsupported, so no zero-allocation claim is made.

Native URP main and corrected main both report SRP diagnostic 8 (UnityPerDraw stage sizes); native and corrected add passes report 10 (_Metallic0 outside UnityPerMaterial). These existing Terrain shader constraints remain, while rendered checks passed without shader errors. No renderer setting was disabled.

Rendered evidence: [original](Evidence/TerrainColor/original.png), [neutral](Evidence/TerrainColor/neutral.png), [dark](Evidence/TerrainColor/dark.png), [light](Evidence/TerrainColor/light.png). Fresh Editor, gameplay-height views: [dark grass](Evidence/TerrainColor/demonstration-12.png), [bright grass](Evidence/TerrainColor/demonstration-48.png), [dirt/rock](Evidence/TerrainColor/demonstration-32.png). See `TerrainColorValidation.json` for exact runs and audit data; local raw logs are under `Logs/BonusObjectives/terrain-color-*`.
