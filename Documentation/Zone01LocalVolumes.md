# Zone01 local URP atmosphere

Branch: `feature/zone01-world-blockout`. Authored baseline **f7b4a63d** preserves all seven pre-existing scene, highland-wind and imported-material edits. The implementation uses Unity 6000.6.2f1's native URP Volumes; there is no new postprocessing manager, gameplay service, player-position adapter or custom profile editor.

## What changed

Production scene: `Assets/WindrunnerProduction/World/Scenes/World_Zone01.unity`. The original **Global Volume** prefab instance remains. Its imported Glacier profile is unchanged on disk; the scene instance now points to a project-owned **Zone01_GlobalFallback**, priority **-100**, weight **1**. The former Glacier profile globally applied exposure .25, contrast 50, saturation 5, temperature 15 and bloom intensity 1. Its global dominance has been replaced by restrained independent regional overrides.

Five local objects live under **WorldRoot / Environment / EnvironmentVolumes**. Each has a native Volume and trigger BoxCollider, weight1, layer Default, identity rotation and unit scale. No extra environment/lighting root was created. Six project-owned profiles (five regional plus fallback) are in `Assets/EnvironmentVolumes/Profiles`.

| Object | Center XYZ | Box size XYZ | Blend metres | Priority | Temperature | Contrast | Saturation | Exposure EV | Bloom |
|---|---|---|---|---|---|---|---|---|---|
| Volume_Woodland | -60,50,0 | 320,180,340 | 110 | 10 | 4 | 3 | 0 | 0 | .16 |
| Volume_Grasslands | 170,55,100 | 260,180,320 | 110 | 20 | 1 | 7 | 1 | .03 | .12 |
| Volume_Highlands | 555,165,535 | 210,220,210 | 130 | 30 | -5 | 10 | -4 | 0 | .10 |
| Volume_Coastal | 680,95,700 | 240,200,220 | 120 | 35 | -3 | 4 | 0 | .02 | .12 |
| Volume_ShelteredValley | -130,45,-95 | 130,160,130 | 90 | 50 | 1 | -3 | -6 | -.02 | .08 |

Coastal is explicitly provisional near the existing northeastern water object. No shoreline, terrain, scenery or foliage was added. These boundaries are independently editable and have no binding to the similarly situated foliage wind zones.

Local profiles override only **Color Adjustments** (exposure/contrast/saturation), **White Balance** (temperature/tint0) and **Bloom** (intensity/threshold1.2/scatter.5). The fallback supplies neutral colour values and bloom.12. **ACES tonemapping is retained from the prior presentation and inherited globally**, avoiding tonemapping-mode switches at boundaries. Vignette, depth of field, motion blur, chromatic aberration and lens distortion are explicitly disabled in the fallback and are not regionally enabled. Other defaults come from the unchanged project default profile.

Existing RenderSettings fog, skybox, two directional lights, probe systems, pipeline and renderer assets are unchanged. Ordinary URP Volume grading does not control that fog, sky or light setup.

## Camera and physics compatibility

Airflow Camera already had postprocessing enabled, Default-layer volume mask1 and no Volume Trigger override. Those values and all its movement/FOV/collision settings remain unchanged. The separate **Clearing shot** camera lacked UniversalAdditionalCameraData; it now has native URP postprocessing enabled with the same mask and default camera-position trigger. Its actual Camera settings and transform are unchanged.

The scene uses PlayerOrbitCamera and ProgressionCinematicPlayer's existing ownership lease rather than a new Cinemachine integration. Native camera-position evaluation is retained: orbit/lead/lag/vertical separation and boundary trajectories are tested. Broad 90â€“130m blend shells reduce the impact of third-person separation; no player-driven trigger adapter was justified. Existing camera collision and Sling occlusion queries explicitly ignore triggers; the new volumes have no rigidbodies or gameplay behaviours.

## Adjust, preview and restore

1. Open production Zone01. Select a Volume under **WorldRoot / Environment / EnvironmentVolumes**, then press **F** to frame it.
2. Enable Scene Gizmos. Use normal Transform tools to move/rotate the region. On its **BoxCollider**, use **Edit Collider** handles or Size to resize it; keep **Is Trigger** enabled.
3. On **Volume**, keep **Is Global** off. Adjust Blend Distance (metres), Weight and Priority. Higher priorities override earlier profiles where their masks overlap. Preserve broad blend shells for traversal.
4. Expand the assigned profile in Unity's native Volume Inspector. Checked properties override the fallback; unchecked properties inherit. Edit the existing three effects or explicitly add an override only when needed. Each regional profile is a separate asset.
5. Enable Scene view postprocessing under its Effects controls, or use Game view Play Mode. Scene view evaluates its own camera position; Game view evaluates the active gameplay/cinematic camera.
6. Toggle one Volume component to compare that region. Temporarily disable the five local Volume components to see the global fallback; leave the Global Volume enabled. Restore components/weights with Undo or by restoring the original values above.
7. **Profile assets are real assets, including during Play Mode.** Native Volume Inspector can edit the shared profile when no runtime instance exists. Do not assume stopping Play discards profile edits. For experiments use the native **Clone** profile button, retain the original profile, and reassign it to restore the saved look. Use Undo for individual edits; save intended asset changes explicitly. Ordinary Play Mode scene-component changes revert on exit, but shared asset changes do not.
8. Keep both camera masks including Default and postprocessing enabled. No changes to gameplay camera positioning are necessary.

