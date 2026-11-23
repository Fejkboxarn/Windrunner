# Bonus Objective regression cleanup

Branch: `feature/zone01-world-blockout`. Starting checkpoint: `8ec17f85`. Date: 2026-11-23.

## Root causes and corrections

| Original failing test | Actual failure | Finding and correction |
|---|---|---|
| `ZoneWorldBuildingTests.ProductionNodeRoutesAndWorldBuildingHierarchyRemainValid` | `InvalidOperationException: Route spacing exceeds forgiving targeting range` | `Zone01WorldBuilding.Validate` treated hierarchy sibling order as mandatory traversal links with a 35m maximum gap. No such links exist in the AirNode runtime. Additional manually authored folders are not ordered route graphs. Replace artistic spacing/ascent/ground-approach assumptions with target validity, non-buried positions, node type, visuals/materials, retained original groups and prefab references. |
| `MainMenuFlowTests.ZoneProductionPlayerAcquiresEveryAuthoredAirNode` | Expected 8, actual 19 | The scene legitimately contains nineteen enabled traversal nodes. Test every authored active node's registration, availability and actual production targeting from an airborne approach; do not assert a historical artistic count. All nineteen were acquired in the focused repaired run. |
| `MainMenuFlowTests.FourZoneQuestsUseNpcAbilitiesRetriesAndRealSaveReload` | `Real Cast projectile must credit the configured activity` | All stationary Wind Relay casts succeeded. The failure was the moving airborne pursuit target. The fixture projected its approach onto the ground, roughly ten metres below the target, and expected a straight non-homing shot to hit. It actually missed. Use a stationary airborne test setup for the close interception, retaining production input, charging, projectile, moving target and progression. Assert one release, actual projectile existence, exactly one hit on the intended target, no miss, objective completion, save/reload and NPC progression. |
| `MainMenuFlowTests.CinematicZoneFourQuestRenderedIntegration` | Same Cast-credit assertion | This rendered test calls the same four-quest coroutine. It shares the same incorrect ground-shot fixture and receives the same repair. |

No authored node, pursuit route, relay placement, terrain, quest definition, gameplay speed, projectile radius, aim assistance, damage/reward rule or progression runtime was changed.

## Reproduction and evidence

`regression-cast-diagnostic-02` reproduces the integrated candidate failure. `regression-baseline-01` temporarily loaded the recovery checkpoint `38cef9d9` scene/catalog and pre-Bonus `PursuitHost` eligibility gate. Exact current bytes were restored in `finally`. Both still failed at the airborne shot; the baseline also failed the historical node-count assertion.

The baseline diagnostic recorded: one release, one miss, player `(72.71, 15.10, -39.35)`, target `(72.53, 25.13, -39.48)`, cast origin `(72.95, 15.71, -39.22)`. It recorded zero misses for the relay shots. The repaired airborne fixture recorded player `(72.71, 23.58, -39.35)`, the same moving target position, one release, one hit and zero misses. The shot travelled for multiple frames; it did not call `Capture`, `NotifyPulseHit` or quest credit directly.

The authoritative path is:

1. `WindrunnerInputActionsFactory` binds Gamepad left trigger to Cast; the production reader reaches `AirCaster.Update`/`BeginCharge`/`Release`.
2. `AirCaster.Release` spawns `AirPulseProjectile` using the existing aim-assist policy and launch-time settings.
3. `AirPulseProjectile.Update` checks distance to its moving target along the projectile segment. A miss expires without publishing `PulseHit`; a valid hit resolves once and calls `NotifyPulseHit`.
4. `WindRelayHost.Cast` or `PursuitHost.Cast` receives that event and validates its explicit target and current activity.
5. `WindRelaySession`/`PursuitSession` invokes `ActivityProgression`, which commits the challenge and verified traversal fact through `ProgressionService`.
6. The existing objective evaluator, transaction writer, NPC turn-in/cinematic contract and slot load restore the result. The repaired test retains all four chapter/rank/reward and challenge replay assertions.

`AirCaster`, `AirPulseProjectile` and `WindRelayHost` are byte-identical in Git between recovery and Bonus integration. The only pursuit runtime change was the documented bonus-aware eligibility predicate; the baseline comparison restores the old predicate. This is a controlled scene/wiring/runtime-gate comparison, not a complete historical project checkout. It isolates the demonstrated failure without pretending to retest every older system.

`Tools/compare_bonus_regression_baseline.py` repeats the original four failing acceptance checks with original acceptance fixtures and validator, backups, project process guard and exact-byte restoration. Its expected failing runs are evidence, not candidate validation failures. Keep its test logs; do not run it against an open Editor.

## Coverage added

- Shared qualifying enemy and persistent collection events for a real story definition and bonus definition, with unrelated identities rejected, ticket deduplication, overlapping region owners, reward idempotency and reload.
- Existing overlap, leave/reenter, cancellation, actual PursuitHost capture/retry, collection lifecycle and failed-write tests remain enabled.
- The four-story integration now completes the actual Zone01 bonus hunt using the existing lethal enemy adapter alongside the story hunt, uses all three production bonus collectible interactions, rejects duplicate pickups and reloads both bonus completions without extra reward claims.
- The airborne test temporarily disables the test actor's motor only for stationary shot setup and restores it in `finally`. It does not establish real-input aerial traversal acceptance. The target continues moving throughout the charge/flight.
- The runner now omits the `-testFilter` argument when no filter is requested, allowing all discovered test assemblies/categories to run.

## Additional failures exposed by the unfiltered suite

The former 171-test report covered the production namespace, not every installed test assembly. The first unfiltered run executed **253 Edit Mode tests: 250 passed, 3 failed, none skipped**. All production tests passed; the three additional failures reproduced in `regression-baseline-edit-02` with the recovery scene/catalog:

