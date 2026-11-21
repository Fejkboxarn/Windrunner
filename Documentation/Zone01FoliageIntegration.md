# Zone01 regional foliage integration

Branch: `feature/zone01-world-blockout`. System baseline `d391ba9f`; recoverable authored baseline **`2bfbf638`** includes the user's pre-existing scene volume/controller edits and tuned Windy Highlands preset. That preset remains unchanged. Raw scene/TerrainData backups and checksums remain in `Logs/Zone01Foliage/Backup`.

## Open and adjust

1. Open `Assets/WindrunnerProduction/World/Scenes/World_Zone01.unity`.
2. Open **Tools > Windrunner > Environment > Foliage Wind Volumes**. Five enabled volumes live under **WorldRoot/Environment/FoliageWind**, reusing the existing Environment hierarchy.
3. Click a region name to select it; **Frame** frames its bounds. Enable Scene Gizmos for box/sphere handles, blend boundaries and direction arrow. Adjust position/size on the volume, and wind direction/strength in the window or Inspector. Profiles expose speed, gust, optional tint and override groups. Edit Mode changes explicitly edit each independent profile; Play Mode profile changes are temporary drafts.
4. Toggle an individual region to compare. Toggle the evaluator's **Preview** for original global wind everywhere; restore it for regional operation. Do not disable the original TriForge controller.
5. Enter a world position in the read-only diagnostic or use a selected object's position. Influences are shown low-to-high priority with spatial weight; they are not a complete material/gust result.

| Region | Center XYZ (m) | Size XYZ (m) | Strength / speed | Gust strength / Hz | Blend (m) | Priority |
|---|---|---|---|---|---|---|
| Calm Woodland | -60,50,0 | 320,120,340 | .12 / .7 | .03 / .12 | 45 | 10 |
| Open Grassland | 170,55,100 | 260,140,320 | .4 / 1 | .12 / .2 | 50 | 20 |
| Windy Highlands | 555,165,535 | 190,160,190 | .85 / 1.2 | .28 / .3 | 60 | 30 |
| Coastal Breeze | 680,95,700 | 220,140,200 | .5 / .95 | .16 / .18 | 50 | 35 |
| Sheltered Valley | -130,45,-95 | 130,100,130 | .035 / .55 | .01 / .08 | 30 | 50 |

The woodland/start area and sheltered lower ground use the actual central basin. Highlands covers the authored snowy elevated vegetation patch. **Coastal Breeze is provisional**, near the existing northeastern water object: this is not a claim that a coast is finished. No geography or vegetation was invented. Woodland/open direction follows the existing controller (-119.7037 degrees); highlands is +20 degrees from it; coast uses -135 degrees inland toward the southwest. Higher-priority valley overrides woodland. All five override only direction, strength, speed and gust; tint is zero and native colours/turbulence inherit. Spatial falloff and integrated clocks are unchanged from the tested regional implementation.

The original global controller and serialized binding are preserved. Its wind strength **1.095**, grass strength **1.55**, rotation-map influence **1.0** remain unchanged, so outside wind may be stronger than the regional highland setting. No balance/gameplay wind system is involved.

## Exact conversion and preservation

`Zone01FoliageMigration.json` contains all source-to-copy mappings and pre-migration SHA256 terrain content proofs. **104 shared prefab variants and 55 shared material variants** reside under `Assets/FoliageRegions/Zone01`; original TriForge assets, shaders, meshes and textures remain unchanged. Variants retain source prefab relationships, mesh identities, transforms, material values and texture assignments. There is no unique material per tree.

The existing editable `CentralBasin working.asset` retains its original path and GUID. **72 of 82 tree prototype slots and 37 of 49 detail slots** were replaced in place, preserving indices. All **70 existing painted trees** use converted prototypes. Converted populated detail layers contain **392,302 density-map units** (not a measured rendered instance count). Nested source GameObject references are remapped to the same child path in each variant, not silently replaced with prefab roots.

A disposable TerrainData copy first passed replacement, save/import/reload and full content comparison. Production data then passed the same checks. Heights, alphamaps, holes, tree positions/rotations/scales/colours/indices, every detail-density map and TerrainLayer references are identical to the pre-migration hashes. Slot counts remain 82/49. Scene TerrainData ownership is unchanged.

No supported scene-placed foliage renderer required changes: **zero scene renderer material slots changed**. Existing scene YAML changes are restricted to the Environment child list, the reused wind volume and evaluator transforms, scene root list and four added volumes plus their group. No existing object block was deleted. Roads, quests, Air Nodes, pursuit routes, player, UI and animation blocks are byte-equivalent after normalized line endings. Scene and TerrainData metas are unchanged. Imported TriForge/Raygeas and other environment assets are unchanged.

Unchanged categories: tree slots 21–30 are static mushrooms (no placed instances); detail slots 6–8 and 15–23 are rocks/fallen branches using non-foliage Two Layer Blend (32,114 occupied density units). These have no supported foliage wind to migrate. Built-in billboard details, separate billboard shader families and other vendors are not implicitly regional. Existing source motion-vector deformation limitations remain; no invented implementation or gameplay coupling was added.

