# Developer God Mode & Travel

Editor-only tools for the production player, including the current manually authored Zone 01. No scene, terrain, profile, prefab, spawn-marker or InputAction asset edits are required. The Movement Gym keeps its existing detached-camera F11 rig; this tool uses the production motor's displacement boundary for the actual character instead.

## Start anywhere in Zone 01

1. Open `Assets/WindrunnerProduction/World/Scenes/World_Zone01.unity` directly.
2. Open **Tools > Windrunner > Developer > God Mode & Travel**.
3. Position the Scene View camera above a clear area. Enable **Spawn at Scene View Camera** and set the vertical offset (default 1 metre).
4. Press Play. The camera pose is captured before the Play Mode transition, retained through domain reload, and consumed once after production startup. Player yaw and gameplay camera view are aligned; the normal third-person camera offset is retained.
5. If the capsule overlaps geometry or is below terrain, the request is refused and the ordinary spawn remains. Raise the Scene View camera and use **Teleport player to Scene View**. No available Scene View, a changed startup scene or a loaded playthrough also retains normal spawning with an explanation.
6. **Restore default spawn behavior** disables subsequent Scene View overrides without moving the current player or changing authored spawn markers.

## Travel and resources

- Focus the **Game View** for gameplay input; Scene View navigation remains separate. **F11** toggles flight. Change its Input System binding path in the panel if needed. The panel also offers explicit flight and noclip toggles.
- Flight uses the production **Move / SwimUp / SwimDown / Dash** actions, including current bindings: normally WASD, Space, Ctrl and Shift. Camera look remains owned by the production orbit camera. Adjust speed, boost and acceleration; acceleration zero is instant response.
- Normal motor simulation is bypassed only while flight owns its existing update/displacement boundary. Dash, Sling, Cast and swimming are interrupted and temporarily disabled; prior enabled states return on exit. The portable animation graph remains active.
- Collision-enabled flight uses CharacterController.Move. Noclip temporarily disables the CharacterController and uses the same displacement owner. Exiting inside geometry is refused; move clear or choose **Return to last safe position / end flight**. Teleport resets unwanted velocity. Explicit **Force teleport / enter noclip** permits unsafe destinations; safe-exit checks remain active.
- **Enable God Mode** makes AirPower effectively unlimited without changing capacity, recovery tuning, charge timing, perfect windows or ability behavior. **Unlimited Second Wind** is a separate reserve override. To test actual Second Wind transfer, leave main AirPower finite and spend some first: normal full-meter activation rejection is preserved.
- Disabling resource overrides restores original underlying balances. Developer overflow tickets are consumed without generating reserve gains and cannot be replayed afterward. Virtual Second Wind activation does not debit the real reserve.
- **Invulnerability is N/A:** this production player has no ordinary health, player-damage, death or fall-damage implementation. Enemy/Sling Node health is not player health. No health system was invented and no damage immunity is claimed.
- Hide **Developer HUD** for recording. This affects only the small developer status box, not production HUD/debug overlays, Wayfinder or targeting.

## Saves and cleanup

Tools deliberately operate only in **direct Scene Play with in-memory progression**. They refuse loaded persistent playthroughs. After the first override, the session stays marked as an unsaved developer session even after disabling the override: Save Copy and New Game/overwrite are blocked. This prevents developer-earned quest/equipment state escaping into a real slot. Stop Play Mode to start a clean test, or load a normal playthrough (overrides are then unavailable). No save schema or persistence service is replaced.

Menu/cinematic input ownership suspends flight; opening menus during ordinary gameplay does not clear movement. Scene reload and component disable/destruction restore temporary collision, ability and resource state. Reload consumes no previous Scene View request. Flight/resource toggles default off on each new scene session. Spawn preference, offset and optional F11 binding are per-user Editor preferences only.

## Validation and remaining manual acceptance

See `DeveloperTravelValidation.json` for executed results and logs. Tests use the actual production Zone 01, disposable colliders/input devices and in-memory state; they never save the scene or write real playthroughs. Save-slot rejection is tested both as a policy boundary and by actually loading a disposable saved playthrough after overrides. Real user slots are never loaded by the tests.

Still perform an interactive Editor acceptance pass: move the actual Scene View camera, enter/exit Play repeatedly (including your preferred domain-reload setting), teleport after live Dash/Sling, fly through water and around geometry, open/close menus, and confirm camera/animation comfort and overlay placement. Automated transform/input/cleanup assertions do not certify visual feel. No mouse or keyboard desktop control was used.

Tools are excluded from **all player builds**, including Development Builds; build validation verifies exclusion and normal player compilation, not standalone God Mode availability.

## Existing world-validation limitation

The full graphics-enabled Edit Mode run completed with 210/213 passing. Three existing checks (`ZoneActivityProgressionTests.ProductionSceneBindingsAndCastTargetVisibilityValidate`, `ZoneAuthoringTests.EditableBasinSupportsClearingAndQuestComposition`, `ZoneWorldBuildingTests.ProductionNodeRoutesAndWorldBuildingHierarchyRemainValid`) fail on `GetRootGameObjects().Single()`. The user's scene already had 21 roots at task start, verified by an unchanged SHA-256. Relevant assumptions are in `Assets/WindrunnerActivities/Editor/ZoneActivityIntegration.cs:127`, `Assets/WindrunnerProduction/Tests/Editor/ZoneAuthoringTests.cs:33`, and `Assets/WindrunnerFrontend/Editor/Zone01WorldBuilding.cs:77`. These checks need a separate update to locate the production root explicitly rather than restricting manual world-building to one root. No hierarchy or validator rewrite is bundled here. The loaded scene's serialized references pass validation.

## Windows build and warning scope

The Windows Development candidate at `Builds/developer-travel-20261120/Windrunner.exe` succeeded with zero errors and 77 warnings in 1667.2251161 seconds. This is the current working scene, including the user's uncommitted world edits; those edits are not part of the developer-tool checkpoint. The player assembly excludes the developer classes, motor delegate and override setters. This validates player compilation/exclusion, not interactive standalone visual acceptance.

Warnings comprise 35 compiler/analyzer messages (unchanged project and vendor scripts), 39 shader warnings, two mesh import messages (one unreadable particle mesh and 131 meshes without pre-baked collision), and the existing optional FEEL Cinemachine `MM_6D_Shake` resource with a missing script. Existing project warnings name `AirChimeTrial`, `AutumnPostProcessController` and `PlayerWindFeedback` obsolete object lookup APIs; vendor messages include Polyart/BK API usage, URP deprecated shader keywords/includes, TriForge `pow` inputs and stripped debug shaders. No warning repair or rendering/mesh setting change is bundled with the developer tool. The complete build warning list is preserved in `DeveloperTravelValidation.json`.
