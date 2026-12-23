# Character wind • artist guide

Gameplay and Wind Preview now start with [exposed skin and hair](SurfaceWind.md). The same guide covers the post-Sling hand trails. Choose **Original** for the previous aura settings below. The [earlier A/B/C gallery](WindStudies.html) remains available for comparison.

Equipped [Air Node throws](DaggerCarry.md) use the actual dagger for flight and return. The target indicator shows charge timing. The equipped hand has no gathering spiral or pre-launch flare. Equipped throws emit no release burst or projectile trail, including with the fallback presenter. Impact feedback and ambient AirPower surface wind are independent. Preview shows the original wind study without the equipment layer.

Open **Tools → Windrunner → Wind Preview** in Edit Mode. The preview loads the Thief prefab and the production portable profile into a separate preview scene. No player controllers, save session, inventory, camera input or quest services are started.

1. Choose Idle, Run, Sprint, Jump or Sling. Drag the image to orbit. Use Camera distance to check the silhouette. Use Drain and Refill or scrub Main AirPower.
2. Choose a hand and press Charge. Let the hold settle. Select Perfect if desired, then Release. Track shot pans to the effect. Turn it off for a fixed composition. Use 0.1 playback and Step for the first few frames. Cancel discards the synthetic shot. The preview flies straight for 11 m at the project settings speed. Perfect here is a visual switch, independent of gameplay timing.
3. Test the three quality levels, ribbon strength and both colors. The statistics cover active detached wisps, submitted vertices and CPU time to update presentation. The isolated graph can pose locomotion and actions. Its synthetic movement does not reproduce gameplay collision, target motion, equipment or cloth physics.
4. With **Original** selected, **Inspect profile** opens [WindPresentation.asset](../Assets/AirflowPrototype/Runtime/Wind/Resources/WindPresentation.asset). Its Inspector edits persist. **Reset preview** reloads the asset, clears temporary adjustments and resets playback. **Surface gallery** opens the [current review](SurfaceWind.html). The [earlier captured comparison](WindComparison.jpg) remains available.
5. In Play Mode use the traversal acceptance lane. Compare both wrists at normal speed and while jumping, hold on a near and a distant node, release early, at perfect timing and late, then interrupt by losing the target. Confirm the reward and audio arrive once. Test changing direction during a dash and an offensive Sling. Check the clothing, hair, drawn and stowed daggers in shade and against bright sky. Drain the main meter while a reserve is available and verify a clean silhouette after the last wisp dies.

## Tuning

- All response curves take normalized **main** AirPower on X. Emission scales wisps per second. Coverage brings in additional arcs, length controls sweep, opacity and brightness separately control compositing and HDR. Speed drives circulation. Turbulence drives angular variation. Lifetime is seconds, bounded to 0.04–2 for detached shapes. Motion trail adjusts wake influence. Rise/fall are seconds to traverse the whole scale. Empty power stops new ambient wisps immediately and fades continuous strips. A cast can still be visible at zero.
- Torso, shoulder, forearm, hand and leg weights tune local current opacity. High evaluates a ring of 32 skin samples with two dominant bind-pose weights, secondary filaments and 24 segments. Medium drops surface samples, uses 16 segments and reduces emission. Low keeps a principal torso arc, limbs, charge, core, spiral and hit confirmation with 10 segments and fewer accents. Choose the tier per profile. No global URP or device settings change.
- The wind-only preview uses the existing cast clips. In gameplay the reserved dagger selects the throwing hand. Left or Right selects the existing side-specific pair for both VFX and cast presentation. Both retains the alternating primary animation and draws a companion stream from the other hand into one path. There is no authored two-hand animation. Offsets are measured in hand-local space from the palm between wrist and middle knuckle. Rotation adjusts the gathering axis in local degrees. Projectile direction stays authoritative. Set hand policy before play.
- Tune charge radius, release and impact duration, radius, strength, trail length, convergence and perfect accents in the same asset. Save this profile under its existing Resources name. The mesh reference identifies the authored skin. If replacing the rig, re-evaluate the template before rebaking via WindSurface.Bake on a draft. Other humanoid skins use the anatomical approximation.
- A missing wind profile or unsupported shader leaves an equipped blade visible. The old projectile fallback remains available in standalone fixtures without a dagger controller. Reward delivery, Sling-specific effects, FEEL and audio remain separate.

## Research and production mapping

