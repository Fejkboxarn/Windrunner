# Migration progress

## Progression framework continuation (2026-11-13)

Baseline aa9e9d58 verified clean; branch feature/progression-framework. Hardening work is retained. Stage 1 definitions/state/rules/persistence implemented; progression-foundation Edit Mode **37/37** and existing Play Mode **25/25**, exit 0. Serialized contract and whitespace checks passed. See ProgressionFramework.md for the staged scope; no complete-framework claim yet.

Stage 1 checkpoint 3ffce279. World integration: progression-world-compile and progression-world-final Edit Mode **40/40** each; progression-world and progression-world-final Play Mode **28/28** each, exit 0. Real physics checkpoint, range checks, quest evaluation, independent race/puzzle rules and cinematic nested-pause restoration execute. Initial progression-world compile failed on an incorrect test-only Input System named parameter; corrected, original log retained. Serialized gate passed; no existing scene/prefab/profile edits. Next: Studio/journal/fixtures and expanded integration validation.

Stage 2 checkpoint 769a1b00. Stage 3 adds searchable Progression Studio with Undo/validated save/remapped duplication, keyboard-first journal/HUD and explicit missing-content fallback, persistent-root input handoff and one registry-owned feedback observer. An isolated engineering fixture contains two independent chapter definitions, a race, switch puzzle and one-second marker Timeline, excluded from shipping build settings. progression-studio-final: **41/41 Edit Mode, 29/29 Play Mode**, exit 0. Initial scene-generation and fixture-lifecycle failures plus fixes are preserved in ProgressionValidation.md/TestResults.json. Existing serialized contracts passed. No existing gameplay scene, prefab or profile changed. Next: final robustness, profiling and Windows verification.

Stage 3 checkpoint f45cdb8b. Final framework candidate: **46/46 Edit Mode** (progression-candidate), **31/31 full Play Mode** (progression-notification-final), rendered motor-driven fixture **1/1**, command/storage profiling **1/1**; all exit 0. Later checks cover every objective kind, real projectile-to-mechanism execution, persistent collection presentation, whole-fixture serialized references, scene binding guards, frozen world-session definitions and cinematic save-failure control recovery. Scene reload does not replay historical journal notifications.

Final Windows main: Builds/progression-final-20261113/Windrunner.exe, **Succeeded, 0 errors, 21 reported warnings**, 24.2806404 s, 1,212,201,809 bytes. Final standalone engineering fixture: Builds/progression-final-fixture-20261113/Windrunner.exe, **Succeeded, 0 errors, 5 warnings**, 6.0804185 s, 113,727,421 bytes. Both contain the identical final progression assembly hash recorded in ProgressionReleaseCandidate.md. Main/fixture rendered startup and main headless startup each survived 15 s with initialization and no matched errors. Harness termination is not graceful-shutdown acceptance. The three old CS0618 diagnostics absent from the last incremental build report remain unfixed; no new progression warning subject observed.

Serialized gate: zero failures; no pre-existing scene/prefab/profile/meta changes from aa9e9d58. Code/documentation whitespace checks passed. Command CPU median/p95: 10 quests 0.1927/0.2570 ms; 100 quests 1.8436/4.9651 ms; separate small durable writes 3.0752/4.8330 ms. See ProgressionPerformance.md for actual scope; no new allocation/GPU claim.

Continuation boundary: requested single-local-player framework implementation is integrated as an opt-in engineering candidate, not final story content or production-readiness sign-off. Start with ProgressionReleaseCandidate.md and ProgressionAuthoring.md. Remaining work is authored content/recipes, the explicitly unaccepted manual checklist, large-save/burst and target-player profiling, and future external reward consumers when designed. Do not repeat Character Tuning hardening, delete legacy assets, or silently install fixture quests in the playground. Nothing pushed or merged.

Baseline: `7bfdfe5e` (5P), `production-refactor`, 2026-11-12.

## Current handoff

RC2 packaged successfully: `Builds/migration-rc2-20261112/Windrunner.exe`, Unity 6000.6.2f1, zero errors / 24 classified warnings, 26.164 seconds, 1,222,126,654 bytes. Its 15-second headless startup initialized successfully with no matched exception/error/crash/load-failure lines; harness terminated its own process afterward. This does not test rendered player quality or graceful shutdown. ArchitectureReview.md and ReleaseCandidate.md identify unfinished gates; no migration-complete claim.

Resumed after usage-limit interruption at `67938aea`. The uncommitted profiling/warning stage was validated and checkpointed at `63e3408c`, followed by animation ownership `4bb6c7e8`, scoped camera/rewards `9dda123d`, and scene lifetime `a15a886f`. Latest suites: **27/27 EditMode** (`scene-lifetime-final`) and **18/18 PlayMode** (`scene-lifetime-cursor`), exit 0. Two rendered profiling runs each passed 1/1 with native frame allocation calibration. BuildWarnings.md/JSON classify all 21 original RC1 build warnings. RC2 packaging follows below.

Overall production architecture migration remains incomplete; manual acceptance and the remaining scope are at the end of this file. TestResults.json preserves actual runs, including failures, source hashes, rendered profiles and build reports. Earlier counts below are historical stage evidence.

## Historical first-pass record