The first preparation attempt hit nested source objects that cannot be saved as prefab roots. No production data had changed. Its newly created temporary variants were preserved outside Assets in `Logs/Zone01Foliage/FailedPreparation01`; the corrected root-copy/child-remap preparation and disposable parity check succeeded.

## Executed validation

- Graphics-enabled Edit Mode: **19/19 passed**, `zone01-foliage-final-EditMode.xml`, including production terrain/content/reference checks, seven-point renders, isolated real-tree motion, existing regional/shader regression and production scene/prefab integrity tests.
- Graphics-enabled Play Mode: **2/2 passed**, `zone01-foliage-final-PlayMode.xml`; five-volume ownership, preview fallback, individual toggle, temporary profile isolation, unload cleanup and two production scene loads.
- GPU Resident Drawer was explicitly enabled and initialization asserted during renders. All three regional shader families report no shader errors and SRP Batcher compatibility code zero. No magenta threshold failures.
- Seven locations captured global fallback plus three regional frames over 1.5 seconds, and a separate real-tree isolated start/end pair. Isolated normalized RGB deltas: woodland .0009213, open .0011366, highland .0023744, coast .0019601, valley .0003248, overlap .0013365, outside .0012005. These show visible motion, not an artistic strength ranking. Sky/water cannot satisfy the isolated test.
- Actual painted highland trees/details are used without added samples. Other locations use three disposable real-asset previews where needed; these were never saved or painted. PNGs and measurements are under `Logs/Zone01Foliage/Rendered`. All seven regional views and an isolated foliage view were inspected.
- CPU submission: 10 warmups + 60 samples/mode at the same highland viewpoint, Publish + Camera.Render, screenshot readback excluded. Final global-only median/p95 **1.9496 / 2.1276 ms**; five regions **2.0226 / 2.2167 ms**. Earlier repeat measured 2.4525/2.7306 versus 2.4254/2.6705 ms. No reliable GPU duration or allocation measurement; no claim of zero overhead, GPU equivalence or leak freedom.
- Windows Development build: **Succeeded, 0 errors / 52 warnings**, 2854.9959922 seconds, 2,395,592,320 bytes. Production Zone01 only, without changing build settings. Log: `Logs/Zone01Foliage/build.log`. Most elapsed time was shader variant compilation.
- D3D11 standalone on RTX 5070 Ti: **exit 0**, GPU Resident Drawer created, no logged runtime exceptions or BatchDrawCommand errors. Actual highland capture at `Builds/Zone01FoliageIntegrated/FoliageSnapshot.png` was inspected: existing trees/details and terrain render without magenta or disappearance. No preview plants were added to this capture.
- Remaining warnings include inherited TriForge/regional `pow` expressions, INab `pow`, TCP2 gradient-in-loop, and BK/Raygeas deprecated Forward+ / GBuffer includes. Exact shader warning occurrence counts are in `Zone01FoliageValidation.json`; they need not equal the BuildReport warning count. Standalone also reports the pre-existing stripped/unsupported URP PaniniProjection shader (also recorded in `Logs/FoliageRegions/standalone-candidate.log` and `Logs/ProductionMigration/zone-reference-player-final.log`) and disables postprocess passes. This is a rendering limitation of this validation build, not a clean full postprocessing sign-off; no unrelated pipeline changes were made.
- Restored only the two build-generated probe-volume resource registration entries in the previously unchanged URP global settings. Performance-package temporary Resources files were automatically cleaned. Imported source packages and authoring settings remain unchanged.

The existing historical 5P content-ledger validator has 62 pre-existing mismatches despite 67 source contracts; that gate is not claimed clean. Real scene/prefab references are checked separately. Copied leaf materials retain the known unused vendor saved-property _BaseMap/_MainTex entries documented in FoliageRegions.md; active shader texture assignments are preserved.

## Manual acceptance still required

Artist approval of strength/direction/falloff and provisional region placement; Scene handle/window ergonomics; production camera LOD/billboard and temporal quality; target-hardware GPU/frame timing in the eventual dense forest. No desktop control was used. These checks are not claimed passed by screenshots or automated motion tests.

## Reproduce validation

With Unity closed, run `Tools/Run-UnityTests.ps1 -Platform EditMode -Rendered -Label <fresh-label> -Filter 'Windrunner.Foliage.Tests;TriForgeRenderTests;GameplaySceneAndOwnedPrefabsHaveNoBrokenReferences'`, then the same helper with `-Platform PlayMode -Filter 'Windrunner.Foliage.Tests'`. Run `python Tools/verify_zone01_foliage.py` for the read-only migration-baseline scene/GUID gate. That gate intentionally checks this integration against 2bfbf638; future legitimate world-authoring edits require their own baseline review.

For a fresh disposable production-scene Windows Development output, execute `Windrunner.Foliage.Editor.FoliageBuildValidation.BuildWindows` with `-zone01Foliage -foliageBuildLabel <fresh-label>`. This does not change the project build-scene list. Run that executable with `-zone01FoliageSnapshot -force-d3d11 -logFile <absolute-log-path>` for the command-line-only highland capture and automatic exit. The development capture never attaches during ordinary gameplay; starting Zone01 directly uses the existing in-memory progression session without selecting a save slot.