The supplied [Short](https://www.youtube.com/shorts/orMkAoBUswk) and watch URL were inaccessible. The body-water description comes from the request. No video observations or reproduction claims are implied.

[Unity's skinned mesh sampler](https://docs.unity3d.com/Packages/com.unity.visualeffectgraph@17.0/manual/Operator-SampleSkinnedMesh.html) motivates following specific animated surface points. [Unity's VFX examples](https://github.com/Unity-Technologies/VisualEffectGraph-Samples) show connected strips and mesh-based particle sources. [Riot's VFX art lessons](https://www.riotgames.com/en/artedu/visual-effects) inform the hierarchy of silhouette, timing and value. The [pack inventory](WindAssets.md) records the local alternatives.

URP and Shader Graph 17.6 are present. Visual Effect Graph is absent. This is a small, single-character workload. The design combines selected skin samples, analytic limb contours, detached world-space strokes and a shared URP strip shader. This avoids an additional package, safety-sensitive GPU buffer access, full CPU skinning and per-frame mesh reads. UV selection and motion vectors are unnecessary because shoulder and limb bones provide the region and the motor supplies actual velocity. The torso template approximates a flowing contour. It does not sample normals or cloth deformation, and the outward clearance cannot guarantee zero clipping on every outfit.

AirPresentationController initializes one WindPlayer. LateUpdate observes the evaluated pose and movement. A bounded pool holds 96 wisp slots and 12 simultaneous launch/flight/impact slots per player. Each references a specific projectile until resolution. The gameplay projectile still owns its lifetime, target and swept segment. A launch-time hand offset contracts over 65 ms by default. A hit is reported only at ResolveHit. Expiry and destruction do not create an impact. The original public Spawn entry remains usable. Air Cast currently strikes AirNodes. Offensive Sling has its own damage presentation, so no additional enemy hits or damage signals are synthesized.

Silk Air uses camera-facing widths, a taper, animated noise erosion, premultiplied transparency, opaque depth testing and near-camera fade. No scene-color grab, distortion, depth-texture requirement, lights, shadow casting or extra render feature. The renderer uses dynamic bounds and can be frustum culled. Simulation continues while the owner is active so an offscreen player can still have an onscreen projectile. One combined mesh keeps submission count bounded, but transparent overlap and large bounds on distant shots still cost fill rate.

## Evidence from the isolated checkout

Unity 6000.6.2f1, URP 17.6, Direct3D 11 graphics-enabled Editor. The base is f9ea1ea4 on feature/zone01-world-blockout. The test checkout excludes local world-building edits. Only the VFX code, its dependencies, tests and documentation are transferred. The original, dirty Zone 01 was never opened by the validation commands.

- The original `SheathedCastTraversalAndOffensiveSling` Play Mode test passed before changes. It saved 23 comparison images. The [comparison](WindComparison.jpg) uses like-for-like production lane views.
- WindSurface logged Thief_Main with 7,635 vertices, Float32 positions/normals and weights, UInt32 bone indices and runtime Read/Write disabled. The worst gap between the rest template and a selected vertex was 0.0518 m. The bake does not change the mesh importer.
- The first render revealed a visible gap at the shot tip and framing drift. A hooked pressure front, smoother torso samples, cooler edges, warm-up render and tracked impact hold were added. The refined run produced 145 frames. The sequences cover idle 0/25/50/75/100, drain and recovery, three viewing directions, run, sprint, jump, Sling, stationary right, running left and airborne both-hand casts, ordinary and perfect shots, impacts and fast interruptions. These sequences use the actual humanoid and production portable graph with **simulated presentation inputs**. They exercise neither inventory nor gameplay collisions.
- The Play Mode lane separately exercised the actual controller, main meter, equipped weapons, stationary and moving charge/release, Air Node impact, dash and offensive Sling. Additional camera frames use the production view. First-pass sprint testing sampled the wrist before input consumption and saw 0.356 m of displacement. Sampling on PulseReleased measured 0.1196 m wrist-to-muzzle for stationary left, moving right and sprinting left, one release each. This is the distance from the wrist to a point toward the middle knuckle. No projectile time or movement changes.
- A destroyed handle produced a stale one-frame launch burst in five parameter cases. Checking the handle before drawing the release fixed all five. Final targeted runs passed **68/68 Edit Mode** and **41/41 Play Mode**. Coverage includes independent overlapping shots, cancellation, sustained zero, charge while empty, both hands, skin deformation, all tiers, effect teardown, release order, input interruption, real story/relay/pursuit interactions, equipment/reserve, slots, animation and resource tests. These are selected suites. The tests do not establish parity for every scene or gameplay state.
- The historical `Tools/verify_serialized_contracts.py` gate against 7bfdfe5e remains red. Comparing its 69 reported differences against f9ea1ea4 found exactly the same set. This includes retired legacy animation fields and earlier serialized content. No historical exceptions were added or suppressed.
- Local logs under `Logs/WindCurrents/Logs` include windOld.xml, windRefine.log, windFinalEdit.xml, windFinalPlay.xml, windBench.log, the two serialized reports, Wind/*.png, WindGame-*.png and WindReview.html. To reproduce the isolated preview captures, run `AirflowPrototype.Editor.WindValidation.Capture` with graphics enabled and a fresh Logs directory. Set WINDRUNNER_CAPTURE_WIND=1 for the extra camera captures during the lane test. Run only on an idle project.

### CPU measurements

WindValidation.Measure uses a 15 m/s sprint at full power in the preview, 120 warm-up ticks followed by 600 ticks at 1/60 s per condition. The second workload adds a synthetic perfect release once per second at frame 24 of each 60. The off row is a no-effects control with the same portable graph, not the cost of the old line/trail implementation. Stopwatch timings cover main-thread WindFlow.Step, including mesh upload submission. The last column also includes graph evaluation, event dispatch and instrumentation.

| Workload | Tier | Peak vertices | Peak wisps | Update median / p95 (µs) | Graph + flow mean (µs) |
|---|---|---:|---:|---:|---:|
| Sprint | Off | 0 | 0 | 0.5 / 0.8 | 53.31 |
| Sprint | Low | 246 | 4 | 28.3 / 31.1 | 79.80 |
| Sprint | Medium | 388 | 8 | 40.1 / 47.0 | 95.79 |
| Sprint | High | 742 | 13 | 108.7 / 120.3 | 167.59 |
| Sprint and cast | Off | 0 | 0 | 0.5 / 0.8 | 58.68 |
| Sprint and cast | Low | 692 | 4 | 48.9 / 70.4 | 121.65 |
| Sprint and cast | Medium | 1,018 | 8 | 77.7 / 111.4 | 149.80 |
| Sprint and cast | High | 1,616 | 13 | 183.0 / 229.6 | 251.10 |

GC.GetAllocatedBytesForCurrentThread reported a 0-byte delta in each warmed loop. The loop excludes camera draws, preview UI, profile binding, production projectile creation, native buffers and unrelated gameplay. One mesh, one material and one unlit pass are submitted by design. Actual GPU time, frame-wide draw calls, overdraw and standalone performance have not been measured. Test again on target hardware. Projectiles still use the game's existing GameObject lifetime. This pass pools visual state only.

### Windows development build

The guarded MainMenu development build succeeded in the isolated checkout on Unity 6000.6.2f1. Runtime integration checkpoint bddcf2e4 has the same committed tree as the isolated implementation cbb5aeec. The build used the committed Zone 01, MainMenu and StartingWorld, and excluded the original checkout’s uncommitted scene edits. Unity reported 2,318.75 seconds, 3,277,855,400 bytes, 0 errors and 85 warnings. Silk Air compiled for both DX11 and DX12. The build report lists 47 shader warnings, 33 C# or analyzer warnings, two mesh preparation warnings, two stripped debug shaders and a missing script on the FEEL MM_6D_Shake asset. None of those messages names Silk Air or the changed runtime scripts. The build was not launched against a player save.

The local executable is under `Logs/WindCurrents/Builds/WindCurrentsDev`. See `Logs/WindCurrents/Logs/ProductionMigration/WindCurrentsDev-build.json` for the complete warnings. This output is separate from previous builds. The isolated project’s automatic material and project setting rewrites are excluded from the integration commit.

### Outstanding acceptance

The rendered default is a candidate for art review. Check distant visibility and color under local post-processing, clipping around the cloak and sheathed weapons during sharp turns, camera-near intersections, alignment on close nodes and how the cast reads at full speed. The preview Sling is an animation sample with synthetic velocity. Use the actual traversal lane to judge weapons and target distance. A real body-surface simulation, enemy-specific Air Cast damage feedback, authored two-handed clips, and a VFX Graph install are outside this change.

### Integration checks

All 22 new Unity metadata entries have unique GUIDs and paired files. The six profile and material references resolve to the original hero FBX, the profile script, new material and shader, and the two unmodified Spells Pack 2 textures. Both the committed scene and the local working scene serialize AirCaster, AirPresentationController, PlayerMotor, AirPower, AirSlingController and AirflowPortableAnimationBridge on player 863015090. The latter was read as text only. Source, shader and documentation whitespace checks passed. Unity-generated meta files retain the Editor’s default empty fields with trailing spaces.