- Repository/source inventory and migration plan created. No 5Q implementation identified.
- Stage 1 complete: executable baseline, inventory, documentation and content-debt gate.
- Stage 1 checkpoint: `71f3f62`.
- Material ownership checkpoint: `4a1503bb`.
- Motor simulation checkpoint: `933d05f3`.
- Current: checkpoint validated feedback/animation lifetimes and composition checks. Overall migration is **not complete**.
- Unity executable: `C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe`.
- Baseline Unity licensing and compilation confirmed by actual batch runs.
- `baseline-EditMode`: 4 passed / 11 failed (wrapper incorrectly rejected normal PASS logs). Corrected wrapper captures errors and requires a PASS message.
- `baseline-fixed-EditMode`: **15 passed / 0 failed**, exit 0.
- `baseline-content-EditMode`: compilation failed on obsolete Unity 6.6 `objectReferenceInstanceIDValue`; changed to entity ID API.
- `baseline-content-fixed-EditMode`: 15 passed / 1 failed, batch-mode empty scene restoration error; corrected cleanup.
- `baseline-content-final-EditMode`: 15 passed / 1 failed, revealing 10 existing broken references: four waterfall AudioSource resources and six bird particle sprite entries. No missing scripts reported. Test now checks exact baseline debt; it does not claim clean content.
- `baseline-PlayMode`: **1 passed / 0 failed**, exit 0. Loaded actual gameplay scene, found one motor and production input host, checked finite player position for 60 frames. This is startup smoke coverage, not gameplay-feel acceptance.
- Raw XML and logs: `Logs/ProductionMigration/` (ignored local artifacts). Baseline inventory includes serialized SHA-256 fingerprints and no duplicate Assets GUIDs.
- `baseline-recorded-EditMode`: **16 passed / 0 failed**, exit 0; integrity test requires the exact 10 baseline reference issues, with no additions.
- Baseline PlayMode changed two shader float values in vendor `Canvas 4.mat` via the resource bar. Restored the known test-induced changes from HEAD; no user changes were present. This is a real asset-ownership defect, so its fix precedes motor work. No scene/prefab migration has been performed.
- Material ownership: added a regular C# lease owned by AirPowerProgressBarUI. It clones the plugin material in Play Mode, binds its graphic/renderer, restores references and destroys the clone on teardown. Vendor code and serialized fields remain unchanged.
- `material-ownership-PlayMode`: **1 passed / 0 failed**, exit 0. Actual scene startup plus authored-material immutability, runtime instance ownership and destruction after scene unload verified.
- `material-ownership-EditMode`: **16 passed / 0 failed**, exit 0.
- Baseline serialized fingerprint comparison: **0 changed**; Git diff has no scene, prefab, vendor material or existing metadata changes.
- Motor simulation: regular C# owns velocity, jump/reward frame ordering, gravity, collision response, impact reset and external traversal velocity lifetime. PlayerMotor retains identical serialized fields/public API and performs the same CharacterController.Move plus facing update. No scripts/assets moved, no execution-order changes, no gameplay tuning changes.
- `motor-simulation-EditMode`: **17 passed / 0 failed**, exit 0. New frozen-5P integration-order oracle compared 60,000 frames at 30/60/144 Hz and 100 ms, with impulses, rewards, jumps, collision normals, landings, impact reset and external velocity lifetime. Existing individual-rule parity checks also passed. This does not prove full physics/gameplay-feel parity.
- `motor-simulation-PlayMode`: 1 passed / 1 failed: synthetic keyboard input did not reach the fixture. Isolated headless Input System routing and cleaned persistent project host between fixtures.
- `motor-simulation-isolated-PlayMode`: 1 passed / 1 failed: Input System destroyed temporary settings on replacement, causing teardown failure. Retained/restored the original temporary settings object explicitly.
- `motor-simulation-final-PlayMode`: **2 passed / 0 failed**, exit 0: scene/material lifecycle plus actual keyboard-driven CharacterController movement, jump, zero-timescale pause and landing.
- `python Tools/verify_serialized_contracts.py`: **passed**, no existing serialized/configuration content changes or removed/retargeted direct SerializeField declarations. Script GUIDs and scene/prefab content unchanged. `git diff --check` on changed code/docs passed (Unity-generated metadata's conventional trailing spaces excluded).
- `observer-lifetime-before-EditMode`: **18 passed / 2 failed**. Tests reproduced a throwing feedback listener suppressing later listeners and a disposed animation session accepting a new subscription.
- Observer lifetime fix: cached immutable subscriber snapshots preserve multicast ordering and subscription-change semantics without allocating an invocation list on every publish; each exception is logged independently. Disposed animation sessions reject rebinding. Normal gameplay event order and animation configuration are unchanged.
- `observer-lifetime-after-EditMode`: **20 passed / 0 failed**, exit 0.
- `animation-ownership-PlayMode`: **2 passed / 0 failed**, exit 0. In addition to movement/material checks, actually started the installed portable graph, checked legacy writers suspended, checked controller/fireEvents/rootMotion and writer states restored, restarted graph, disabled/re-enabled bridge and verified return to observation mode.
- `composition-final-EditMode`: **21 passed / 0 failed**, exit 0. Added gameplay-scene composition gate: one of each of 11 core components, same CharacterController for motor/Sling/swimming, and matching serialized input/resource/targeter/reward/animation references.

## Continuation

### Autonomous continuation — movement authority

- Read all handoff documents; starting branch clean at `8dfe6a68`.
- Writer inventory: `MovementAuthority.md`; raw source scan in `Logs/ProductionMigration/writers-scan.txt`.
- Added regular C# PlayerDisplacementAuthority as the single synchronous CharacterController.Move boundary. Motor, Sling path/impact/hold and swimming keep original call order, callbacks, displacement arithmetic and execution orders. Standalone swimming retains a local driver when no motor exists.
- `movement-authority-PlayMode`: 2 passed / 1 failed due to reflection selecting Activator's bool overload through Unity Object's implicit conversion. Corrected constructor argument array.
- `movement-authority-fixed-PlayMode`: **3/3 passed**, exit 0. New fixture compared all 360 intermediate displacement steps and collision flags against direct CharacterController.Move, including floor/wall contacts. Existing motor, material and animation takeover tests passed.
- Serialized-contract gate: passed; no serialized content or field changes.
- `movement-authority-EditMode`: **21/21 passed**, exit 0. Movement stage ready for local checkpoint; next is engine time ownership.
- Checkpoint: `5f4f6645`.

### Autonomous continuation — time ownership

- TimeScaleArbiter owns disposable nested pause and slowdown requests; UnityTimeAuthority is the single engine-clock writer in owned runtime. HitStopEnvelope preserves the original standalone quality/hold/recovery equations.
- Deliberate overlap correction: pause dominates slowdowns and freezes hit-stop/impact-hold clocks, ability execution, camera and FOV recovery. Releasing/disabling one owner cannot restore stale time or override another owner. Unpaused hit-stop presentation still uses original clocks.
- `time-authority-EditMode`: **24/24 passed**, exit 0; includes nested requests, fixed-step restoration and 400 legacy-envelope scenarios.
- `time-authority-PlayMode`: **4/4 passed**, exit 0; actual pause menu + two hit-stop sources + nested pause + source disable + recovery tested, alongside previous physics/animation/material gates.
- Serialized-contract gate passed; no scene/assets/serialized fields changed. See `TimeOwnership.md` for policy and limits.
- Checkpoint: `617cb5e8`.

### Autonomous continuation — ability composition

- Added AirCastSession and explicit IAirPowerBudget/AbilityResourcePolicy; moved Dash execution decisions into its session and routed Sling through PlayerInputReader's configured action. Preserve resource/depletion semantics, sticky targeting and event order. Destroyed Unity resource references are normalized at the adapter boundary.
- `ability-composition-EditMode`: **25/25 passed**, exit 0; includes 20,000 cast-session cases and payment/depletion/reward tests.
- `ability-execution-PlayMode`: 5/8 passed; fixture teardown reused an existing scene name, preventing later scenarios. Fixed cleanup reuse.
- `ability-execution-fixed-PlayMode`: 6/8 passed; Sling fixtures assumed pre-upgrade default settings and waited scaled frame counts for an unscaled impact hold. Made policy explicit and bounded waits by real time.
- `ability-execution-clocks-PlayMode`: **8/8 passed**, exit 0.
- `ability-edges-final-PlayMode`: **8/8 passed**, exit 0; added reward-to-Dash subscriber check, second airborne jump rejection, reversal, camera/FOV pause. Actual perfect/normal Sling and Cast execution, payment/feedback order and resource interruption validated. See `AbilityComposition.md`.
- `ability-final-EditMode`: **25/25 passed**, exit 0. Serialized-contract and code whitespace gates passed; ready for ability checkpoint.
- Checkpoint: `365d6aaf`.

### Autonomous continuation — decorative references

- Traced all 10 missing references to three source prefabs. Four scene AudioSource failures inherited one absent audio GUID from two waterfall splash prefabs. Six bird failures inherited two absent sprite GUIDs in a prefab configured for Grid texture-sheet mode (8 columns), where sprite-mode entries are unused.
- Reused bundled Water_Waterfall_Small.wav for the small-waterfall emitters; original missing clip cannot be recovered from repository/history. This restores audible ambience and needs human mix acceptance. Cleared only the unused bird sprite references; texture/material/grid animation unchanged.
- Four reference lines changed across three prefabs. No assets/components deleted, no GUID changes, no scene reserialization. Exact pre/post canonical hashes and rationale are in ContentRepairs.json; serialized gate now permits only these exact reviewed repairs.
- `content-repair-EditMode`: **25/25 passed**, exit 0. The integrity test now requires **zero** missing scripts/broken references in enabled gameplay scenes and owned prefabs; the ten-item exception list was removed.
- `content-repair-PlayMode`: **8/8 passed**, exit 0. Exact content-repair hash gate passed.
- Checkpoint: `fc550cfc`.

### Autonomous continuation — measured UI simplification

- `runtime-profile-before-EditMode`: **26/26 passed**, exit 0. Initial profiling exposed counter uncertainty.
- `runtime-profile-calibrated-EditMode`: **26/26 passed**, exit 0. Confirmed GC.GetAllocatedBytesForCurrentThread is unsupported here (8 KiB calibration reports zero). No zero-allocation claim is made.
- Calibrated UI resource callback: 4.7852 ms/100,000 reads versus typed getter control 1.6864 ms. Removed unnecessary guessed-member reflection from the sealed AirPower binding; preserved all serialized fields/plugin animation behavior.
- `runtime-profile-after-EditMode`: **26/26 passed**, exit 0. UI callback 2.6680 ms/100,000 reads; typed control 1.8505 ms; feedback dispatch 0.9616 ms. See PerformanceFindings.md for limits.
- `ui-profile-after-PlayMode`: **8/8 passed**, exit 0. Actual gameplay UI/material and all traversal regressions passed. Serialized-contract gate passed, including support for combined SerializeField attributes.
- Checkpoint: `27fa589d`.

### Autonomous continuation — input lifecycle and candidate verification

- Reproduced two input defects: canceling the sole System action's rebind left Pause disabled, and Dispose cancellation callbacks could start an orphaned rebind. Restore from the service's map policy and mark disposed before callbacks; finally guarantees asset cleanup even if a cancellation callback throws.
- `input-lifecycle-before-PlayMode`: **3/10 passed, 7 failed**, exit 2. The orphaned rebind also interfered with later input scenarios; all failures retained in evidence.
- `input-lifecycle-after-PlayMode`: **10/10 passed**, exit 0. New tests cover System restoration, menu-aware gameplay cancellation, reentrant disposal rejection and idempotent cleanup.
- `candidate-final-EditMode`: **26/26 passed**, exit 0. Serialized-contract gate passed; only the exact three documented decorative prefab repairs differ from baseline content.
- Initial Windows build `migration-20261112`: succeeded, **0 errors / 40 warnings**, 56.388 seconds, 1,222,122,846 bytes. A final candidate build follows to include input fixes. Build scripts never overwrite artifacts or run beside an existing Editor.
- Warning families include inherited FindFirstObjectByType calls, vendor BinaryFormatter/API warnings and vendor shader warnings. The retained hidden legacy resource fallback field also reports unused; no claim of warning-free compilation.
- Final Windows candidate `migration-rc1-20261112`: succeeded, **0 errors / 21 warnings**, 25.153 seconds, 1,222,122,846 bytes. Artifact: `Builds/migration-rc1-20261112/Windrunner.exe`. Incremental builds do not re-emit every earlier shader warning; a lower warning count is not evidence of fixes.
- Headless candidate startup: initialized Unity and remained running for **15 seconds**, no matched exception/error/crash/load-failure lines. Harness then stopped only its own process. This is not rendered gameplay or graceful-shutdown validation; graphics/audio/feel still require acceptance.
- `Tools/Record-MigrationResults.py` refreshes committed test/build summaries and SHA-256 source/XML/log evidence without discarding failed runs. Local raw logs, XML and build artifacts are ignored by Git.

## Next implementation scope and release gates

### Resumed: animation and feedback ownership

- Interrupted profiling/warning stage checkpoint: `63e3408c`.
- WindrunnerAnimationSession now accepts an explicit player source and ignores other players' and unowned semantic requests. A destroyed owner never becomes a broadcast listener. Existing three-argument callers retain observation compatibility; the installed bridge supplies its motor owner.
- Bridge and emitter expose non-owning BindFeedbackService APIs; explicit null means unbound, not global fallback. Emitter rebind/disable/re-enable disposes and recreates exactly one subscription set. No clips/mappings or graph startup settings changed.
- `animation-player-ownership-EditMode`: **27/27 passed**. `animation-player-ownership-PlayMode`: **15/15 passed**, both exit 0. Existing live graph takeover/restoration and traversal checks remain green. Serialized-contract gate passed.

### Resumed: camera and death-reward scope

- Animation ownership checkpoint: `4bb6c7e8`.
- Verified serialized camera and Sling death-reward references before modifying fallbacks (`explicit-scene-baseline-EditMode`: 27/27 passed). Targeters, Cast, Sling, hit/reward feedback now prefer their motor's view; a configured motor with no view no longer captures another player's MainCamera. Explicit serialized camera overrides remain authoritative.
- Death reward resolves missing resource only from its specified player, never an arbitrary scene resource. Two-player Play Mode delivery test confirms recipient isolation. Added destroyed-target cancellation during charge and paid traversal, including baseline no-refund semantics and external-velocity cleanup.
- `scoped-camera-rewards-PlayMode`: 16/16 passed; `scoped-ownership-final-PlayMode`: **17/17 passed**; `scoped-ownership-final-EditMode`: **27/27 passed**, all exit 0. Serialized-contract gate passed.

### Resumed: application lifetime across scene reload

- Camera/reward checkpoint: `9dda123d`.
- Reproduced persistent-root reload failure (`scene-reload-before-PlayMode`: 0/1, exit 2). The scene-authored duplicate now retires at frame end; existing application services remain canonical. The duplicate input adapter hands off the new scene's UI module before retirement. Persistent pause view, input service and pause state survive.
- Menu disposal releases generated binding rows. Camera startup respects an already-open pause menu instead of locking its cursor.
- `scene-reload-after-PlayMode`: 1/1 passed; `scene-lifetime-final-PlayMode`: 18/18 passed; `scene-lifetime-cursor-PlayMode`: **18/18 passed**; `scene-lifetime-final-EditMode`: **27/27 passed**, all exit 0. Full-scene reload verifies one root/host, same input service, live scene UI module, no duplicate rows, paused cursor and normal resume. Serialized-contract gate passed.
- ArchitectureReview.md distinguishes validated ownership from remaining authored-content, packaging, profiling and compatibility-adapter debt. No production-readiness sign-off.

### Post-RC1: scoped player bindings

- Added explicit non-owning input-service binding on PlayerInputReader. Disposed bindings remain inert; they never silently switch to the global player. Existing unbound scenes retain their compatibility host fallback.
- Camera sensitivity/cursor decisions use its serialized reader. Sling input uses the motor's actual configured reader; optional FOV effects resolve only on the player and camera kicks only on its assigned camera, removing scene-wide cross-player searches.
- `player-bindings-PlayMode`: **11/11 passed**, exit 0, including independent action overrides/menu state and disposed-binding isolation. `player-bindings-EditMode`: **26/26 passed**, exit 0. Serialized-contract gate passed; no serialized content changed.
- Remaining: explicit scene composition of the input binding and broader presentation/global-host discovery cleanup; this stage does not claim multiplayer support.

### Post-RC1: Sling presentation separation

- Scoped binding checkpoint: `de21c2c1`.
- AirSlingPresentation now owns 11 synchronous camera/FOV, bank, flip, VFX/audio and hit-stop commands. Controller retains gameplay decisions, serialized references and event ordering. No deferred event queue or additional MonoBehaviour was introduced. Both existing cleanup calls remain at their original positions.
- `sling-presentation-PlayMode`: **11/11 passed**, exit 0. `sling-presentation-EditMode`: **26/26 passed**, exit 0. Full charge/path/impact/launch and event-order regressions passed. Serialized content unchanged.
- Authored animation audit: WindrunnerActionClips.asset contains `actions: []`; five profile mappings remain -1. Existing locomotion clips do not establish equivalent action mappings. Activation/legacy retirement is blocked by missing authored action configuration; unrelated architecture/testing can continue.

### Post-RC1: water and interrupted input

- Sling presentation checkpoint: `154d0154`.
- Added real water mesh/swimming tests covering entry, pause, removed-water exit grace, recovery and disable. Device removal at a short charge initially passed (`water-device`: 13/13), but perfect-window removal reproduced an unintended paid Sling release (`device-perfect-before`: 12/13, exit 2).
- Input service now tracks participating devices and publishes an interruption generation on removal/disconnection/disable. Sling and Cast cancel charging before release processing when it changes. Subscriptions are removed on disposal. This is an intentional correction: device loss must not fire a perfect ability.
- `device-perfect-after`: 13/13 passed. `water-device-final-PlayMode`: **14/14 passed**, exit 0, including Cast cancellation without projectile and successful input after reconnection. `water-device-final-EditMode`: **26/26 passed**, exit 0. Serialized-contract gate passed.

### Post-RC1: profiling, warning audit and ownership cleanup

- Water/device checkpoint: `67938aea`.
- RenderedSceneProfileTests captures actual nonblack 1280x720 scene output on RTX 5070 Ti/DX11, with warmup and calibrated native frame allocations. Both runs passed. Median frame times 6.492/6.192 ms; p95 7.263/7.004 ms; frame allocations 4,596/3,570 bytes. Editor/Test Runner overhead prevents attribution or a shipping FPS claim. See PerformanceFindings.md.
- Exported the original RC1 BuildReport: all 21 warnings classified, including three missing-script vendor Resources not covered by gameplay scene integrity checks. Build tool now records exact warning messages. No vendor resources deleted.
- Reader binds the early production host once at Awake; swimming uses the motor's configured input/controller. Removed only unused nonserialized trial state; retained serialized UI legacy capacity with narrowly scoped warning suppression.
- Architecture inventory scans 205 owned runtime sources: 21 discovery sites, 8 global-service accesses, one physical Move boundary, and pose/material ownership candidates. These are review signals, not proof that components are obsolete.

1. Review remaining compatibility adapters outside the core scoped camera/input/feedback/reward paths. Explicit APIs and isolation tests exist; the application still has one local input host and no general multiplayer guarantee.
2. Expand broad water/ability collision overlap, obstruction and hardware reconnect acceptance. Sling presentation separation, basic swimming/device loss, target destruction and reward recipient tests are complete.
3. Author/test portable action mappings (all five currently -1; auto-start false). Keep legacy humanoid fallback until visual and gameplay parity passes. Do not invent mappings or remove a functioning writer without an authored replacement.
4. Representative player traversal CPU/GPU/GC captures, node-count scaling, FEEL saturation and large-selection Inspector measurement. Rendered Editor baseline and native frame allocation calibration now work; per-method attribution and shipping-player budgets remain unverified.
5. Scene/prefab composition and proven obsolete-code removal after the above dependencies; final production architecture sign-off.

Known risks: compatibility discovery and retained legacy presentation, unassigned animation actions, broad hardware/water/obstruction coverage, inherited vendor/API/shader/importer warnings and three missing-script optional FEEL Resources in packaged content. Vendor/demo source was inventoried, not exhaustively code-reviewed. Zero broken references applies to enabled gameplay scenes and owned prefabs. Rendered pixel validation does not establish visual quality, audio output or gameplay feel.

Required in-engine acceptance: full movement/jump/momentum comparison, manual and reward dash, normal/perfect Sling and cast, collision/occlusion/cancellation, water traversal, camera/FOV/bank/sensitivity, pause during hit-stop/impact hold, rebinding/gamepad/device loss, audible/visible FEEL effects and animation action transitions. Do not label this production-ready until these and the remaining stages pass.

Run `powershell -NoProfile -ExecutionPolicy Bypass -File Tools/Run-UnityTests.ps1 -Label <fresh-label>` and again with `-Platform PlayMode`, with no Editor running. Run `python Tools/verify_serialized_contracts.py`. Detailed results/source fingerprints are in `TestResults.json`; full XML/logs remain locally under `Logs/ProductionMigration/`.
- Remaining work and manual acceptance matrix: `ProductionMigration.md`.

### Placeholder action integration and graph ownership

- Extended the existing portable action graph with deterministic priority/interruption, phase groups, looping, speed, masks and cancellation. Added source-scoped Dash events and configurable Inspector workflows; no parallel animation framework.
- Reused audited compatible flip/Sling and start/stop/pivot/fall/landing clips. Cast, Dash and Sling-charge slots safely remain unassigned. Automatic takeover remains disabled for visual acceptance; legacy writers remain recoverable. See AnimationWorkflow.md and AnimationClipInventory.json. Three profile asset changes are hash-allowlisted; scene/prefab GUIDs unchanged.
- Edit Mode animation-transitions-final: **31/31 passed**. Play Mode animation-owner-registry: **18/18 passed**, exit 0. Includes live placeholder graph, missing actions, priority/cancel rules, independent profile overrides, transitions, duplicate portable-owner rejection and restoration. Serialized-contract audit passed.
- Preserved failed experiments: private legacy field compile failure; initial graph fan-out error; missing transition-slot test; Animator.hasBoundPlayables incorrectly rejecting the legacy controller. Fixed with actual clip collection, single layer mixer, compatible optional transitions, and weak per-Animator portable ownership registry. All results retained in TestResults.json.
- Remaining: representative scenario profiling, vendor/caller review and refreshed integrated Windows candidate; visual action/landing parity remains manual. Earlier empty-action-profile blocker statements are superseded by this stage.

### Presentation owner completion and representative measurements

- Animation checkpoint: `05ba46c1`. Added explicit camera views on Cast/Sling/targeting facades; charge UI, reticle, Cast presentation and legacy locomotion camera fallbacks follow their configured owner. Explicit serialized overrides remain authoritative; an unbound owner cannot capture another player's MainCamera. Scene/prefab assets unchanged.
- `presentation-owner-final-PlayMode`: **19/19 passed**, exit 0. `integrated-actions-final-EditMode`: **31/31 passed**, exit 0. Serialized-contract and whitespace checks passed.
- `traversal-scenarios` and repeat each **1/1 passed**: eight real movement, animation, UI reload, Sling, Dash, Cast and water scenarios. CPU/GC/memory results and limitations in PerformanceFindings.md; measurements do not establish a new attributable bottleneck or shipping FPS.
- CompatibilityDependencies.json records serialized users and source callers for retained adapters. All reviewed adapters still have scene references and installers/tests; none was removed solely for its prototype name. Three optional vendor Resources are noncritical unsupported integration templates (details in ArchitectureReview.md), not core architecture blockers.

### Integrated RC3 verification and acceptance handoff

- Presentation/profiling checkpoint: `9354f251`. Final Windows candidate `Builds/migration-rc3-final-20261112/Windrunner.exe`: succeeded, zero errors, 24 classified warnings, 25.77 s. Only post-suite source change is a corrected action restart tooltip, compiled into this candidate.
- Final full suites remain 31/31 Edit Mode and 19/19 Play Mode; two eight-scenario profiling passes. Final serialized audit and whitespace checks passed. TestResults.json records exact evidence, failed iterations and source hashes.
- ArchitectureReview.md and CompatibilityDependencies.json now distinguish critical ownership from supported legacy adapters and optional vendor templates. Missing authored clips have safe fallbacks and documented Inspector replacement workflows. No functional legacy component or important asset was removed.
- Current implementation is an integrated single-player architecture candidate. No known critical engineering defect remains in the executed audit scope; production readiness is **not** declared. Remaining work is explicit visual/gameplay/hardware acceptance, enabling portable takeover only after parity, acceptance-dependent legacy retirement and deeper target-player/GPU/stress profiling. No shipping FPS or allocation improvement is claimed from un-attributed Editor measurements.
- See ReleaseCandidate.md for the full inventory, warning/content categories, exact test/build evidence and manual checklist. Resume from that checklist; do not repeat completed architecture stages or delete compatibility components solely by name.

- Exact final-candidate startup: headless and DX11 each survived 15 seconds, initialization confirmed, zero matched errors. Rendered process aggregate CPU 10.53125 s; peak working set 1,012,662,272 bytes; ending private memory 2,609,991,680 bytes. Includes startup/idle, not frame timing.

### RC3 manual acceptance: targeted waterfall correction

- Starting checkpoint 28606d4f, clean working tree. User reports 8/11 manual areas exercised without significant gameplay differences, but no item identities supplied; no additional individual acceptance passes inferred. Architecture remains frozen.
- Root cause: fc550cfc repaired missing decorative waterfall clips with an audible substitute, activating four volume-1 direct-output loops alongside the original tuned .004 ambience. Spatial Blend was already 1. Neither scene lifecycle nor feedback pools introduced them. Scene, original ambience prefab and mixer match 5P byte-for-byte after newline normalization.
- Clear only the two substituted splash prefab clip references. Preserve all original ambience settings, mixer, transforms, source components and other sounds. Baseline silence is restored without broken GUIDs. ContentRepairs exact hashes updated.
- Added actual-scene configuration/reload/listener regression test; pre-fix test failed with five audible configured sources instead of one. Post-fix full Play Mode suite passed 20/20; final Edit Mode suite passed 31/31, both exit 0. Final broadened duplicate detection is included in the subsequent final run.
- Added ManualAcceptanceGuide.md (eleven numbered areas; no inferred passes), read-only audio audit/selection and Play-Mode-only acceptance helpers. Hub helper process is now distinguished from Editors by the test harness.
- WaterfallAudioRegression.md/json contain causal evidence and preserved settings. Audible near/far mix, unchanged other sounds and reload still require manual verification. No Windows rebuild was requested/performed; the existing RC3 executable remains unchanged.

- Final validation: waterfall-final-EditMode **31/31 passed**, waterfall-final-PlayMode **20/20 passed**, both Unity exit 0. Final serialized-contract audit has zero failures; git diff --check passed. Runtime duplicate detection covers both object and clip names.

### Character Tuning Studio: isolated profile authoring

- Started clean at 9a604f4a. No deletions in the initial dependency audit. Inventory and live composition are in LegacyRetirementInventory.json and CharacterCompositionAudit.json.
- Added Tools > Windrunner > Character Tuning, using 21 existing module profiles and 33 actual player/camera bindings. Drafts, search/categories, validation, baseline comparison, explicit Save, Undo/Revert, preset capture/application and independent profile duplication preserve existing runtime authorities. Petra preset indexes current assets without changing their values.
- Live preview allowlist covers movement/Dash/resources/camera, Sling/Cast/targeting/reward and water. Cached animation/pool settings require explicit save and restart. Other characters' authored references remain isolated.
- tuning-foundation Edit Mode: 31/32, test scene-restoration failure (not runtime parity); corrected test's empty-scene handling. tuning-scene-restore: 1/1 passed. tuning-live Play Mode: 21/21 passed. Full final Editor validation pending its result below.
- Next stage: explicit portable-by-default ownership and production-only diagnostics, then reference-safe retirement only where parity is proven.
- tuning-studio-final Edit Mode: **32/32 passed**, exit 0. Serialized contract check passed; no pre-existing gameplay asset changed in this stage.

### Production-only ownership and verified component retirement

- Studio checkpoint: fee61215. Enabled automatic portable ownership with productionOnly fail-closed stop behavior. Detached the player's legacy Animator controller; retained its Avatar and all node controllers. New character animation profiles default to portable production ownership.
- production-only-first Play Mode: **22/22 passed**, including runtime physical removal of legacy pose writers, startup, stop/re-enable, missing-clip fallback and real ability/resource/device/water tests. Retired ten disabled legacy/overlay components from the scene only after that evidence; cleared every incoming scene reference and refreshed Petra's preset. production-retired Play Mode: **22/22 passed**.
- Removed the completed WindrunnerPlaceholderActionSetup source/meta after zero-caller/GUID-reference audit. Legacy type definitions remain because historic installers, facade serialization and tests still depend on their APIs; exact retirement conditions are documented, not treated as active gameplay authorities.
- production-final and production-tuning-integrated Edit Mode: **32/32 passed** each. The first expanded Save/Undo check exposed the wrong integrated-weapon validator being used for a standalone ground profile; tuning-save-undo failed 0/1, then tuning-save-undo-fixed passed 1/1 after selecting AssertStandaloneValid. Actual save/Undo, numerical-copy parity, source isolation and no-op saving now execute.
- Next: final suites, representative rendered measurements, Windows candidate and startup validation. Production-only animation visual acceptance is a new manual gate; the user's earlier 8/11 RC3 observations do not automatically pass it.

- Final production-tuning-release suites: **32/32 Edit Mode**, **22/22 Play Mode**, both exit 0; serialized-contract and whitespace gates passed. Representative rendered profile and build verification follow.

- Rendered production-traversal-profile: 1/1 passed (eight actual gameplay/lifecycle scenarios). production-rendered-baseline: 1/1 passed, calibrated native allocations; 1280x720 DX11 median 6.1655 ms, p95 6.9400 ms, median frame allocation 2,664 bytes. Editor/test overhead applies; no shipping-FPS or causal optimization claim.
- Windows production-tuning-20261112: succeeded, 0 errors, 24 inherited/classified warnings, 24.36 s, 1,212,161,806 bytes. Headless and rendered DX11 startup both survived 15 seconds, initialized and logged no matched runtime errors.
- Tuning authoring sources grouped under Editor/CharacterTuning with all existing script GUIDs retained; no new runtime assembly or hot-path discovery introduced. Current composition export and full data-asset reference inventory recorded.

### Closed legacy source retirement and integrated candidate

- Starting checkpoint dac51246. Retired ten legacy runtime definitions and seventeen dependent historic installers/custom Editors after zero-GUID-user and caller-closure review. Removed their now-null bridge/movement-visual fields and matching scene keys. Required presentation events and bank/lean remain. Exact files/hashes/reasons are in SourceRetirements.json.
- Removed the detached Batch19_PlayerHumanoid controller after zero GUID/path/name callers; kept all clips, Avatar and node controllers. No third-party resource removed. The script/meta/content gate now checks exact reviewed retirements and field-removal contracts. Disabled rename inference in this gate because Git incorrectly paired two unrelated small meta files; actual GUIDs were unchanged.
- legacy-source-retirement: **32/32 Edit Mode and 22/22 Play Mode passed**, Unity exit 0. production-clean-references: **32/32 Edit Mode passed**, exit 0 after controller removal. Tests assert retired runtime types do not exist and production animation still owns startup/lifecycle. All earlier failed test iterations remain in evidence.
- Final rendered scenarios, Windows build/startup and evidence refresh follow below. No new gameplay numerical tuning or authored animation content introduced.

- production-clean-traversal rendered Play Mode: **1/1 passed**, eight scenarios. Final Windows production-clean-20261112: **Succeeded**, 0 errors, 24 warnings, 24.1062 s, 1,212,117,318 bytes. Warning subjects unchanged; three vendor shader variant detail blocks differ.
- Exact final candidate headless and DX11 startup each survived 15 seconds, initialized and logged no matched errors. Rendered process CPU 10.875 s, peak working set 987,619,328 bytes, ending private memory 2,579,845,120 bytes. Harness deliberately ends its process; no graceful-shutdown/gameplay claim.
- Final serialized gate and retired-GUID scan passed with zero failures/users. All numerical profile defaults and important assets retained. TestResults.json refreshed with actual results including failures. Final whitespace check passed.
- Engineering implementation for the requested Studio/production-only cleanup is integrated; retained live adapters/authoring data and uncertain vendor content have explicit retirement conditions. Manual ProductionOnlyAcceptance.md remains not tested; do not infer its completion from earlier RC3 observations. Target-player performance attribution and authored animation polish remain follow-up gates. Resume with that checklist, not repeated migration work.

### Reliability hardening: P1 boundary fixes (2026-11-13)

- Started clean at eeeb4ba4. Scope excludes IK, procedural foot placement, broad cleanup and gameplay retuning.
- Cast projectiles snapshot launch speed/lifetime/hit radius; preview disposal cannot strand them. Real Play Mode regression verifies two simultaneous hit/miss projectiles survive draft changes/destruction, deliver exactly one reward and clean up.
- Studio and session reject Play Mode saves when any restart-only module changed, before mutation. Nested profile validation remaps a proposed draft graph temporarily, supporting added slots and rejecting removed referenced slots. Save validates all entries first, groups Undo and restores memory and exact file bytes on failure.
- Edit Mode hardening-p1: **32/32 passed**, exit 0 (includes injected persistence-failure rollback, child removal/addition and actual Save/Undo). Play Mode hardening-p1: **23/23 passed**, exit 0, including active production graph remaining valid after rejected save.
- Initial launch was blocked by running Editors; user closed them before validation. No second Editor was launched. Next: P2 resource/preset/preview reliability and animation state recovery.

### Studio/resource reliability

- Capacity changes preserve absolute Air Power, clamp downward, publish capacity notifications and reconcile lockout. Restoring capacity never refunds energy. Ordinary unchanged-capacity behavior is preserved.
- Presets discover null profile slots, validate temporary complete compositions before committing, reject ambiguous/incompatible bindings, support grouped Undo and restore originals on rejection. Duplication validates drafts, refuses existing output assets and cleans only newly created output on failure.
- Preview validates on Undo/Redo and polls external draft edits while active. Restart-only controls are read-only during Play; session Save independently enforces the restriction. Scope foldout shows effective user-multiplied sensitivity and excluded encounter death-reward values; hand-trail scene overrides are available with standard Undo in Edit Mode. Dead Cast ring controls are hidden in the Studio, serialized fields retained.
- hardening-p2 Edit Mode **32/32 passed**. Initial Play Mode **21/23**: Undo fixture shared a previous record group, then its failed teardown contaminated the collision fixture. Isolated complete-object Undo snapshot; hardening-p2-undo Play Mode **23/23 passed**, including real resource clamp/restoration notifications and immediate invalid-Undo preview shutdown. No gameplay asset changes.

### Ability presentation recovery and measured hardening verification

- Added authoritative Sling presentation phase and direct animation-only recovery of Sling charge/delay/travel/impact, Cast charge and Dash. Graph recreation/service rebinding never publishes gameplay events or spends resources; stale sustained groups are cleared on recovery, while transient actions are not replayed. Existing compatible clips and production-only fallback remain.
- hardening-animation first compile failed for missing test animation assembly references; fixed explicitly. hardening-animation-refs Play Mode **24/24 passed**. Performance harness first compile failed from Unity namespace shadowing; fixed with global qualification. Both failed logs retained, with no false passing XML.
- hardening-final-compile and hardening-integrated Edit Mode **32/32 passed** each. Expanded configuration checks cover coherent slot reorder, incompatible reference changes, independent nested profile duplication, null-slot preset assignment, Undo and rejected-preset rollback. Persistent Save rejects temporary/scene object references.
- hardening-integrated and hardening-release Play Mode **25/25 passed** each. Added actual motor-speed response/restoration under preview, capacity notification/revert behavior, invalid Undo and automatic shutdown after external draft mutation, multiple projectiles after preview disposal and sustained Cast/Dash recovery. Final recovery reconciliation rerun is recorded below.
- Rendered hardening-capped, hardening-uncapped and hardening-hotspots: **1/1 passed each**. At 1280x720 DX11, median frame 6.4399 ms capped at 166 versus 5.8349 ms uncapped; GPU duration unavailable. Native allocation counter calibration passed. Target/water/projectile/resource batch results and scope limitations are in PerformanceFindings.md. No algorithm optimization or shipping-FPS improvement claimed.
- Remaining manual checks and explicit deferred boundaries: HardeningReport.md. No IK/procedural foot placement changes, asset deletion, scene/prefab changes or numerical retuning.

- hardening-recovery-final Play Mode **25/25 passed**, exit 0. Windows hardening-20261113 **Succeeded**, 0 errors, 24 unchanged warning subjects, 30.3081 s, 1,212,118,854 bytes. Both exact-candidate headless and DX11 startup survived 15 s, initialized and logged no matched errors. Harness terminates only its launched process; this is not graceful-shutdown/gameplay acceptance.
- Rendered startup aggregate CPU 10.546875 s, peak working set 987,512,832 bytes, ending private memory 2,592,919,552 bytes; includes startup/idle. The only post-build source change expands test-only capacity/depletion assertions; player code is unchanged.

- Final hardening-capacity-final Play Mode **25/25 passed**, exit 0, including exactly-once depletion recovery after capacity reduction and no refill on restoration. Final Edit Mode remains hardening-integrated **32/32 passed**. Final serialized contract/whitespace checks passed. No scene, prefab, authored profile or retained GUID changed from eeeb4ba4.
- Continuation: perform the focused manual checklist in HardeningReport.md; preserve current gameplay defaults. Deferred work is authored content, target-player GPU/long-run/stress profiling, hardware/visual/audible acceptance and optional reviewed cleanup. No P1 hardening defect remains known in the tested scope. Working implementation is not declared production-ready solely from automated tests.

### Progression fixture usability and real input correction (2026-11-13)

- Resumed the user-requested fixture/journal correction from clean checkpoint 5761575b on feature/progression-framework; preserved framework architecture and the accepted playground. User closed Unity before guarded validation; no concurrent Editor was opened.
- Fixed camera-ray self/volume obstruction and Update-versus-camera-LateUpdate targeting; retained occlusion, channel, distance and prerequisite checks. Added authoritative rejection diagnostics, binding-derived prompts, keyboard/gamepad selection/tracking/category/scroll/back controls, readable journal panes and nested cursor ownership shared with the existing pause controller.
- Added isolated colored/labeled stations, visible race arches/directions, collapsible authoritative field guide, visible fixture pause/rebinding panel, guarded reload/reset and cinematic interrupt tools. Five engineering station anchors were spread out; all original IDs, component references, physics values, race gates and interaction ranges remain. No production gameplay serialized assets changed.
- fixture-release-edit: 48/48 Edit Mode passed, exit 0. fixture-release-play: 31/31 Play Mode passed, exit 0 (final source compiled), including real station input, dynamic binding propagation, wall/range/unlock rejection, gamepad journal controls, nested pause, exactly-one subscription on re-enable, real motor race, independent turn-ins, real Timeline completion/skip/interruption and service reload.
- fixture-rendered-final: 1/1 passed, exit 0. Actual 1280x720, 1600x900, 1920x1080 screenshots plus long text/20 extra temporary entries inspected. Earlier screenshots exposed overlapping world labels; smaller proximity-limited signs and fixture spacing were corrected. Initial rendered cleanup loop failed and its exact test process was stopped; bounded cleanup succeeded on later runs.
- Existing serialized contract gate and new baseline-5761575b fixture gate passed: all 108 original blocks retained; 249 final scene blocks; no non-fixture serialized asset changes. The fixture loaded-reference audit also passed. Generated YAML keeps Unity's blank-value spacing; source/docs whitespace is checked independently.
- Read Documentation/ProgressionFixtureUsability.md for findings, exact failure history, numbered acceptance and remaining manual checks. No hardware/mouse ergonomics, final cinematic quality, final localization or production-readiness claim. Existing saves/stable IDs preserved; reset tests use temporary storage and prove normal-save isolation.

- Final navigation/lifecycle regression: `fixture-release-play` **31/31 passed**, exit 0. Final Windows fixture `progression-usability-fixture-20261113` **Succeeded**, 0 errors, 8 warnings, 18.441648 seconds, 113,801,939 bytes. Warnings are three existing FindFirstObjectByType deprecations (AirChimeTrial, PlayerWindFeedback, AutumnPostProcessController), two Core debug shader stripping messages and three retained optional FEEL resource missing-script warnings. None originates in the corrected progression UI code; unrelated source/vendor cleanup was not performed.
- Exact Windows fixture rendered startup survived 15 seconds, initialized and had no matched runtime errors. This is startup-only evidence, not mouse/gameplay/audio acceptance. Executable: `Builds/progression-usability-fixture-20261113/Windrunner.exe`. The main gameplay executable was not rebuilt for this targeted fixture correction.

- Post-packaging final Edit Mode: `fixture-validation-final` **48/48 passed**, exit 0; final source/docs whitespace and both serialized gates passed.

### Main menu and player sessions, 17 November 2026

Feature/main-menu branches from progression checkpoint 9e8f97c4. Local checkpoint 49cd4689 adds versioned, recoverable playthrough slots on IProgressionStore. Checkpoint 272c450f adds the main menu, scene-scoped production world copy, shared pause/settings/slot interfaces, gallery projection, player mixer and tests. All 57 Edit Mode and 34 Play Mode tests passed. The separate rendered test passed 1/1 across three resolutions. Source contracts and loaded references passed. The two-scene Windows build windrunner-mainmenu-rc1 succeeded with 0 errors and 24 warnings and survived a 15-second rendered startup. MainMenu.md records setup, save locations, restoration policy, warning categories and manual acceptance.

### Zone 01, 17 November 2026

Checkpoint `5bc01b71` adds the editable basin, production player, Waykeeper, regional Sling hunt, timed delivery, two Timeline milestones and version-compatible world routing on `feature/world-zone01`. The final suites passed 60/60 Edit Mode, 35/35 Play Mode and 1/1 rendered arrival. The serialized contract gate returned zero failures. Windows candidate `basin-candidate` built with 0 errors and 24 baseline warning headers and passed its 15-second rendered startup check. [Zone authoring and acceptance](Zone01.md) covers sculpting, progression configuration, manual testing and evidence. The accepted playground, progression fixture and separate Movement Lab branch were preserved.

### Terrain Studio, 17 November 2026

Branch feature/terrain-studio starts at validated zone checkpoint 98ee51d7. Checkpoints b9f822eb and 61e389fd add the Editor tool, independent working-data and paint history, spline roads, render-only carriage tracks, automatic updates, paint protection, diagnostics and production packaging verification. No pre-existing scene, terrain, prefab, package or gameplay asset was changed.

Final validation: 71/71 Edit Mode, 35/35 Play Mode, 1/1 separate rendered comparison, zero serialized-contract failures. Full Zone 01 paint took 580.3 ms; median 20 × 20-cell rebuild took 8.0 ms. The normal production Windows build succeeded with 21 warnings; the isolated painted basin succeeded with 8 warnings. Both had zero errors and passed 15-second rendered startup checks. [Terrain Studio](TerrainStudio.md) contains the authoring workflow, measurements, evidence scope and outstanding manual acceptance.

### Terrain Studio reliability, 17 November 2026

Implementation checkpoint `3ebcf329` hardened the terrain authoring Editor from clean checkpoint `c24c719a`. Broken active roads and incomplete paint history block generated writes. The setup validator checks road and tile bindings, wheel details, shared-edge heights and uncaptured paint. Multi-tile road rebuilds preview their scope and roll back together on failure. The Editor reuses unchanged spline samples. All scenarios used disposable scenes or TerrainData. The production scene, original basin, presets and gameplay assets match the checkpoint.

Passed 75/75 Edit Mode, 35/35 Play Mode, 1/1 rendered terrain and 1/1 dense editing workload. Serialized contracts returned zero failures. Both Windows candidates built with zero errors and passed rendered startup. The median 16-road sculpt changed from 182.9 to 149.0 ms. Long-session memory growth, visual quality and traversal feel remain for follow-up. See [Terrain Studio](TerrainStudio.md) for the workflow and four manual checks, and TestResults.json for evidence.

### Experimental movement gym, 17 November 2026

Feature branch feature/movement-lab starts at validated progression checkpoint 9e8f97c4. Checkpoint 9fe70b61 introduced the modular gym, direction-preserving wind influences and equipped Overdrive using the production motor and AirPower. The final continuation adds the dedicated gym composition, authored extreme relay course, collision/ability overlap probes and profiler evidence. No existing serialized assets, input templates, character tuning, progression definitions or shipping scene settings were changed.

Full gym-final Edit Mode 54/54 and Play Mode 32/32 passed with exit 0. Rendered gym-final-rendered passed 1/1, including production input, camera and Sling on the actual extreme section. Final straight runs at 30/60/120 simulated FPS peaked at 169.76 m/s and ended 399.45 m along the approach to the 400 m barrier. The automated extreme run reached 265.08 m from spawn and rose 26.13 m. Manual clearance, camera comfort, glancing collisions and hardware feel remain open. Both source contract and loaded gym reference checks passed. Windows movement-gym-20261117 succeeded with 0 errors and 11 warnings. Its rendered startup survived 15 seconds with no matched errors. See MovementLab.md for controls, authoring, measured limits, warning groups and exact validation scope.

### Movement Gym redesign after manual testing

Checkpoint 7df1372c implements the feature/movement-lab redesign from b0511e5e. The saved ten-station gym now uses direct rebindable keys, separate dry/continuous/impulse tracks, independent wind presets, a developer spectator and station-specific geometry. Long combined traversal finished with production Dash, jump and Sling and no Overdrive. The extended Extreme route also reached a grounded finish after 520.72 m from spawn. See MovementLab.md for the manual guide, measured wind curves, Extreme attempts and remaining human acceptance. The final Windows gym build succeeded with 0 errors and 28 warnings. Full regression runs passed 55/55 Edit Mode and 32/32 Play Mode; the separate three-resolution rendered HUD run passed 1/1. The Windows rendered player completed its 15-second startup check.

### Unified development candidate

On codex/unified-development, checkpoint `2954a3d7` fixed world-preserving slot copy/overwrite and cross-template input persistence. Merge checkpoint `c3fab8d6` brought in all four Movement Lab commits while keeping the gym independently launched. The combined project passed 82 standard Edit Mode and 38 standard Play Mode tests, all ten additional rendered/profiling cases and the separate uncapped repeat. All five Windows targets built with zero errors and passed individual rendered startup checks. See [Unified development candidate](UnifiedDevelopmentCandidate.md) for the build and warning matrix, conflict resolutions and manual acceptance.

### Dagger equipment development candidate

Feature checkpoint `915b2984` extends unified baseline `cc31b179` with the Dagger Arsenal, Training Daggers and Farseer's Second Wind. The two production session worlds now use explicit player, rig, resource and catalog references. The gym retains the old speed experiment solely as an injected Editor test fixture.

Unity 6000.6.2f1 passed 84/84 standard Edit Mode and 39/39 standard Play Mode tests. The separate rendered equipment flow passed 1/1. Tests exercised the title-to-Zone 01 flow, the rendered portrait changing on selection, both hand attachments, AirPower restoration, input blocking, fractional slowdown, device removal/reconnection, cooldown preservation, missing definitions and independent playthroughs. A teardown-frame input-service access and a render-target creation attempt on the graphics-null backend were found and corrected during validation. The serialization gate checked 65 source contracts with zero failures. The two world scenes reproduce the unified source after removing the new component and its wiring.

The Windows production Development build completed with zero errors and 38 warnings. The warning headlines and their frequencies match the unified Development build. Its 15-second rendered startup completed without matched runtime errors. Manual acceptance remains open for blade alignment in motion, controller ergonomics, HUD readability and the appearance of the placeholder burst. Use the [authoring and acceptance guide](DaggerArsenal.md) and [candidate evidence](DaggerArsenalResults.json).

### Second Wind overflow reserve

Checkpoint `bc230e82` reworks Farseer's Daggers on `feature/dagger-equipment`. The Air Node and Sling Node return streams now deliver one-shot rewards through AirPower. The equipped pair stores only the excess in its playthrough record. Successful activation empties the bank into the main meter and discards surplus. Existing cooldown-only saves initialize empty. Training Daggers retain their original behavior.

Unity 6000.6.2f1 passed 86/86 Edit Mode and 39/39 Play Mode cases. The separate rendered flow passed 1/1, including a pixel check after moving the interaction prompt above the meter area. A preceding Editor launch exited before producing results. The successful retry results are recorded in [Second Wind reserve validation](SecondWindReserveResults.json). The source-contract gate reported zero failures across 65 checks. The Windows development candidate built with 0 errors and 38 warnings matching the previous dagger build's warning headlines and frequencies. Its 15-second rendered startup reported no matched errors. See [Dagger Arsenal](DaggerArsenal.md) for the manual traversal and HUD acceptance steps.

### Unified dagger integration

The local `codex/dagger-integration` branch fast-forwarded from unified `cc31b179` to dagger `f7f9552d`. Checkpoint `a3191ffc` fixes a reproduced stale same-slot handoff during a late return and retains the selected portrait models on equip. Checkpoint `81dbef4a` adds disposable slot-cycle, live tuning, cinematic/input, Dash and rendered lifecycle regressions. Unity passed 137 distinct cases and the serialized gate reported zero failures. Both Windows Development targets built and passed rendered startup. See the [integration report and manual checklist](DaggerIntegrationCandidate.md) and [test evidence](DaggerIntegrationResults.json) for warning counts, measured costs and outstanding human acceptance.

### Reward persistence and interrupted overwrites

Checkpoint `cf22d5bf` reduces reserve transaction allocations and fixes a reproduced overwrite that could replace the only valid recovery copy. Immediate durability remains in effect. Unity passed 91/91 Edit Mode, 41/41 Play Mode and 3/3 selected rendered cases. The Windows player still shows a storage-bound hitch on four overflow deliveries. The [reward persistence report](RewardPersistence.md) records paired timings, shutdown and checksum checks, the Windows build and remaining manual acceptance.

### Same-frame reward persistence

Checkpoint `78c95b37` batches only positive traversal reserve collections and keeps critical progression and activation debits immediately durable. On the matched rendered Windows player, four fresh-slot returns used one publication and a 10.83 ms median affected frame (control 27.98 ms). Isolated fresh-slot frames remained slower in both run orders. All 152 distinct Unity cases passed, as did 65 serialized source checks, both Windows Development builds, three forced-termination recovery cases and the graceful-quit snapshot check. See the [batching report and manual acceptance](RewardBatching.md) and [paired measurements](RewardBatchingResults.json).

## Acceptance follow-up from 9485f03b

Fixed Cast and Sling indicators overlaying blocking menus, matched the reserve meter to the procedural AirPower HUD, identified independent saves in the slot list, and added an Editor-only traversal acceptance lane on the production StartingWorld player. The expanded expiry/retry and save-copy tests use disposable playthroughs. Unity 6000.6.2f1 passed 95/95 Edit Mode and 46/46 Play Mode regressions, plus both focused rendered HUD and save-list runs. All 67 serialized source contracts passed. Both Windows Development candidates built with zero errors and passed 15-second rendered startup (session 38 warnings, gym 25). See [Acceptance follow-up](AcceptanceFollowup.md) for evidence, warning comparison and the remaining manual checklist.

## Dagger Pack animation candidate

Feature checkpoint `9e3b20b0` on `codex/dagger-pack-animation` extends integrated baseline `3feecb35`. The installed character now uses 39 pack clips in 41 production slots, with portable Humanoid locomotion, masked ability gestures, interruption recovery and an isolated Editor preview. The [integration guide and acceptance checklist](DaggerAnimationIntegration.md) includes replacement instructions and exact validation evidence. The [578-clip inventory](DaggerClipInventory.csv) records source paths, Humanoid channels, root motion, arm motion, assignment and timing. Edit Mode passed 97/97, Play Mode 47/47 and rendered reruns 5/5. The serialized gate passed 67 source contracts. The Windows Development candidate built with zero errors and 21 warnings and passed a 15-second rendered startup. Visual acceptance remains open on the installed Avatar for foot contact, hand alignment, transitions and style.

## Dagger animation recording candidate

Follow-up to 88236803 on codex/dagger-pack-animation. The production profile uses gait-specific cadence and directional fallbacks through turns. Both daggers use hand-relative forward grips. The development recorder reads the bound input actions and evaluated portable graph. The isolated traversal lane has heading guides for repeatable captures. Unity 6000.6.2f1 passed 98/98 Edit Mode and 47/47 Play Mode cases, rendered input and Arsenal tests, 67 serialized contracts, and the Windows Development Build (24 warnings, zero errors). The Windows player initialized and survived a 15-second rendered startup. See the [recording procedure, captures and validation evidence](DaggerAnimationIntegration.md#recording-the-run-turn-and-grip-review). Running, turning and dagger appearance remain open for manual video review.

## Context-sensitive Cast and locomotion audition

Follow-up to 2968e027 on codex/dagger-pack-animation. Production uses neutral idle and matched neutral run loops, starts and stops. A single Air Cast release can crossfade between standing full-body, moving upper-body and dedicated aerial poses while retaining normalized phase. The isolated clip browser supports project Humanoid clips, A/B, masks, named draft slots and alternate profile authoring. Shift+F5 starts the lane ledge drill. The [current mappings, comparison guide and verification](DaggerAnimationIntegration.md#current-context-sensitive-candidate) include all three rendered captures. Unity passed 100/100 Edit Mode and 48/48 Play Mode, 67 serialized contracts, two rendered case reruns, the Windows Development Build (zero errors, 21 warnings) and a 15-second rendered startup. Manual animation acceptance remains open.

## Animation Authoring Studio V2

Implemented from verified checkpoint `6cb9f475` on `codex/dagger-pack-animation`. The [artist guide, architecture audit and measured evidence](AnimationStudioV2.md) cover contextual assignments, native and custom mask composition, preview, safe draft lane testing and explicit profile saves. Existing scenes, prefabs, imported clips and production profile asset files have no serialized changes. Six new script GUIDs were checked for uniqueness.

| Executed on Unity 6000.6.2f1 | Result | Evidence under Logs/ProductionMigration |
| --- | --- | --- |
| Full rendered Edit Mode regression suite | 107/107, zero skips | studio-v2-candidate-EditMode.xml |
| Full Play Mode regression suite, including disposable draft lane reload | 50/50, zero skips | studio-v2-candidate-PlayMode.xml |
| Saved disposable profile read back across an actual Editor restart | 1/1 in the second process | studio-v2-validation-EditMode.xml and studio-v2-restart-EditMode.xml |
| Rendered real-input ledge Cast through three contexts | 1/1, one projectile release | studio-v2-context-PlayMode.xml |
| Serialized contract script against 7bfdfe5e | 67 checked, zero failures | Tools/verify_serialized_contracts.py |
| Main-menu Windows Development build | Succeeded, zero errors, 21 warnings, 19.81 s | studio-v2-candidate-build.json |
| Rendered Windows startup | Initialized and survived 15 s, zero matched errors | studio-v2-candidate-rendered-player.json |

The Windows executable is `Builds/studio-v2-candidate/Windrunner.exe`. An earlier compilation build also reported three obsolete object searches in AirChimeTrial, PlayerWindFeedback and AutumnPostProcessController. The final incremental build still reported mesh and shader warnings. Gameplay captures came from the rendered Editor. Manual review remains open for clip selection, throw recovery, feet, finger curls and blade grips with both dagger pairs.

## Playback timing, curves and reverse — 2026-11-18

Implemented on codex/dagger-pack-animation from the clean artist checkpoint 2fa990e0 following 4674bfce. The [timing audit and authoring guide](AnimationPlayback.md) and [57-assignment/context measurements](AnimationTimingAudit.csv) describe the installed acceleration, independent source-time clocks, reverse, curve presets, original/saved/draft comparisons, temporary lane integration and limits. Artist clip assignments and weighted body edits are preserved. The two serialized asset fingerprints were brought forward to the verified 2fa990e0 baseline.

Unity 6000.6.2f1 final validation passed **125/125 Edit Mode** and **51/51 Play Mode**, zero skips. The persisted reverse curve/ground speed check passed **1/1** in each of two separate Editor processes. Rendered reverse-curve Cast passed **1/1**, preserving one projectile through context changes. Actual Humanoid source pose, zero-speed reverse, bounded holds, mixed-context deadlines, original-speed restoration and same-source independent slots execute in the regression suites. The 10,000-sample clock-only allocation probe measured zero managed bytes on the calling thread.

All **67 serialized contracts** passed. The 42 source animation files and their metadata hashes match the captured baseline. Both authored profiles have the same task-start content; their 44 total GUID references resolve. Four new script GUIDs are unique. The Windows Development build succeeded with **0 errors / 24 warnings**, then passed a **15-second rendered startup** with no matched errors. Logs use the playback-final, playback-persist-write/read, playback-rendered and playback-candidate labels.

Whole-clip reverse is implemented. Signed source-progress curves are explicitly unsupported because zero crossings form source-time hold barriers. Finite Hold and Release is available through entry hold seconds. New held/slow one-shots have a configurable 10-second default safety limit; gameplay-owned loops retain their lifecycle cancellation. Artistic speed, reverse poses, source-range recovery, foot sliding and dagger grips remain manual acceptance items. The current production graph has no separately authored swim, melee or flourish action slots.


## Adaptive locomotion cadence — 2026-11-18

Implemented from clean local checkpoint `8e2e12bd` on codex/dagger-pack-animation. The [authoring and calibration guide](AdaptiveLocomotion.md) records the timing audit, physical displacement observation, per-assignment adaptive response/clamps/smoothing, explicit source-speed contributions, compatible phase groups, preview speed slider, manual contact markers and diagnostics. Existing profiles retain adaptive disabled until the designer opts in. Profile serialization, draft isolation and the production graph remain the integration boundaries.

Unity 6000.6.2f1 passed **136/136 full Edit Mode** and **54/54 full Play Mode** cases with zero skips. The final diagnostic changes passed a **3/3 rendered Play Mode** rerun. Adaptive profile serialization passed **1/1** in each of two separate Editor processes, followed by disposable fixture cleanup. The suites cover collision-resolved observation, production session idle recovery while requested motor velocity remains high, eight-way phase continuity and clamp rejection, action-clock parity across all authored actions, reverse/source curves, Studio comparisons and real-input Cast with one projectile.

All **67 serialized contracts** pass. The existing bridge retirement exemption received a reviewed source-hash update after confirming identical serialized fields and retirement lists. All 42 audited animation sources and their 42 metadata hashes match the preceding evidence. Two new script GUIDs are unique. Existing authored asset and ProjectSettings files have no task diff.

The Windows Development candidate at `Builds/adaptive-candidate/Windrunner.exe` built with **0 errors / 24 warnings** in **26.89 seconds**. Warning subjects match the preceding playback candidate. Rendered Windows startup initialized and survived **15 seconds** with zero matched errors. Evidence labels are adaptive-candidate, adaptive-final, adaptive-persist-write/read and adaptive-serialized-contracts. The full Play suite preceded final diagnostic refinements; the targeted final rerun and full final Edit suite cover those refinements.

Manual acceptance remains open for natural per-clip reference speeds, foot contact/phase compatibility, foot sliding, high-speed response and transitions. Compatible groups use forward constant-source-speed cycles and bounded shared cadence; independent group 0 supports existing reverse/source curves. Group membership and the default 6 m/s reference require author calibration. No automatic foot-contact accuracy or solved-foot-sliding claim is made.


## High-speed leg freeze correction — 2026-11-18

Continued from clean artist checkpoint `788c4400` after `d56e0df1`, preserving the forward-run speed edit. The [diagnosis, rendered before/after evidence and manual follow-up](HighSpeedLegFix.md) reproduce the AirDash leg attenuation at 7.5 and 15 m/s. A native Humanoid layer after the custom weighted Cast stage changed final legs despite zero leg mask influence. Subsequent layers now remain in the existing transform-weighted composition. Authored masks, weights, source clocks and gameplay lifetime are retained. Upper-arm local-transform blending can differ slightly from the previous native blend and remains a visual review item.

At 15 m/s left-diagonal travel, right-thigh excursion improved from **19.810° to 105.502°**. Corrected Dash hips/thighs/shins/feet match the authored inactive-action graph at **0.000° recorded precision** across the 30-case sustained matrix. The regression runs nine seconds per case and verifies source-clock progression, leg motion, zero unintended lower-body contribution, action isolation, restoration and cancellation. The new bridge context menu isolates action pose weights only during Editor/development execution.

Unity 6000.6.2f1 passed **137/137 full Edit Mode** and **55/55 full Play Mode**, zero skips. The final diagnostic/isolation/export refinements passed a **1/1 rendered Edit Mode** rerun with 330 joint measurements. Actual input, movement, feedback and animation verified four seconds of manual Dash followed by recovery, three seconds of reward-latched Dash and final recovery. It measured **15 m/s** and **96.688°** thigh excursion. The original fixture attempt exhausted its generic higher drain; the passing case copies installed tuning into disposable settings.

All **67 serialized contracts** pass. The artist's 788c4400 ground-profile content and the bridge's unchanged serialized-field set were verified before advancing their audit hashes. Two existing preservation tests now compare against the actual author baseline. All 42 animation source and 42 metadata hashes match prior evidence. Authored asset, scene, prefab, mask and ProjectSettings files have no task diff.

`Builds/stride-candidate/Windrunner.exe` built with **0 errors / 24 warnings** in **27.54 seconds**. Warning subjects match the prior adaptive candidate. Rendered Windows startup survived **15 seconds** with zero matched errors. Full evidence labels are stride-final, stride-final-evidence, stride-dash-production, stride-serialized-contracts and stride-candidate. Manual follow-up remains for the user's recorded scenario with normal camera/materials, upper-body appearance, both dagger pairs and natural foot contact.


## Terrain Prototype Transfer — 2026-11-18

Implemented on clean `11bb927b` (Forest assets), preserving that author checkpoint on `codex/dagger-pack-animation`. Read the three original copier files in Fejkboxarn/TD-Production at clean `35bb713bc5530eff70e70230257e804c0f614f2b`. [Usage and safety boundaries](TerrainPrototypeTransfer.md). One Editor-only window under Tools > Windrunner provides explicit Terrain fields, category selection, append/deduplication, mandatory preview on a disposable native clone, stale-preview checks, separate/editable data validation and Undo/Redo. Replacement is unavailable to protect existing paint indices. Only the chosen TerrainData is marked dirty; no global save or scene change occurs.

Unity 6000.6.2f1 compiled and passed **142/142 full rendered Edit Mode tests**, zero failures/skips (`prototype-transfer-final`). Five new cases cover tree/detail semantic deduplication, clone settings, source and target mutation, category isolation, shared-data/collider/reference guards, single-use preview, painted heights/holes/tree instances/detail maps, exact alphamap preservation across a four-to-six layer/control-texture boundary, Undo/Redo and save/reimport. The Zone 01 case uses StudioSetup.Attach on the actual CentralBasin asset to create a disposable editable working copy. It verifies original asset bytes, Studio paint history, surface/road profiles and rebuild count remain unchanged. Zero detail resolution is retained.

Initial `prototype-transfer-1` reported 18/20: an inherited rendered fixture was invoked without graphics, and the preservation checker incorrectly queried zero-resolution detail maps. Both were corrected. `prototype-transfer-2` failed 3/3 in fixture setup because Unity rejects additive creation beside an untitled scene; the fixture now follows the project's safe scene lifecycle. `prototype-transfer-3` passed 3/3 before the additional channel-boundary and target-staleness cases, followed by the passing final full suite. No failed run is counted as passing.

All **67 serialized contracts** passed (`prototype-transfer-serialized.json`). Three new script GUIDs are unique. No existing scene, prefab, TerrainData, TerrainLayer, profile, runtime source, assembly definition, package or ProjectSettings changes. Play Mode and Windows builds were not rerun for this Editor-only addition; no runtime/build result is claimed. Manual window interaction and painted-asset visual inspection on a disposable copy remain open.


## Terrain transfer port to world blockout — 2026-11-18

Verified clean source branch `codex/dagger-pack-animation` at `bbc9af04` and existing target `feature/zone01-world-blockout` at `e5d1fbf0`. Cherry-picked only `bbc9af04` with `-x`, producing `9d77bd72`. Ten relevant files transferred: two Editor implementations and their metadata, the transfer tests and metadata, the usage guide, and the TerrainStudio/Progress/TestResults documentation updates. No conflicts, dependency imports or compatibility code changes. Existing Terrain Studio dependencies match. The intervening Forest assets commit was not imported.

On **feature/zone01-world-blockout**, Unity 6000.6.2f1 compiled and passed **142/142 full rendered Edit Mode tests**, zero failures/skips (`blockout-transfer-final`). All five transfer cases passed. `ZoneAuthoringTests.EditableBasinSupportsClearingAndQuestComposition` opened the actual Zone 01 scene additively, invoked its setup validator and checked TerrainData, spawn and height configuration; it closed without saving. The transfer fixture independently exercised a disposable Studio editable copy. All **67 serialized contracts** passed (`blockout-transfer-serialized.json`). Transfer implementation, tests and script GUIDs match the source commit exactly.

Compared with the target baseline, all pre-existing Assets files, scenes, prefabs, TerrainData, painted data, roads, quests, animation, player code, ProjectSettings and Packages are unchanged. The source branch still points to `bbc9af04`; no push or merge occurred. Manual palette/rendering acceptance remains open; this port makes no new Play Mode or Windows-build claim.

An ignored 39,927,091-byte Built-in Renderer Fantasy Forest Content.unitypackage remained on disk across the branch switch, causing Unity to regenerate unrelated folder metadata. After validation and Editor shutdown, that archive and its metadata were preserved under `Logs/ProductionMigration/blockout-preserved-forest-archive/`, with a verified SHA-256 manifest. No archive was deleted or imported, and these ignored local files are not part of the port commit.


## Forest asset transfer to world blockout — 2026-11-18

Continued on clean `feature/zone01-world-blockout` at `c5707d33`. Selectively restored 859 production-package files from `codex/dagger-pack-animation`/`bbc9af04` (forest commit `11bb927b`) without a merge. The [transfer inventory, usage, provenance and limitations](ForestAssetTransfer.md) identify 170 prefabs, 96 models, 48 standalone materials (61 material assets including imported subassets), 73 textures, 23 TerrainLayers, three URP shaders and supporting scripts. Omitted 78 demo/post-processing/baked scene files. Original paths/GUIDs preserved; all vendor text/metadata compare exactly with source, including restored original particle keywords that URP's importer normalized. The ignored Built-in Renderer archive remains intact in its preserved Logs location.

Unity 6000.6.2f1 compiled and passed **145/145 full rendered Edit Mode tests**, zero failures/skips (`forest-import-final`). Forest coverage validates 170 prefabs/214 renderers/235 mesh filters, 61 material assets, every TerrainLayer, rendered Birch/Bush/Rock/Grass pixel checks, and a real tree/instanced grass/all-23-layer append to a disposable Zone 01 editable copy. Exact paint, Studio state, deduplication and Undo checks passed. The existing Zone 01 scene-open/validator test passed without saving. All **67 serialized contracts** passed (`forest-import-serialized`). No shader/compiler/import errors matched the final log. No Windows build or new Play Mode run is claimed.

The larger layer transfer exposed a confirmed Editor-only compatibility defect: native control-texture allocation callbacks marked Studio nativeDirty despite unchanged paint. The transfer now uses the existing TerrainPainter Writing guard within a try/finally scope for its verified prototype write and rollback. Existing heights, maps, placements, road/override rules and Studio configuration remain unchanged. Original vendor content is not modified to mask missing dependencies.

Validation explicitly retains and asserts documented vendor exceptions: two seasonal tree missing collider GUIDs, six rock prefabs with empty MeshCollider slots, Bush 2's unresolved Avatar, three old importer material-remap GUIDs, and an optional Amplify shader-function helper whose editor dependency is absent. Rendering references/shaders otherwise passed. These original collision/authoring gaps are not declared fixed or production-ready. Source and alternate archive do not contain the missing GUID assets. See the report before selecting affected variants.

Initial `forest-import-first` stopped at a test-only obsolete SerializedProperty API; corrected to Unity 6.6's entity-ID API. `second` passed 1/3 and exposed the Studio callback defect plus an intentionally empty disabled-particle-trail slot. `third`, `fourth`, and `fifth` passed 2/3 while the original vendor-reference exception inventory was completed. The final tests explicitly assert those known exceptions and reject additions; they do not mislabel the original defects as repaired.

169 staged LFS payloads were verified against both local LFS object hashes and actual working files; source `git lfs fsck --objects` passed. Scoped mixed-case model/TGA and large-PNG LFS attributes preserve repository conventions without changing other packages. Duplicate forest GUID count is zero. Existing authored Assets, ProjectSettings and Packages have no task changes; only the two Editor-tool files change outside the new package/tests. Vendor-inherited whitespace is preserved, and project-owned diff checks pass. No push or merge; animation source branch remains at `bbc9af04`. Manual lighting/LOD/wind and collision review remain open.


## Zone 01 manual world-building preparation — 2026-11-18

Continued from clean `ef495740` on feature/zone01-world-blockout. [Hierarchy, route coordinates and manual guide](Zone01WorldBuilding.md). Retained WorldRoot and every existing object path/parent because selection shortcuts, player internals and scene references depend on the installed organization. Added identity environment/structures/terrain-authoring/traversal groups and eight linked production AirNode instances in 2/3/3 routes. The reusable ZoneAirNode prefab was extracted from the existing StartingWorld Air Node 01 scene template; no standalone production prefab existed. StartingWorld and all gameplay rules/settings remain unchanged. No scenery was scattered.

Preparation verified **464 original transforms** and **242 original component configurations** before saving. The file-level audit preserved all **571 original serialized record IDs**, with only four existing Transform child lists extended and 60 new records. Incidental serializer field ordering/default output was restored; no original component body changed. CentralBasin bytes, ownership, layers, prototype lists, painted vegetation, terrain textures, profiles and source assets remain unchanged. Existing scene has no StudioTile/StudioRoad binding; empty reserved groups do not attach, reparent or bake Studio content. Original NPC, region, three Sling enemies, retrieval, cinematics, spawn and session paths remain intact.

Eight nodes are 3.5 m above sampled terrain, with below-35-m intra-route spacing and checked unobstructed approaches. Two lie near the start, three rise gently along the western hillside, and three cross the open north clearing. **AirNode is the production Cast target type; it is not AirSlingNode.** Sling uses the existing three quest-bound creatures; no hybrid nodes or extra enemy encounters/reward entitlements were introduced. New node rewards/cooldowns/feedback and source visual configuration are unchanged.

Unity 6000.6.2f1 compilation passed. Full rendered Edit Mode: **146/146 passed**, zero skips (`zone-worldbuilding-edit`). Full rendered Play Mode: **56/56 passed**, zero skips (`zone-worldbuilding-play`). The new Play test opens actual Zone 01 with the production player, verifies unchanged arrival and no selected save slot, acquires each of the eight nodes from repeatable approaches using production targeting, confirms the three original Sling targets remain and captures `zone-worldbuilding-gameplay.png`. Existing quest, retrieval, resource/Second Wind, save/session, ability, water, input and lifecycle regressions pass. This is automated target acquisition, not manual route acceptance or a claim that every new node has been individually Cast-hit in engine.

All **67 serialized contracts** pass (`zone-worldbuilding-serialized`), and five new asset/script GUIDs are unique. New scene/prefab checks validate node count, grouping, prefab links, ground/LOS clearance, ascending ground and original quest objects. First preparation attempt safely rejected the template's parent Transform as an external dependency before any scene/asset write; corrected only that parent-reference exemption, and the second preparation succeeded. Four incidental vendor particle keyword normalizations from Unity were restored exactly after tests. No runtime gameplay source, forest content, terrain/road data, animation, settings or packages changed.

Manual acceptance remains: natural approach/camera comfort, ordinary/perfect Cast releases and reward feel on the actual routes, Dash chaining, and combining the Cast nodes with existing northern Sling creatures. Existing gizmos are reused. No new Windows build was requested or executed. Local checkpoint only; no push, merge or animation-branch changes.


## Environment Authoring Studio — 2026-11-18

Isolated branch `codex/environment-authoring-studio` from world-building `5b743597`; abandoned generation remains absent. Added Editor-only GUID catalog/import callbacks, approved source registry, virtualized library/native previews, persistent metadata/collections, explicit prefab placement with Undo, read-only diagnostics and safe prototype preparation using existing TerrainPrototypeTransfer transactions. Terrain Studio remains the painting/road/override authority. No production world or source-package changes. Full rendered Edit Mode **155/155**, serialized audit zero failures; 3,558 original-file SHA-256 comparisons unchanged. See EnvironmentAuthoringStudio.md and EnvironmentAuthoringEvidence.json for exact test scope, benchmark, failed-run resolutions and remaining manual UI acceptance. No push/merge; no new Windows build. Desktop control requires explicit user permission going forward.

## Environment Authoring Studio integrated into world building — 2026-11-18

Cherry-picked only `f7f600a0` onto `feature/zone01-world-blockout` baseline `5b743597`, producing `326b8c6e`, without conflicts or compatibility changes. Destination compilation/full rendered Edit Mode **155/155**, serialized checks zero failures; 3,558 original files unchanged. Highlands preserved untracked/in place. User declined desktop control, so mouse-driven checks remain manual and were not attempted. See EnvironmentAuthoringIntegration.md and EnvironmentAuthoringIntegration.json for exact files, evidence and limitations. No push/merge, production world edit or new build.


## Wind Relay and Dynamic Pursuit — 2026-11-19

Implemented in isolated `codex/quest-relay-pursuit`, worktree `Logs/QuestRelayPursuitWorktree`, from world-building `5db46de2`. New reusable relay graphs/timers/retries and ground/air/hybrid pursuit routes, swept capture, near-miss reactions, real Cast/Sling/Interact adapters and existing progression transactions. No second quest/save authority or schema change. Completed objectives persist; mid-attempt state restarts on load. Added isolated draft/preview Studio, scene handles/gizmos, four production-player demo lanes and practical authoring guide. Production Zone 01, existing content/settings, player/ability rules and other branches are unchanged; no push/merge or desktop control.

Final compilation/full functional Edit Mode **175/175**, full functional Play Mode **65/65**, serialized contracts **67 / zero failures**, asset GUID audit **165 references / zero missing or duplicated new GUIDs / zero missing metas**. Windows Development build succeeded with **0 errors, 24 existing warnings**; graphics-enabled 15-second startup succeeded with no reported errors. Cold shader build emitted 39 warnings; warm-cache reduction is not a warning fix. A completed-quest target visibility defect was reproduced **0/1**, fixed and verified **1/1**, then included in the full suite. Real production-input near miss/reversal/capture and continuous Hybrid ascent/landing passed and produced camera evidence.

See [implementation/results](RelayPursuit.md), [authoring/manual acceptance](RelayPursuitAuthoring.md) and [exact evidence](RelayPursuitEvidence.json). Editor-only arrows/sequential connection drawing received a full Edit Mode rerun. A final demo-text UTF-8 correction received another 4/4 demo Play Mode pass and a fresh verified Windows build; no gameplay behavior changed. Manual authoring usability, chase fairness/readability, authored target presentation, moving-target Sling and target-hardware performance acceptance remain open. No further automated gate is outstanding for this checkpoint.


## Production Zone 01 relay and pursuit integration — 2026-11-19

Normal checkout `D:/Fork/Windrunner`, `feature/zone01-world-blockout`, baseline `5db46de2`. Selectively cherry-picked source `f54d6894` as recoverable pre-scene checkpoint `6fd8d01b`; no unrelated branch merge. [Placement, authoring and manual guide](ZoneActivityIntegration.md); [exact evidence](ZoneActivityIntegrationEvidence.json). Added actual sequential Cast relays, independent ground/air pursuit routes and retry stations under existing Traversal, with the existing Waykeeper NPC, Journal and progression/save transactions. User explicitly approved Placeholder Rank 3/4 and corresponding placeholder chapters/cinematics; original two quests, ranks and rewards retained. No invented new permanent rewards. Mid-attempt reload restarts the attempt; completed objectives and chapter progression remain durable. Wayfinder is absent on this branch; current-objective/turn-in anchors are exposed without importing the cinematic UI branch.

Executed Unity 6000.6.2f1 compilation; full rendered functional Edit Mode **179/179**, full rendered functional Play Mode **66/66**, zero failures/skips. Tests include existing rank-1/rank-2 save compatibility, all four NPC quest acceptances/turn-ins, real Cast relay activation/expiry/retry, input-owner pause, real movement near-miss reversal/ground capture, airborne real Cast capture, correct capture-method rejection, mid-relay/mid-pursuit reload and completed restoration/idempotency. All **67 serialized contracts** passed; **158 GUID references** resolved, no missing metas or duplicate new GUIDs. New scene validator also passes. Windows Development build (`zone-activities-candidate`, normal Main Menu/Zone01/StartingWorld) succeeded with **0 errors, 24 existing warnings**; graphics-enabled 15-second startup passed with no reported errors. Startup evidence is not a gameplay performance benchmark.

All 631 original scene records preserved; 81 new records. Only original Traversal/cinematic child lists, Journal area list and PlayableDirector binding list extend. Installation compared 494 original transforms and 280 non-Journal/director components. Final original-record field audit passed. All 24 protected existing world files, including TerrainData, remain byte-identical; original terrain/paint/roads/overrides/vegetation and environment packs untouched. Unity incidental vendor particle keyword normalization and test fixture/ProjectSettings line-ending output were restored.

Failed runs are retained and explained in evidence: initial installer validation rejected duplicate ID/collider assumptions before scene save; test Cast was undercharged; near-miss setup initially approached during countdown; airborne placeholder solid collider genuinely blocked its own targeting ray and is now a trigger with regression coverage; initial Edit Mode scene-test teardown failed on empty scene setup and contaminated a later terrain test, fixed before full passing rerun. Rendered camera images in `Logs/ZoneActivities` show the actual Zone01 objects and player. Manual route navigation, chase fairness, aim/camera readability and placeholder presentation acceptance remain open. Source/performance worktrees untouched; no push, main merge, desktop control or terrain regeneration.



## Cinematic UI redesign — 2026-11-18

Dedicated `codex/cinematic-ui` from clean world-building baseline `5b743597`. Original world branch and animation branch remain untouched. [UI inventory, original direction, customization and capture index](CinematicUI.md). Shared authored theme plus reusable focus, page motion and generated atmosphere extend the existing uGUI frontend; no new gameplay service or UI framework. Main/Pause/Settings/Save/Load/confirmation pages share the layout; Arsenal uses the actual posed production character with separate choice/portrait/detail columns. Journal retains progression leases/actions and gains three reading columns. Existing runtime meter leases receive the palette without changing shader assets, charge timing or resource values.

Volume controls are real sliders using existing preferences and mixer routing. Nested pages remember selection; destructive confirmations always start on Cancel. Disabled choices remain unselectable. Keyboard/gamepad prompts read current bindings. Page exit disables UI interaction immediately while gameplay ownership returns through the existing host. Reduced motion and 100/110/120% session-menu scaling use presentation-only preferences. Journal's existing page-scroll controls cover both reading panes. No quest/save schema, world asset, terrain, road, animation or equipment-rule change.

Final source passed **57/57 full rendered Play Mode** (`ui-release-play`) and **146/146 full rendered Edit Mode** (`ui-release-edit`). All **67 serialized contracts** pass and seven new metadata GUIDs are unique. Exact evidence is in CinematicUI.md and TestResults.json. Final resolution capture passed with 30 screenshots at 720p, 900p, 1080p, 1440p and ultrawide (title/settings across all five, complex screens also at 720p). A missing CanvasRenderer, initial white color tween, unnecessary optional-sound AudioSource, confirmation focus retention and ultrawide title clipping were corrected during the pass. These earlier attempts are retained in local logs, not counted as final passing evidence.

Manual gates remain art direction/contrast and motion quality, physical controller use, high-speed targeting readability and final character/font/sound assets. Existing female placeholder rig and posed-snapshot preview are intentionally preserved; no final male model or animation is invented. Optional UI sounds remain unassigned. Journal/HUD do not inherit the session-menu text-scale preference. Gallery keeps its existing locked/content-dependent behavior. No AAA-quality or manual-acceptance sign-off is inferred from automated tests.

Windows Development candidate `cinematic-ui-candidate` succeeded with **0 errors / 24 warnings** in **32.86 seconds**; rendered startup survived **15 seconds**, zero matched errors. Warning origins are unchanged mesh import settings, three existing deprecated source lookups, Core debug stripping, optional FEEL resources and vendor shaders. Final Edit Mode rerun passed 146/146; final serialized rerun passed 67/67 (`ui-release-serialized`). Four incidental forest-particle keyword removals from URP importing were restored exactly after Editor shutdown. Only UI implementation/theme/tests/documentation are checkpointed; no push or merge.


## Neutral working-title presentation - 2026-11-18

Continued from clean `d4a78df0` on `codex/cinematic-ui`. Removed the invented subtitle/tagline and repeated secondary-menu title; replaced the quit explanation with neutral functional copy. Extended the existing UI theme asset with temporary display title, empty optional subtitle/tagline, optional Sprite logo, optional texture background and generated-atmosphere toggle. Optional rows collapse; secondary menu headings move up into the previously branded area. Main/Pause/Settings/Save/Load/Journal/Arsenal/HUD/loading paths audited. Legitimate authored quest/item/ability text and all internal names/identifiers remain unchanged. See CinematicUI.md for customization and exact validation below.

Validation: Unity 6000.6.2f1 compilation; 4/4 cinematic/presentation Play Mode checks (including the new configuration regression and 30-screen capture), 1/1 production mouse/gamepad/rebinding check, 146/146 full Edit Mode, 67/67 serialized contracts. Evidence labels: ui-identity, ui-identity-input, ui-identity-edit, ui-identity-serialized. Windows Development build ui-identity-candidate succeeded in 26.01 seconds with 0 errors and 24 warnings, with the same warning subjects as the prior candidate (shader variant details differ). Full Play Mode was not rerun for this scoped follow-up. Existing authored scene/content assets and all GUIDs remain unchanged.

Rendered Windows startup survived 15 seconds with zero matched errors (ui-identity-candidate-rendered-player.json). This is startup evidence, not manual visual acceptance.


## Permanent center crosshair removed (2026-11-18)

On `codex/cinematic-ui`, starting from clean `fcc43a3b`, removed the unconditional IMGUI `GUI.Label` drawing `+` in `ProgressionJournal.DrawHud`. This was the actual permanent center-screen marker; there was no dedicated prefab, Canvas element, UI Toolkit control, serialized crosshair setting or spawned reticle object to delete. The same draw path served grounded/airborne movement and abilities. Removing it at the source leaves no initialization or save/reload path that can recreate it.

`PlayerInteractionController.Probe` continues raycasting from the camera position along its forward vector with identical reach, layers, occlusion and target selection. Only its empty-target instruction changed to avoid mentioning the removed marker. The development progression fixture's instruction was similarly corrected. No other gameplay-mode dependency on a visible center marker was found.

AirTargetChargeUI/AirSlingTargetChargeUI, world-space target geometry/highlighting, charge/perfect-release feedback, target acquisition, movement, Dash, camera, input and development input/animation/target overlays are untouched. No shared HUD, journal, OnGUI callback or debug component was disabled. All existing assets, scene wiring, GUIDs and serialized fields remain unchanged. Scope is two instruction strings and one removed draw call; no replacement presentation infrastructure.

Validation evidence is recorded in TestResults.json under permanent_crosshair_removal. Source inspection establishes state-independent removal; automated movement/ability/menu/save/reload regressions verify integration, and the rendered gameplay HUD is inspected separately. This is not a claim of manual gameplay acceptance of every ability pose or camera angle. No new Windows build is required or claimed for this presentation-only follow-up.

Executed validation: Unity 6000.6.2f1 compiled; full rendered Play Mode 58/58, full rendered Edit Mode 146/146, rendered menu/HUD capture 1/1, all with zero failures/skips. Labels: no-crosshair-play, no-crosshair-edit, no-crosshair-render. Serialized contracts 67/67. The after capture (Logs/ProductionMigration/no-crosshair-after.png) shows no center + while the separate world-space target ring and both resource meters remain. Before capture: no-crosshair-before.png. Four incidental vendor material importer keyword edits restored after validation. No authored asset, GUID, prefab or scene changes; no push or merge.


## Development 0.5.0 - placeholder warning and objective Wayfinder (2026-11-18)

Continued on codex/cinematic-ui from 0a820fd2. Explicit isPlaceholder metadata now drives a lifecycle-bound red X/CUTSCENES ARE NOT FINAL warning. Existing Journal/service tracked objectives drive explicit Zone 01 area/turn-in bindings, carried-item destination changes, distance and bounded edge guidance. Main/Pause Settings > Interface persists the optional Wayfinder (default ON). No save schema, quest rule, Timeline track, terrain, road, movement, input or animation change. Pre-existing Windows Store defaults preserved alongside bundleVersion 0.5.0.

Validated: Unity compilation; full Edit Mode 155/155; full rendered Play Mode 58/58; serialized contracts 67/67; Windows Development r2 build 0 errors/24 existing warning subjects; four actual player runs/40 inspected captures at 720p, 1080p, 1440p and ultrawide. Visible-player evidence corrected an arrow matrix/pivot issue and nearby-label overlap that state tests did not detect. All prior build files remain unchanged. See Wayfinder050.md and TestResults.json for exact evidence, final executable, authoring, failed intermediate attempts and manual gates. Existing ultrawide meter clipping, 720p skip-hint overlap and native temporary-allocation notices are explicitly recorded; no unrelated HUD rewrite or manual gameplay sign-off. No push or merge.


## Floating Wayfinder presentation (2026-11-18)

From clean 0d6b08a4 on codex/cinematic-ui, removed only the objective Wayfinder black rectangle. Thin individual glyph outlines preserve contrast; icon, label, distance, arrow rotation, spacing, projection, scaling, state selection and visibility gates are unchanged. No scene/prefab/terrain/material/GUID edits or crosshair restoration.

Unity 6000.6.2f1 compiled; focused Edit Mode 9/9, production quest lifecycle plus contrast Play Mode 2/2, final corrected forest capture rerun 1/1, serialized contracts 67/67. Final four rendered 1080p captures were inspected in Logs/ProductionMigration/floating-wayfinder-639306046506960854. The forest is an explicitly disposable installed-spruce fixture under temporary dark lighting; the first asynchronous cyan shader preview was excluded and recaptured synchronously. No authored scene or asset was saved. See TestResults.json/floating_wayfinder_presentation. Full suites and Windows build were not rerun for this drawing-only change; previous builds remain unchanged. No push or merge.


## Cinematic UI and four-quest Wayfinder integration — 2026-11-19

Normal world-building checkout, baseline `3cdafc41`; recovery tag `checkpoint/zone01-before-cinematic-ui-3cdafc41`. Selectively transferred five UI commits through source `3d85030e`, including transparent Wayfinder presentation. Destination commits: `0c8a408b`, `d952e92a`, `fa5406a0`, `02ec52de`, `898b1dfd`. Resolved append-only history/encoding and older two-quest scene/catalog conflicts without replacing the four-quest destination. [Integration/authoring/manual report](CinematicUIIntegration.md), [exact evidence](CinematicUIIntegrationEvidence.json).

Existing Journal remains guidance owner; explicit activity providers bridge relay next-node and live ground/air pursuit anchors without new progression state, searches, movement rules or save authority. Nine authored bindings cover all four quests and NPC returns. Existing approximate search areas retained. All four milestone definitions explicitly classified as placeholders. Shared menu, settings, Arsenal, Journal, HUD, configurable temporary identity and permanent-crosshair removal integrated.

Unity 6000.6.2f1 compilation; full rendered Edit Mode **189/189**, full rendered Play Mode **68/68**, no failures/skips. Serialized contracts **67**, zero failures; **180** referenced GUIDs resolved, no duplicate transferred GUIDs or missing metadata. Four-quest test covers settings/menu suppression, relay transitions/retry, moving ground target/reversal, airborne height changes and real Cast capture, NPC turn-ins, placeholders, partial/completed reloads and Application.version **0.5.0**. Original suites retain old-save, input, equipment, recovery and quest regression coverage. Captured and inspected 15 integrated UI/quest screenshots plus four contrast/offscreen images. One intermediate capture test missed a moving target; corrected test interception position only, then passed. No gameplay balance changes.

Windows Development candidate `Builds/Windrunner_0_5_0_Zone01_Cinematic_Integration/Windrunner.exe` succeeded, **0 errors / 24 existing warnings**, version0.5.0, normal MainMenu/Zone01/StartingWorld scenes. Graphics-enabled 15-second startup passed without reported errors. Editor captures and startup smoke are not manual gameplay or performance acceptance. Earlier builds remain untouched.

All712 existing Zone01 scene records retained; only the Journal gains76 anchor lines. Catalog changes only four placeholder flags. All39 other tracked world files, including TerrainData, activity profiles/routes and timelines, are byte-identical. Environment assets, placement, paint, roads and overrides unchanged. Restored four incidental vendor particle keyword normalizations, fixture empty-array serialization and line-ending-only settings output after validation. No desktop control, push, main merge or unrelated branch imports. Manual camera/controller/encounter acceptance remains; inherited 720p skip-hint overlap and ultrawide AirPower clipping remain documented.

## Manual terrain brush library — 2026-11-19

Isolated branch `codex/terrain-brush-library` from verified world-blockout `b7e7f1a8`; no merges or production world edits. Added a linked Terrain Studio Sculpt/Paint workspace, 10 original mathematical R16 sculpt fields, nine grayscale paint masks, eight starting presets, per-user favorites, draft settings and custom preset saving. Explicit Preview/Apply, stale-data checks, editable working-copy ownership, shared-data rejection, Undo/Redo and existing manual-paint protection. No automatic paint/road regeneration or layer reordering. Source textures/vendor packages unchanged.

A separate disposable demonstration owns its source/working terrain, surface profile, camera/light and three existing Raygeas layers. Actual Scene and Game camera renders were captured and inspected under `Logs/TerrainBrushLibrary`. Full Edit Mode 197/197 passed; final terrain-only compilation/regression 42/42 passed after missing-asset UI guards; serialized contracts 67 passed. Eight new tests include protected painting, source/working separation, Undo/Redo, stale preview rejection, shared-prefab ownership, R16 precision, preset independence and saved-demo reopening. The initial unsaved-scene fixture failure was corrected before the successful demonstration run. See [usage and limitations](TerrainBrushLibrary.md) and [exact validation record](TerrainBrushValidation.json).

All41 tracked production world files remain byte-identical to the baseline, including Zone01/TerrainData, roads, paint and quest content. Existing runtime systems are unchanged. Manual mouse/keyboard ergonomics and artistic acceptance remain open; command-line checks do not substitute for designer acceptance. Explicit whole-project ownership validation still costs several seconds despite reducing repeated dependency traversal. No Play Mode/build rerun for this Editor-only task; no push, merge or autonomous Zone01 generation.

## Terrain Brush Library integrated into world branch — 2026-11-19

Destination `feature/zone01-world-blockout` was clean at latest `b7e7f1a8`. Self-contained source `f063f4bb` cherry-picked with provenance as `41ceee44`, no conflicts; no unrelated branches imported. Original 10 sculpt fields, nine paint masks, eight presets, implementation, demo, dependencies and GUIDs preserved exactly. [Integration and delay investigation](TerrainBrushIntegration.md); exact destination evidence in `TerrainBrushValidation.json/world_branch_integration`.

Unity6000.6.2f1 compilation and destination full Edit Mode **200/200**, no failures/skips; serialized contracts **67** passed. Added paint save/reimport, indirect ownership changes between Preview/Apply, environment prefab placement/Undo on sculpted terrain, and timing coverage. Existing terrain, roads, protection, prototype transfer and Environment Authoring Studio suites pass. All41 production world hashes and all TriForge/Raygeas assets unchanged; incidental import/test changes restored. Source branch remains f063f4bb.

Native ownership query measured approximately5.0–5.4seconds versus under0.2ms local validation. An experimental direct-dependency traversal failed exact importer-dependency equivalence and was discarded; no cache or safety weakening shipped, and no speedup claimed. Intermediate failed experiments/fixture assertions are recorded, followed by the passing full suite. Manual mouse ergonomics remain unverified; command-line only. No Play Mode/build rerun for Editor-only integration, no push or main merge.


## Local Suntemple URP repair — 2026-11-19

World-building baseline `ddc888ee`. Preserved original import and pre-existing PPv2/Terrain Tools configuration. Created GUID-distinct compatibility variants from the installed embedded vendor URP package; repaired materials, terrain references, missing authoring records, scene-local post-processing, isolated demo input, ocean lifecycle and standalone decal generation. Production Zone01 and global rendering/gameplay configuration remain unchanged.

Full Edit Mode **209/209 passed**, zero failures/skips (355.5258233 seconds); focused Suntemple **6/6 passed**; serialized contracts **67 passed**, zero failures. Windows Development build **0 errors / 64 warnings**. Six inspected D3D11 standalone captures completed with **zero logged errors**. Final preservation audit: **3,751 hashes passed**, including all 3,710 baseline import/config files and all 41 protected production world files. No full Play Mode suite or performance certification claimed.

Original underwater screen effect remains unsupported in URP; missing fountain/grass/mask content uses explicit documented fallbacks. Interactive camera and artistic acceptance remain manual. Open **Tools > Windrunner > Suntemple > Open Repaired DemoMap**. See [repair and limitations](SuntempleURPRepair.md), [validation](SuntempleValidation.json) and [variant mapping](SuntempleVariantMapping.json). Failed intermediate attempts are documented. No desktop control, download, push or merge.


## TriForge shader / GPU Resident Drawer repair — 2026-11-20

On `feature/zone01-world-blockout` from clean user checkpoint `1b164547`. Reproduced the Two Layer Blend `_TopTexture0_ST` BatchDrawCommand error. Added project-owned Two Layer Blend and Tree Bark variants declaring their three orphaned triplanar transform vectors per shader; retained original default values, all shader pass programs and all ten identical CBUFFER layouts. Explicit shader-GUID-only migration of 82 + 26 materials preserves material GUIDs, textures and tuned properties. Original vendor shaders retained. No production scene, world, gameplay or rendering-setting changes; the user's four pre-existing settings changes are recorded in the content ledger.

Unity6000.6.2f1 full Edit Mode **212/212 passed** (483.6839199 seconds), followed by the added saved-material-link integration test **1/1 passed**. Full suite includes 42 rendered shader/keyword groups and 54 original-off/corrected-off/corrected-on captures over 18 LODs of five production asset prefabs. Actual GPU Resident Drawer state asserted. Zero final BatchDrawCommand/C#/shader compilation errors; no magenta pixels. Maximum normalized mean RGB difference approximately1.89e-9. Representative screenshots inspected. Serialized contracts **67 passed**; preservation audit **5,129 files**, zero unexpected differences, all47 production world files unchanged. Restored inspected incidental particle keyword and fixture edits after Unity exited.

[Report, migration scope and limitations](TriForgeShaderCompatibility.md), [exact evidence](TriForgeShaderValidation.json), [material GUID/hash mapping](TriForgeMaterialMigration.json). No other incompatible shader found among the 11 tested TriForge families; future authored keyword combinations and other platforms remain outside coverage. No Windows build, Play Mode suite or performance claim for this shader-only fix. Manual normal-scene lighting/camera acceptance remains. Command-line only; no push or merge.

## Developer God Mode, flight and Scene View travel — 2026-11-20

On `feature/zone01-world-blockout` from `4d79d646`, preserving the user's existing dirty world-building checkout. Added an Editor-only God Mode & Travel window, independent reversible AirPower/Second Wind overrides, production-player collision/noclip flight through the existing displacement owner, one-shot Scene View spawn/teleport, safety checks and a hideable developer HUD. Movement Gym's separate detached-camera mode remains unchanged. No health system exists on the current production player, so invulnerability is explicitly N/A rather than simulated. No normal movement tuning, ability timing, authored scene/profile or save schema changes.

Developer state is restricted to direct Scene Play/in-memory progression; loaded slots refuse overrides, developer sessions cannot Save Copy/New Game into production slots, and scene/component lifecycle restores overrides. New host components are non-saveable and hidden from the Add Component menu; player builds exclude the tool.

Validation: initial compilation exit 0; new Edit Mode rules 3/3; graphics-enabled gameplay regression 29/29; final expanded travel Play Mode 4/4 (real disposable slot load and pending-spawn rejection included). Full graphics-enabled Edit Mode 210/213 passed: three existing validators assume exactly one root; the unchanged user-authored Zone01 already has 21. Scene serialized-reference checks pass. Source contract gate 67 passed. All 1,759 initially modified/untracked user files remain byte-identical. Final focused Edit Mode **15/15 passed**. Windows Development build **Succeeded, 0 errors / 77 warnings**, 1667.2251161 seconds, 2,881,692,631 bytes; includes Main Menu, Zone01 and StartingWorld. Built Assembly-CSharp.dll excludes developer host/flight classes, motor delegate and resource override setters. Warnings: 35 compiler/analyzer messages from unchanged scripts, 39 shader messages, 2 mesh import messages and 1 optional FEEL resource warning. Full details and source hashes: [validation record](DeveloperTravelValidation.json).

The first extended headless Play run crashed in the existing ZoneNodePlacement camera-render test and produced no result; the targeted graphics-enabled rerun passed. A headless full Edit run was stopped and restarted with graphics enabled; only its disposable ForestImportTest leftover was removed. Inspected particle keyword and progression fixture normalization were restored, never the user's initial changes. [Usage, limitations and existing validator failures](DeveloperTravel.md). Manual Scene View/window ergonomics and animation/camera feel remain unverified; command-line validation only. No push or merge.


## Regional TriForge foliage wind and colour — 2026-11-20

On `feature/zone01-world-blockout` from clean `faff45e4`. Added opt-in project-owned regional Bark/Branch/Grass shaders, one bounded eight-volume evaluator above the existing global controller, box/sphere authoring handles, independent override groups, smooth spatial blending, integrated animation/gust clocks, six editable presets, temporary Play Mode profile drafts, explicit shared-material prefab copying and a disposable Terrain/prefab demonstration. No production Zone01 population or material migration; no gameplay wind coupling. Imported assets and original shaders remain intact.

Final graphics-enabled Edit Mode **17/17 passed**, Play Mode profile lifecycle **1/1 passed**, including original TriForge shader/LOD regression and production scene/prefab reference audit. Actual drawer-disabled/enabled captures cover placed foliage, Terrain mesh trees and instanced mesh details; supported variants are SRP Batcher compatible. Original static fallback RGB difference zero; sustained regional movement and disabled/moved-volume restoration validated. Windows Development demonstration build **Succeeded, 0 errors / 53 reported warnings**, 15.2315276 seconds, 403,053,946 bytes. D3D11 standalone exit0 and explicit camera capture visually inspected; no logged runtime/BatchDrawCommand errors. New foliage runtime compiler warnings resolved; remaining notices include unchanged vendor shader pow expressions and existing project/package code.

Final preservation audit: **9,421 files byte-identical**, including world, imported environment packs and configuration. Restored the two Unity build-generated probe-volume registration entries; performance package cleaned its generated Resources files. No new GUID collisions or missing metas. The historical 5P contract gate checks67 source contracts but still reports62 pre-existing content-ledger mismatches from the user's starting checkpoint; no existing source/asset was changed to silence them. Two copied leaf materials retain known unused vendor _BaseMap/_MainTex stale entries, documented separately from real shader texture references.

Representative CPU submission (240 Terrain trees, 3,096 painted details, nine prefabs, 90 samples/mode): original median/p95 **0.9866/1.1759 ms**; regional0 **0.9150/1.0554**; regional3 **0.9608/1.2965**; regional8 **1.0083/1.2671**. These are main-thread Publish+Camera.Render measurements, not GPU or full frame timing; the allocation API failed calibration, so no zero-allocation claim.

First build exposed invalid wind-uniform injection into non-wind motion-vector passes despite Unity reporting Succeeded; corrected generator, added pass guard and required zero build errors. Hidden swapchain capture was black; replaced only the development capture with explicit offscreen rendering. Evidence and intermediate failures: [FoliageValidation.json](FoliageValidation.json). [Authoring/audit/limitations](FoliageRegions.md). Built-in billboards, separate billboard shader families and other vendors remain global-only; source motion-vector deformation limitations remain. Manual handle ergonomics/art direction, LOD transitions and target-hardware GPU/frame timing are outstanding. No desktop control, push or merge.


## Five production Zone01 foliage regions — 2026-11-21

Preserved the user's initial scene/preset work in **2bfbf638**, following system checkpoint d391ba9f. Integrated exactly five independently configurable regions into the existing WorldRoot/Environment hierarchy. Preserved the original global fallback and user preset. Migrated 72 tree / 37 detail prototype slots in place using 104 shared project-owned prefab variants and 55 material variants, including nested prototype-child mapping. All 70 existing trees are regional-capable; supported detail layers retain 392,302 density units. No scene-placed renderer required replacement. Imported source assets remain unchanged.

Disposable replacement/reload and production reload checks passed with identical heights, paint, holes, tree-instance data, all detail-density maps, TerrainLayers and prototype counts. Scene block comparison permits only the wind group/reused volume/evaluator reparenting; no existing blocks deleted. Static GUID/meta/protected-world audit passed. Backups, exact mappings and proof hashes are retained.

Graphics-enabled Edit Mode **19/19 passed**, Play Mode **2/2 passed** (two production scene loads, toggles, fallback and cleanup). Seven real-asset locations plus isolated motion pairs captured; GPU Resident Drawer initialized, regional shaders SRP-compatible, no shader errors or magenta failures. Windows Development build **Succeeded, 0 errors / 52 warnings**, 2854.9959922 seconds, 2,395,592,320 bytes. D3D11 player exit0, drawer created, actual painted highland capture inspected, no logged runtime exceptions/BatchDrawCommand errors. Build/standalone retain shader notices; notably the standalone warns PaniniProjection was stripped/unsupported and postprocessing passes will not execute. This is not full postprocessing or artistic acceptance.

Final main-thread submission median/p95: global 1.9496/2.1276 ms, five regions 2.0226/2.2167 ms (60 samples, 10 warmups, same highland view). No GPU-duration or allocation claim. Coastal Breeze is explicitly provisional near existing water. Unsupported static debris/mushrooms and separate billboard/other-vendor shaders retain original behaviour. Manual handle ergonomics, art direction, LOD/temporal quality and target-hardware timing remain. No desktop control, push or merge.

See [integration/usage](Zone01FoliageIntegration.md), [executed evidence](Zone01FoliageValidation.json), and [exact mappings/content hashes](Zone01FoliageMigration.json). Existing historical 5P content-ledger failures are not claimed resolved. Only build-generated URP registrations were restored; terrain geometry, painting, placements, roads, quests and gameplay source were preserved.


## Native regional URP atmosphere in Zone01 — 2026-11-21

Preserved the user's seven incoming wind/scene/material edits in **f7b4a63d**. Added five native trigger-box Volumes and five independent local profiles under WorldRoot/Environment/EnvironmentVolumes, plus a project-owned neutral global fallback assigned as an override to the existing Global Volume instance. Imported Glacier profile remains intact. Regional grading uses only colour adjustments, white balance and restrained bloom, with broad 90–130m blends. Existing ACES is inherited; vignette, DoF, blur, chromatic aberration and distortion remain off. Fog, sky, lighting, pipeline/renderer settings and five foliage wind regions are unchanged.

Gameplay camera already supported the Default-layer camera-position volumes; it is unchanged. Added native URP data to the existing separate cinematic camera so both presentation paths use the profiles, preserving transforms, projection and ownership code. Real cinematic lease/recovery and two reloads passed. No new runtime atmosphere manager or custom profile editor. The optional development capture attaches only with an explicit command-line flag.

Final **Edit Mode 4/4**, **Play Mode 3/3**, Windows Development **Succeeded / 0 errors / 62 warnings** (29.3266095sec, 2,395,629,732bytes). D3D11 standalone exit0, drawer active, regional/fallback/off image assertions pass; outside local regions is pixel-identical to fallback. Native sampling covers 7.5/15/40/80m/s and camera lead/lag/cliff offsets; rendered standalone camera sweeps cover7.5/40/80m/s. All five Editor regional views, neighboring transition views and standalone samples inspected. No runtime exceptions/BatchDrawCommand errors. The initial batch tests required explicit render initialization before CreateStack; final reruns passed.

Preservation gate: only Environment child list, Global Volume prefab profile/priority overrides and cinematic component list changed among existing scene blocks; 23 blocks added, none removed. TerrainData/paint/vegetation, wind profiles, roads/quests/traversal, imported assets, camera movement and UI are unchanged relative to the authored baseline. Restored build-generated URP registrations. No desktop control, push or merge.

Correction to the earlier foliage report's conservative Panini interpretation: installed URP skips only the unused Panini pass when stripped; the required postprocessing is proven active in standalone captures. Existing vendor/project warnings remain. Shared native profile assets can persist edits in Play Mode; the guide explains Clone/Undo/reassignment for safe experiments. Manual art approval, native authoring ergonomics, real input-driven ability traversal, cinematic composition and HUD readability remain explicit acceptance items.

[Usage and settings](Zone01LocalVolumes.md), [exact validation and warnings](Zone01LocalVolumesValidation.json). Read-only preservation gate: `python Tools/verify_zone01_volumes.py`.

## Isolated TestingCharacter TCP2 package — 2026-11-21

Created native SG2 URP opaque/cutout/transparent shaders, seven materials, all 16 slot assignments, preserved-model prefab variant, corrected copied texture imports/derived specular maps, standalone preview tooling and dependency-filtered UnityPackage. Final Edit Mode **13/13 passed**; actual clean-project import and URP render passed. 798 source/vendor/user-edited files hash-checked unchanged. The source chin UV/color patch remains visible even with URP Unlit; source model editing is excluded and final art acceptance remains explicit. Production player/animation/world untouched; incoming Zone01 scene/TerrainData edits remain uncommitted. No push/merge or desktop control. See CharacterShaderReport.md and CharacterShaderValidation.json for exact evidence and local artifact paths.

## Bonus Objectives and TestingCharacter retirement — 2026-11-23

Recovery checkpoint `38cef9d9` preserves all four incoming user edits. Cleanup checkpoint `b84502ed` retires the isolated character experiment after read-only TD Production verification; shared TCP2 dependencies remain. TD Production was not changed.

Integrated area-based Bonus Objectives with the existing progression transactions, verified kill/collection/Pursuit facts, durable grant-once unlocks, Journal, HUD and Wayfinder. Added five authoring templates, Scene handles, explicit player/region bindings and two optional Zone01 examples. Existing terrain, roads, vegetation and original scene objects remain unchanged; the audited additions are root/player/Journal wiring plus new bonus objects/catalog entries. No XP economy, numeric reputation or repeatable reward system was invented.

Final focused Edit Mode **48/48** and Play Mode **12/12** passed. Windows Development build succeeded with **0 errors / 73 warnings**; final D3D11 disposable-session evidence exited **0**. Wider runs are **170/171 Edit** and **82/85 Play**, not an all-green acceptance: pre-existing authored-route spacing/count differences and story Cast-credit tests remain. A controlled recovery scene/catalog comparison reproduced the Cast failure. Final targeted runs/build cover subsequent lifecycle/layout refinements; no fresh broad-suite pass is implied. No authored node positions were changed to satisfy old tests.

Manual authoring ergonomics, real-input combat/capture, death/respawn, final visual acceptance and the complete story quest path remain outstanding. No desktop control, push or merge. See [designer guide](BonusObjectives.md), [integration report](BonusObjectivesReport.md) and [exact executed evidence](BonusObjectivesValidation.json). The earlier installed TestingCharacter report is historical and superseded by [retirement evidence](CharacterExperimentRetirement.md).

## Bonus Objective regression cleanup and full validation — 2026-11-23

Continued from `8ec17f85` on `feature/zone01-world-blockout`. Reproduced all four original failures against recovery scene/catalog wiring and the pre-Bonus pursuit gate. Air Node tests imposed obsolete artistic count/order/spacing assumptions. The story Cast fixture fired from roughly ten metres below a moving target and produced a real miss; it was not lost credit after a valid hit. Revised fixtures now assert actual acquisition, one release/projectile/hit, objective credit, four chapter completions, both production bonuses, duplicate rejection and save/load restoration. No gameplay runtime or authored world content changed.

The first unfiltered suite exposed three additional historical volume/terrain assertions. All reproduced before Bonus wiring: authored Summer/Glacier profiles and disabled regions differed from the installer palette, and terrain differed from an old migration snapshot. Tests now separate disposable deterministic blending from authored bindings and compare current terrain through reload. Native shader/import serialization side effects were restored exactly.

Final **all-assembly/all-category Edit Mode 253/253** and **Play Mode 89/89**, zero failures/skips. Windows Development build **Succeeded / 0 errors / 77 warnings**; four reappearing tree-branch shader warning variants are proven present in older foliage builds, with unchanged shader source. Final standalone D3D11 disposable evidence exited **0**; story/bonus Journal, airborne pursuit, shared progress and completion captures inspected. Serialized GUID/local-reference and authored-content preservation audits passed. TestingCharacter cleanup remains intact. No push, merge, desktop control, terrain changes or gameplay features.

[Exact diagnoses and remaining manual acceptance](BonusObjectiveRegressionReport.md), [executed tests/build/warning evidence](BonusObjectiveRegressionValidation.json). Historical failing results in BonusObjectivesValidation.json remain intact; the new report supersedes their outstanding automated gates. Real-input aerial interception, designer ergonomics and final visual acceptance remain manual, not implied by automated success.

## UI artwork authoring � isolated vertical slices (2026-11-25)

Worktree D:/Fork/Windrunner-UIArt, branch codex/ui-art-authoring from1cd9f91e. User world-building edits remain untouched. Theme-owned optional art configuration, shared/state/category fallback, menu background/logo/buttons and Cast/Sling target layers implemented. Compilation/Edit Mode2/2 and real-menu/target Play Mode3/3 passed, including keyboard/controller focus and existing modal/destroy/reacquire/reload coverage. Three-resolution diagnostic captures inspected. No production scene/gameplay changes. This is the first validated stage, not completion: remaining HUD/IMGUI/meter consumers, final artist inventory/annotations and full build/regressions remain. See UIArt/ImplementationProgress.md and UIArt/Validation.json.

## UI artwork handoff complete - 2026-11-25

Isolated codex/ui-art-authoring worktree from 1cd9f91e; original world-building changes preserved. Completed optional theme-owned artwork for menus, Journal, Arsenal, HUD resources, Bonus Objectives, Wayfinder and Cast/Sling/enemy targeting, with shared/state inheritance and original fallbacks. Added explicit PNG import workflow, Inspector safeguards, artist inventory and annotated actual captures. No gameplay or authored world changes.

Full Play Mode 96/96 passed; final presentation patch additionally passed focused Edit Mode 13/13 and Play Mode 7/7. Initial full Edit Mode 252/255: all three environment-test failures recovered after missing output directories and cold shader compilation were resolved, without weakened assertions. Final serialized/GUID preservation passed. Windows build and standalone validation canceled at the user's explicit request; neither is claimed passed. Manual delivered-art and mouse-driven authoring acceptance remain outstanding. See UIArt/ArtistHandoff.md, UIArt/AnnotatedGuide.html and UIArt/Validation.json. No push or merge.

## UI artwork integrated into normal world branch - 2026-11-26

Cherry-picked UI source checkpoints 1121959a/f9bd965b as 6b4abf48/3c4e6a22 on feature/zone01-world-blockout. Preserved eight uncommitted user-authored files byte-for-byte. Destination compilation/Edit Mode 13/13; focused Play Mode 6/7. Four-story UI wrapper blocked at NPC range due to current terrain/player Y=275.79 versus NPC Y=19.10; reproduced with placeholder art, no gameplay assertions weakened or world content changed. Added diagnostic failure context and practical assignment walkthrough. No build/unrelated shader validation, push or merge. See UIArt/WorldBranchIntegration.md and UIArt/IntegrationValidation.json.

## UI artwork terrain test blocker resolved - 2026-11-26

From 0234fa91: reproduced the first NPC interaction failure and established that Terrain.activeTerrain selected a newly added tile outside the NPC/spawn X/Z bounds. The earlier 257 m production-elevation diagnosis was incorrect: actual central-basin ground is Y=18.00403, arrival Y=18.15 and NPC Y=19.10. Test-only positioning now selects the containing terrain and includes its world Y offset; disposable multi-tile coverage rejects absent/ambiguous ground. No gameplay assertions removed or production objects moved. Final UI Edit Mode 13/13 and Play Mode 8/8 passed; all eight user files byte-identical, serialized validation passed. No build, unrelated shader suite, push or merge. See UIArt/TerrainFixtureFix.md and UIArt/TerrainFixtureValidation.json.


## UI Layout Studio - 2026-11-26

From edbf6a84 on feature/zone01-world-blockout: theme-owned optional layout profile, visual draft Studio, anchors/resizing/presets/safe insets, production uGUI and constrained IMGUI bindings, paused temporary gameplay preview. Empty saved profile retains defaults; targeting and Wayfinder untouched. Final focused Edit Mode 23/23, Play Mode 13/13, separate-Editor persistence probe and serialized checks passed. Eight user-authored files byte-identical. Human mouse/controller and final visual acceptance remain pending; no Windows build or unrelated shader sweep. See UILayoutStudio.md and UILayoutValidation.json. No push or merge.

## 2026-11-26 - Native Terrain Color Painting
Implemented native Custom Brushes > Paint Terrain Color with independent persistent half-float maps, reversible URP material activation, five modes, native masks, Undo, tile seams and recursive ownership guards. Disposable demonstration only; nine existing user files preserved byte-for-byte. Final color Edit Mode 11/11; earlier combined terrain regressions 18/18; fresh Editor persistence exit 0; serialized audits passed. Rendered captures inspected. Cold ownership scan 22s and end-stroke save 89ms remain; cached scan 0.461ms, median dab 0.120ms. Human mouse-driven acceptance pending; no full suites or Windows build. See Documentation/TerrainColorPainting.md and TerrainColorValidation.json.

## 2026-11-26 - BK desert regional foliage compatibility
From 910295a1: audited 101 Oasis/Mesa prefabs; prepared 101 linked variants, 83 shared material copies, 276 root-anchor mesh copies and four BK-surface adapters using the existing regional evaluator. Original source files and world changes preserved byte-for-byte. Required source dependency closure is tracked without unrelated imported demos. Final Edit Mode 20/20, Play Mode 3/3, isolated Terrain-path retest 1/1; compilation, rendered GRD on/off and SRP code-0 checks passed. 26 inherited missing color-noise slots retain explicit shader defaults in derived copies; missing authored data documented, not fabricated. Human wind/LOD/preview acceptance and GPU timing remain. See Documentation/BKFoliage/Guide.md and Validation.json. No push or merge.

BK foliage follow-up: integration checkpoint c0ffa08b. Repaired disposable graphics-test cleanup to restore Quality Settings pipeline by asset path after scene unloading; restored the single test-induced uncommitted override change. Final BK Edit Mode 5/5 passed, QualitySettings diff empty; no production rendering setting change committed.

## Thief player replacement

The five playable scene instances use Assets/Thief/Thief.prefab and the supplied Thief - GERG - FINAL Humanoid rig. The matching v3 baked textures from the archive use the project's TCP2 opaque and cutout shaders recovered from f2b1f285. Main roughness is derived from inverse mask alpha. Hood down and full hair are active. For hood up, swap CapeOFF and Hair for CapeON and HairForCape together. Removed the previous model's Magica bindings from these instances. There is no new secondary cloth simulation.

Unity 6000.6.2f1 batch validation opened all five scenes and checked the avatar, both hands, throw origins, seven active skinned renderers and materials. Focused Edit Mode 37/37 (Logs/thiefedit.xml), Play Mode 8/8 (Logs/thiefplayfinal.xml). Inspected idle and running captures. Manual acceptance remains for grip alignment, clothing clipping, camera framing and varied lighting. No full build.

## Thief eyes and appearance

Select Humanoid Character in the scene or open Assets/Thief/Thief.prefab in Prefab Mode. Use Thief Appearance > Outfit. HoodDown is the default. HoodUp pairs the hood with its fitted hair. Unclothed uses the combined head/body with full hair. For Timeline, connect Signal Receiver events to ShowHoodUp(), ShowHoodDown() or ShowUnclothed(). Scripts can save Current before a sequence and call SetOutfit(previous) on completion or interruption. Changes are instance-local and do not write to saves.

After replacing the source model, Tools > Windrunner > Character > Rebake Thief Eyes regenerates both derived meshes from the original rig. The repair copies only the iris islands from the second UV set. Recheck UV layout if the export changes. Original FBX, shaders and scenes unchanged. Inspected Unity close-ups for all three appearances. Focused Edit Mode 3/3 including mesh parity and sustained stride (Logs/thiefEyeEdit.xml), Play Mode 4/4 including 12 live switches, Cast, graph and Arsenal (Logs/thiefSwitch.xml). Manual Timeline sequence and hood clipping acceptance pending.

## Dagger visuals and outfit shortcut

Tools > Windrunner > Character > Select Outfit selects the Thief for Inspector editing. Both equipped pairs now have rounded blue blades, hooked gold hilts and a silver collar. The Arsenal frames the posed meshes and equipment. Unity batch selector check succeeded, idle and portrait renders inspected, 7/7 Edit Mode (Logs/bladeEdit.xml) and 4/4 Play Mode (Logs/thiefSwitch.xml) passed. Verify longer weapons during traversal and cutscenes manually.

### Thief secondary motion
- Thief.prefab uses seven Magica Cloth 2 BoneCloth groups with 31 distinct roots and ten body colliders. Both hair variants share a simulation. The raised and folded hoods follow outfit activation, and the lower cape, waist panels, side strips and boot cuffs run only with clothing. Search for MC in Prefab Mode to tune each group. Camera culling is disabled for these player groups because Animator linkage suppressed simulation during the motion probe.
- HoodHair.asset is a fitted copy for the raised hood, with outer strands tucked in by up to 12 mm. Original FBX, full hair, scenes and gameplay remain unchanged.
- Unity 6000.6.2f1 targeted Edit Mode 8/8 (Logs/clothEdit.xml), Play Mode 7/7 (Logs/clothRegression.xml). The motion test compares settled post-simulation rotations across outfit changes and checks collision registrations. Prefab scan found 189 unique local IDs, no unresolved internal links and no prior IDs or GUIDs lost.
- Inspected rendered sprint and stop samples including raised hood before/after hair adjustment. Check extreme knee lifts for possible waist edge contact, abrupt turns, aerial skills and outfit swaps in live gameplay. Samples cannot guarantee no intersections in every pose.

### Raised hood and regional foliage wind
- Thief.prefab > Thief Foliage Wind samples the current FoliageEnvironment at the character origin after publication. The local Magica sphere extends 1.35 units from a point one unit above the origin. Another Magica character inside it may also receive that sample. Speed Per Strength defaults to 7.5 m/s per foliage unit, capped at 30 m/s. Set it to zero to disconnect. No valid environment disables the sphere. Disabling regional preview uses the global TriForge wind.
- The sample follows regional order, direction, strength, falloff, gust phase, variation and turbulence overrides. Magica supplies cloth-specific flutter. Shader animation speed and color overrides do not change cloth timing. Configure the environment via Tools > Windrunner > Environment > Foliage Wind Volumes.
- MC Raised hood now has 11 mm tip travel and an 11 degree limit with softer restoration and more inertia. All colliders retained. Controlled four-second stationary Highlands sample in Logs/hoodIntegrated.log recorded peak changes from the initial settled pose of 4.76, 4.96, 4.98 and 6.18 degrees for Hood_L, Hood_R, Hood_R.001 and Hood_Back. Reversing crosswind gave 23.24, 23.24, 23.24 and 20.18 degrees between poses. Native simulation turbulence varies between runs.
- Unity 6000.6.2f1 targeted Play Mode 11/11 (Logs/hoodIntegrated.xml). Tested both elevations in each of five volumes using the existing Zone 01 reload fixture. An earlier standalone test boot after the persistent playground input root raised a session configuration error. Reused the isolated Zone 01 lifecycle fixture to avoid that unsupported direct handoff. No session or input code changed. All five centers have full ground weight in the central basin. Manual follow-up covers visibility at gameplay camera distance, face and hair intersections during sprint turns, and zone transitions.
- Targeted Edit Mode 19/19 (Logs/hoodEditFinal.xml), including serialized reload and seven rendered foliage locations. Replaced obsolete tree/detail indices with explicit disposable regional prefabs and selected the central basin instead of an arbitrary terrain tile. Thief prefab has 190 distinct local IDs, no dangling local references and no prior IDs or GUIDs lost. Scene and baking set SHA-256 remained unchanged.

### Per-piece cloth wind tuning
- Open Assets/Thief/Thief.prefab and select its root > Thief Foliage Wind. Wind strength by piece edits the seven native Magica influence fields directly (0–2). Airflow from movement adds speed-dependent headwind before influence. Use the live scene instance for temporary Play Mode tuning and the prefab outside Play Mode for permanent values.
- Raised hood 1.65 / 0.12, folded hood 1.45 / 0.15, lower cape 1.75 / 0.22, hair 1.15 / 0 and boot cuffs 1.2 / 0. Waist and strips remain 1 / 0. No changes to collision or travel limits. Higher force can saturate at existing limits.
- Unity 6000.6.2f1 targeted Edit Mode 12/12 (Logs/pieceEdit.xml), Play Mode 4/4 (Logs/pieceWind4.xml). Root custom editor resolution and serialized Undo tested. Live hood wind zero yielded 0.00 degrees while the cape moved 41.89 degrees under a reversal. Replaced an unreliable one-frame force probe with timed opposing gusts at 60 Hz after a zero waist reading. Waist measured 4.51–4.66 degrees in the timed test. Zone scene and baking set hashes unchanged. Manual Inspector interaction and visual running/clipping acceptance remain.
- Wind strength range now 0–5. Local Magica Cloth 2 WindSettings.cs patch required because the vendor runtime clamped influence to 2. Recheck after package upgrades. No defaults changed. Unity 6000.6.2f1 Edit Mode 1/1 (windFiveEdit.xml), Play Mode 1/1 (windFive.xml), including validation and outfit activation at 5.

## Dual dagger carry and wind casting

- Added per-slot carry preference, hand and chest sockets, Arsenal preview, rebindable Z / D-pad Up and temporary offensive Sling draw. CastRelease uses Buff segments and a torso emission point while retaining the gameplay trajectory. See [DaggerCarry.md](DaggerCarry.md) for tuning and acceptance.
- Unity 6000.6.2f1 targeted Edit Mode 43/43 (Logs/sheathEdit3.xml) and Play Mode 33/33 (Logs/sheathPlayFinal.xml) with no skipped cases. Reviewed disposable lane renders under Logs/weapon-*.png. Both user-edited Zone 01 files matched their recorded hashes after validation.
- Windows Development build succeeded in 76.59 seconds with 0 errors and 59 warnings (Logs/ProductionMigration/DaggerCarryDev-build.json). Warnings include mesh flags for the Shadow_Dagger particle mesh, missing FEEL MM_6D_Shake script, deprecated APIs and shader diagnostics. Standalone playthrough and full suites not run.
- No matching shoulder-reach animation was available. Transfer is immediate until clips are assigned. Manual pose, finger and cloth clearance review remains.

## Reference-based dagger and Air Cast gestures

- Replaced the instant manual handoff and Buff placeholders with five Thief Humanoid clips. Reference beats were keyframed from sheath.mkv and both shooting.mkv views. No change to ability or weapon logic. See DaggerCarry.md.
- Unity 6000.6.2f1 targeted Edit Mode 43/43 (Logs/refEdit2.xml) and Play Mode 33/33 (Logs/refPlayFinal.xml). Production left/right grip distances at sheathe transfer were 0.011/0.031 m. Tested draw after the post-launch flip, airborne release and the Studio override. Local previews in Logs/Thief-carry.gif and Logs/Thief-shot.gif use disposable lane captures from WINDRUNNER_CAPTURE_GESTURES=1.
- Manual review remains for timing, blade clearance with cloth, and casting with drawn daggers. Full suites and standalone build not run for this animation pass.

## Alternating Air Cast

- High right sweep and rising left palm, with separate standing, moving and airborne release clips. The animation session advances hands on accepted releases only. Cast priorities 17/18 can interrupt AirDash (15) and remain below Sling (20) and flip (40). No gameplay timing, resource or trajectory edits.
- Unity 6000.6.2f1 targeted Edit Mode 44/44 (Logs/arcEditFinal.xml), Play Mode 36/36 (Logs/arcPlayFinal.xml). Matched locomotion-only sampled leg rotations within 0.00 degrees as logged. Normal run measured 0.312 m right wrist advance at 7.5 m/s and 0.373 m left wrist advance at 15 m/s. Held Dash resumed. Blocked/cancelled casts retained side.
- Rendered lane 1/1 (Logs/arc4.xml), previews Logs/Thief-arc.gif and Logs/Thief-travel.gif. Inspect cadence and blade/cloth clearance manually with both outfits and drawn weapons. Full project suites and standalone build not run for this presentation pass.

## Held Air Cast tracking and motion

- CastUpperBodyPose adds smooth per-character noise and breathing after the portable graph samples the gesture. Aim follows the held target only. The profile defaults cap tracking at 25 degrees yaw and 16 pitch, shared between lower spine and chest. No camera, locomotion or projectile edits.
- Unity 6000.6.2f1 targeted Edit Mode 44/44 (Logs/aimEditFinal.xml) and Play Mode 36/36 (Logs/aimPlayFinal.xml). Right and left held wrist excursions 7.97 and 7.06 degrees. Moving the disposable locked node gave relative yaw +23.91/-25.16 and pitch +11.93/-15.51 degrees including breathing. Sprint release returned to Dash. Local previews Logs/Thief-hold.gif, Thief-leftHold.gif and Thief-track.gif. Review feel and clearance manually. No full build or full project test run.

### Production boot contact correction

The portable session follows the sampled heel and toe after graph evaluation during grounded locomotion. Swing height fades support independently per foot. The character root and controller remain authoritative. There is no horizontal foot lock. ThiefFootGrounding.asset under WindrunnerProduction/Animation/Generated sets Surface Reach (18 cm), Max Pelvis Drop (8.5 cm), tilt limit (22 degrees) and contact fade speeds. Boot offsets include the sole thickness in avatar metres, scaled at calibration. Unsupported drops, triggers and slopes beyond the controller limit are excluded. Airborne and non-locomotion phases release correction.

Unity 6000.6.2f1 targeted Edit Mode 54/54 (Logs/feetEdit.xml), Play Mode 37/37 (Logs/feetPlay.xml). Verified both new profile GUID links. On a disposable plane 65 mm below rig origin the mean absolute nearest support error during strong contact (weight >= 0.85) changed from 34.5 to 4.0 mm idle, 44.7 to 3.2 mm walking, 47.6 to 7.7 mm running and 47.2 to 7.6 mm sprinting. Controlled clip speeds were 0, 2, 7.5 and 15 m/s for 180 frames each. Also checked leg lengths, 13 degree incline, unsupported shelf, steep slope, jump and landing eligibility. In the production lane the lowest skinned boot vertex changed from +58.6 to -1.2 mm relative to the deck. Inspected Logs/weapon-boots-original.png and Logs/weapon-boots-grounded.png. Still check transitions on irregular terrain, stairs and fast turns manually.

### Prioritize authored knee pose over exact contact

The previous solver used the knee as a pole against a shifted ankle axis even near full extension. The comparative rig test on feddb46f measured up to 33.57 degrees of thigh/shin deviation and a 15.20 degree ankle correction step at 60 Hz (Logs/kneebefore.xml, expected failure). Surface following now transports the animated bend plane, fades positional IK near extension, shares height across supports and limits each segment to 6 degrees. Weighted sole tilt eases at up to 180 degrees per second.

Unity 6000.6.2f1 targeted Play Mode 37/37 and Edit Mode 54/54 (Logs/poseFeetPlay.xml and Logs/poseFeetEdit.xml). Peak changes 6 and 3 degrees respectively for leg orientation and per-frame tilt at 60 Hz. Production boot mesh clearance +1.5 mm on deck. Flat stance mean errors 4.0/3.7/6.9/6.9 mm idle through sprint. The 35 mm height tolerance is tested at 6 degrees. At 13 degrees, the wide straight stance deliberately accepts up to 55 mm residual with sole alignment within 2 degrees (observed +51.3/-43.5 mm) instead of forcing knee flexion. Manually check the reported slope and turning in Zone 01.

### Moving Air Cast holds and raised hood drape

Both moving holds use the matching stationary casting shoulder through wrist curves. The moving release clips start on those same keys. Torso lean, other arm, later strike keys, chest tracking, hold motion and gameplay timing stay intact. The default hold is also the airborne fallback. On the evaluated Thief avatar over 60 held samples at 7.5 and 15 m/s, maximum local wrist differences versus the stationary pose fell from 105.76 to 4.16 degrees right and 138.81 to 5.64 left. Chest-relative hand position differences fell from 207/191 to 13/16 mm (Logs/handMeshPre.log and Logs/chargeHoodPlay.log).

The unanimated Thief faces -Z. Hood_Back influences the rear point, Hood_L/R the sides, Hood_R.001 the front. RaisedHood.asset is a skin-weight variant of Thief_CapeON with the same geometry, topology, UVs and binds. Rear side folds share more weight with the nearest side and rear bones, blending out near the collar and crown. The rim shares more weight with the head for fringe clearance. MC Raised hood uses 15 mm tip travel, 15 degree limit, .14 restoration and .21 moving wind. Existing colliders and original FBX unchanged. A steady 90 to -90 degree regional crosswind reversal at 1.091 strength and zero turbulence gave rear mesh peak displacements of 8.54/27.70/7.95 mm on the original disposable setup (Logs/hoodBaselineVerified.log, expected failure on new threshold), then 22.53/37.70/22.18 mm at negative X/center/positive X. These are peak vertex differences between two opposing winds, not typical idle motion.

Unity 6000.6.2f1 targeted Edit Mode 58/58 (Logs/chargeHoodEdit.xml), Play Mode 40/40 (Logs/chargeHoodPlay.xml). All 190 existing prefab local IDs retained. Inspected separate-frame charge renders and opposing wind close-ups. See local Logs/Thief-charging-poses.png and Logs/Hood-crosswind-comparison.png. Manually check the sprint-to-charge transition from the gameplay camera, sharp turns and fringe clearance during aerial moves. No standalone build or full project suite.

### Dagger carry locomotion and cloth influence

DaggerPlayer publishes actual hand/back attachment to its animation bridge. Drawn running samples the sprint arms and fingers at gait phase below actions, using the existing AirDash clip and blend weight. Drawn sprint keeps the authored dash. Grounded sheathed dash fades the dash pose and ramps the run cycle up to 18 percent faster at 15 m/s with existing adaptive timing left in charge when configured. No gameplay speed changes.

Thief Foliage Wind now allows 0-20 per piece. Magica WindSettings.MaxInfluence is a project patch shared by the native slider and runtime clamp. Preserve it when upgrading Magica. Existing values and travel limits are unchanged.

Unity 6000.6.2f1 targeted Edit Mode 58/58 (Logs/carryEdit.xml), Play Mode 41/41 (Logs/carryPlay.xml). Measured 46.38 degrees peak right arm change, 0.000 degree left thigh difference in a 60-frame run comparison, 2.679 versus 3.161 cycles/s at full sprint, drawn versus sheathed. Checked 20 after outfit swap and clamp from 21. Manually assess cadence, hand clearance during toggles and cloth at high wind. No full build.