## Evidence and acceptance boundaries

Executed results and exact logs are in `Zone01LocalVolumesValidation.json`. Editor screenshots are under `Logs/Zone01Volumes/Rendered`: each region has **off**, **fallback**, and **regional** views; two neighboring transition views and an outside fallback view are included. Rendered native grading is visibly active, with restrained regional deltas and zero outside-region difference. No magenta threshold failures. The authored snowy highland and existing unfinished coastal area are shown without preview scenery.

Automated sampling uses native VolumeManager at 60Hz positions for **7.5, 15, 40 and 80 m/s**, plus third-person orbit, leading/trailing camera and vertical offsets. Per-sample exposure changes stay below .004EV and temperature changes below .3 in the tested horizontal route. Play Mode acquires/disposes the real cinematic ownership lease, checks overlay HUD canvases remain outside camera postprocessing, toggles volumes, reloads twice and verifies foliage globals clear/recover. These are programmatic camera/volume tests, **not manual input-driven running/Dash/Sling acceptance**.

The previous foliage report conservatively interpreted the PaniniProjection stripping message as disabling all postprocessing. Inspection of this installed URP's `PaniniProjectionPostProcessPass.RecordRenderGraph` shows it disables only that unused pass. Standalone off/fallback/regional comparisons verify the required grading and tonemapping are actually executing. No stripping or renderer-setting workaround was introduced.

Remaining manual acceptance: artist approval of subtle regional looks in final authored lighting, Scene handle/profile editing ergonomics, perceived transitions during real player-controlled running/Dash/Sling/flight, cinematic composition, and HUD readability at the user's resolution. The structural overlay checks do not claim a manual typography/readability pass. No mouse/keyboard desktop control was used.

## Preservation and reproduction

`Tools/verify_zone01_volumes.py` compares against f7b4a63d. Only three existing scene blocks change: Environment's child list, the Global Volume prefab instance's profile/priority overrides, and Clearing shot's component list. No existing scene block is deleted. The added objects are native Volume/collider/group objects and cinematic URP configuration. TerrainData and its ownership, terrain painting/layers, all vegetation, all five foliage wind regions/profiles, roads, quests, traversal, camera motion, UI and original imported profiles/materials are unchanged relative to that authored baseline.

With Unity closed, run `Tools/Run-UnityTests.ps1 -Platform EditMode -Rendered -Label <fresh-label> -Filter 'Windrunner.EnvironmentVolumes.Tests;GameplaySceneAndOwnedPrefabsHaveNoBrokenReferences'`, followed by PlayMode with filter `'Windrunner.EnvironmentVolumes.Tests;Windrunner.Foliage.Tests'`. Execute `Windrunner.EnvironmentVolumes.Editor.Zone01Volumes.BuildWindows` with `-atmosphereBuildLabel <fresh-name>` for a scene-only Development player, without altering the project build list. Run it with `-atmosphereCapture -force-d3d11 -logFile <absolute-path>` for disposable automated captures and exit. The helper is development-only and attaches only with that explicit command-line flag; direct scene startup uses the existing in-memory progression path, without selecting a saved playthrough.

The one-time Apply method refuses to overwrite existing profiles. Use native Inspector authoring for subsequent changes, not repeated migration.

## Final executed results

- Compilation and Edit Mode: **4/4 passed**; Play Mode: **3/3 passed**. Final XML names: `zone01-volumes-final-EditMode.xml` / `zone01-volumes-final-PlayMode.xml` under Logs/ProductionMigration.
- Windows Development: **Succeeded, 0 errors / 62 warnings**, 29.3266095 seconds, 2,395,629,732 bytes. Exact warning lines are recorded in the validation JSON; existing vendor/project obsolete-API and shader notices remain. No new EnvironmentVolumes compiler warnings were reported.
- D3D11 standalone: **exit0**, GPU Resident Drawer created, no logged runtime exceptions or BatchDrawCommand errors, all capture assertions passed. Regional normalized RGB deltas versus fallback: woodland .0106303, grasslands .0077764, highlands .0203289, coastal .0184264, valley .0167562; outside **0**. Postprocessing-on versus off is nonzero in every view.
- Standalone 60Hz-simulated camera sweeps at 7.5/40/80m/s across the woodland outer boundary passed. Maximum per-sample temperature changes .009085744 / .0483371 / .09638269; exposure remains0 on this particular woodland route. The broader Edit Mode route separately exercises the nonzero exposure transitions. These are rendered camera sweeps, not player-input simulation.
- Scene/protected-assets/GUID/meta audit passed. Only three allowed existing blocks changed, 23 blocks added, none removed. Build-generated URP resource-registration additions were inspected and restored. No rendering configuration change remains outside Zone01.
- The initial Edit and Play tests each exposed a batch-test precondition: VolumeManager must be initialized by an actual render before CreateStack. Tests were fixed and rerun; those initial failures are preserved in logs and not reported as passing.