- `Zone01VolumeTests.NativeRegionsProfilesAndCameraBindings`: expected six active volumes, found three. The recovery commit explicitly disabled authored regions and assigned the imported `VP_FW01_Summer` and `Glacier_PostProcess` profiles. Validation now checks all retained regions, profile references, collider/layer validity, finite settings, active fallback and camera wiring, without enforcing an artistic palette or enabled-region count.
- `Zone01VolumeTests.NativeBlendingCameraOffsetsAndFastTraversal`: expected no depth of field, but the authored Summer profile enables Bokeh DOF (`mode: 2`). The native smooth-blending test now owns disposable, deterministic profiles and bounds; the separate authored-scene rendered test remains enabled. No authored effect was disabled. The runtime reload/cinematic test likewise preserves and compares the authored active region count and stack instead of requiring five original regions and a particular temperature.
- `Zone01FoliageTests.ProductionTerrainContentAndMappingsSurviveReload`: compared the current `CentralBasin working.asset` with the historical migration manifest from before legitimate sculpting/painting saved in `38cef9d9`. It now snapshots current terrain, verifies preservation through scene reload, and retains the migration's mesh/prototype mapping and serialized-reference checks. The historical manifest and TerrainData are untouched.

The controlled original acceptance rerun reproduced all four original failures: one node-layout Edit Mode failure and all three Play Mode failures. A transient Windows write error occurred on automatic restoration; all eight files were subsequently restored from the exact recovery bytes and byte-verified. The comparison tool now retries transient restoration errors and retains recovery bytes if restoration cannot finish.

## Validation records

Final executed counts, original reproductions, equivalent build warning differences and serialized checks are recorded in `BonusObjectiveRegressionValidation.json`. The original `BonusObjectivesValidation.json` remains historical evidence for `8ec17f85`.

The final unfiltered Edit Mode run `regression-all-edit-03` passed **253/253**, with zero failures/skips, covering every discovered assembly and category. The unfiltered Play Mode run `regression-all-play-01` passed **89/89**, with zero failures/skips, including both original story tests, both production bonus examples and save reload, native environment/cinematic lifecycle and Movement Gym extreme cases. Fresh rendered story evidence is in `Logs/CinematicUIIntegration/rendered-639310463969497262`; the airborne pursuit view and completed four-story/bonus Journal view were inspected.

The initial new diagnostic failed compilation because of an escaped interpolated string; this was corrected before executing diagnostics. The first production Edit Mode iteration passed 172/174: only the two newly added test cases failed because they incorrectly assumed a rank-zero relationship record was already materialized. The established save model uses implicit rank zero until progression, so those test assertions were corrected. Neither iteration is represented as a pass.

Windows Development build `regression-windows-build-01` succeeded: **0 errors, 77 warnings**, 39.651919 seconds, 3,398,791,751 bytes. Output: `Builds/BonusObjectives/Windrunner.exe`. Native Zone01 progression/scene validation passed during that build. The D3D11 standalone evidence run exited **0**; ten captures and its memory-only state snapshot are under `Logs/BonusObjectives/RenderedRegression`. Shared story/bonus progress and collection-completion renders were inspected. The player log contains no exceptions, shader errors or BatchDrawCommand errors. Standalone kill evidence deliberately injects verified facts; actual production enemy adapters and full four-story completion were tested in Editor Play Mode, not represented as a Windows manual playthrough.

## Build warning comparison

The incoming equivalent build had 73 warnings. Its immediately preceding equivalent build had 74, including the Bonus evidence tool's `DEVELOPMENT_BUILD` deprecation warning that had already been removed before this task. All incoming 73 warning signatures occur in that preceding log; differences in shader variant context/mesh-list ordering are retained in the detailed JSON rather than treated as new defects.

The new build reports 77: no old signatures disappeared; four `pow` warning variants reappeared in `Assets/FoliageRegions/Shaders/TF_TreeLeaf.shader`, at lines **3216, 3454, 4392 and 4907** (Universal2D vertex/fragment, SceneSelection and ScenePicking). All four occur verbatim in `Logs/FoliageRegions/windows-build-validated.log`, predating Bonus Objectives. The shader last changed at `d391ba9f` and is unchanged against `8ec17f85`. Thus these are newly reported in this comparison, not newly introduced by this implementation. No actionable Bonus Objective/cleanup compiler warning remains. No shader was modified to suppress warnings.

Remaining debt includes vendor/legacy obsolete APIs and unused fields, generated foliage and imported shader numerical/deprecation warnings, two stripped hidden debug shaders, eight particle meshes with Read/Write notices and 165 mesh-collider pre-bake notices. The numerical shader warnings deserve a separate bounds/appearance audit; successful captures do not prove every shader input is safe. This task does not change authored foliage behavior or imported art to address unrelated warnings.

## Preservation and manual acceptance

`Tools/verify_bonus_regression_content.py` verifies protected content against `8ec17f85`, resolves Zone01/catalog GUIDs (including package metadata), and checks local scene file IDs. Native scene/progression validation runs with the Windows build. Test/import-generated fixture/material/settings serialization is inspected and restored, not committed as authored changes. The TestingCharacter retirement remains intact.

Manual follow-up remains: perform an actual player-driven jump/traversal interception on the airborne pursuit target; check preferred-resolution HUD readability; complete the two bonus examples through normal controls and revisit them after loading. The automated stationary airborne setup and scripted enemy adapter calls are not a claim of human gameplay or artistic acceptance.

No push, merge, new gameplay feature or broad runtime refactor.
