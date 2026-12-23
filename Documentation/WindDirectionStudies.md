# Wind direction studies

Historical review at checkpoint 2513ae06. For the current preview controls see [Surface wind](SurfaceWind.md). The earlier A/B/C clips and capture code remain available. The selector now compares the original with the skinned surface effect.

**Review only.** The original aura remains selected in gameplay. No study is serialized on the character, in Resources, or in a scene. Study code in the game assembly is guarded by `UNITY_EDITOR`. The assets and the comparison harness live under Editor. No branch merge or production rollout is required to review the alternatives here.

[Play the four synchronized versions](WindStudies.html) · [Open the matching crops](WindStudies.png) · [Original effects](CharacterWind.md) · [Spell Pack inventory](WindAssets.md)

![Matching crops from Unity. From left to right, original, Whispering Currents, Storm Threads, Tempest Energy. Rows show idle, run and sprint.](WindStudies.png)

## Review in two minutes

1. Open `D:\Fork\Windrunner\Documentation\WindStudies.html` in a browser. The gallery reads the lossless local frames in `D:\Fork\Windrunner\Logs\AuraStudies\`. No local server is needed. Try **Idle 100%**, **Run**, **Sprint**, **Jump → fall** and **Drain**. The meter displays the input to the visual smoother. Drain hits zero at sample 29 of 44 and holds there. Every clip restarts at a cut.
2. Select **Full frame** for the actual framing. The default 2.25× center crop helps inspect arm detail on a four-way display. **Detail** and **Air Cast** start at full frame with a closer lens. Click a panel to isolate it, then click again to return. Use the pairing selector, Space, arrow keys, speed or slider. Inspect **Daggers out** and **Air Sling** for overlap with drawn weapons.
3. In Unity open **Tools → Windrunner → Wind Preview** in Edit Mode. Choose **Compare aura**. Drag to orbit, switch between gameplay and close views, draw or sheathe the daggers, pause and step, change Main AirPower, Drain or Refill. Try a charge, cancellation and release. **Reset preview** creates a fresh disposable actor. The original shot uses its usual visual settings.
4. Use **Inspect profile** on A, B or C to edit that study. Air and Edge control the two stroke colors. Strength remaps normalized power. Intensity and Width set weight. Tempo, Trailing, Lift, Turbulence and Detach Per Second shape movement. Expand its separate material to tune erosion, edge emphasis and veil density. Inspector edits persist. The movement, power, camera and cast controls affect only the temporary preview. Leave the Original asset untouched while comparing.
5. For actual gameplay, keep the same window open in Play Mode and choose **Find active wind player** or assign the intended player. Select a study explicitly. The override belongs to that player's current WindFlow. Select **Restore original**, close the window or leave Play Mode to remove it. A recreated player starts on the original. No gameplay or save state is written by the selector.

## Art review

| Direction | Visual idea and what survived the comparison | Watch for |
|---|---|---|
| [A · Whispering Currents](../Assets/AirflowPrototype/Editor/WindStudies/WhisperingCurrents.asset) | Thin, staggered washes track the elbow and slip off the shoulder. A longer-lived wisp carries the movement past the figure. Leaves the most negative space and the cleanest charge hand. | At 25% or at full camera distance, the finest lines can disappear against a pale background. Very quiet during short holds. |
| [B · Storm Threads](../Assets/AirflowPrototype/Editor/WindStudies/StormThreads.asset) | Asymmetric forearm rakes, a short return at the palm and a fine edge that opens with speed. The hand is the source. Power drives cadence and velocity changes the length and direction. | With the near arm pointing at the camera the strands foreshorten, and a bright hand stroke can briefly coincide with a drawn blade. Check fast reversals in gameplay. |
| [C · Tempest Energy](../Assets/AirflowPrototype/Editor/WindStudies/TempestEnergy.asset) | A wide, eroded flank sweep pinches into a narrow crest. A second gust lifts and sheds along the outside. Strongest at full power and seen from the side. | At the peak some rear silhouettes still suggest wings. The broadest veil competes with the shoulder and dagger silhouette and covers the most pixels at idle. |

**Recommendation for review — B.** The wrist gives the eye a stable origin through the run cycle. In the sprint comparison the same strokes extend with movement while the belt, knees and face stay readable. A is the quietest option. C makes power easiest to see from a distance. None has been selected for production.

The original high-detail [body pass](../Assets/AirflowPrototype/Runtime/Wind/WindFlow.cs) sends three phase-driven paired arcs around the belt and a 6.8-radian forearm turn scaled by length. The narrow, bright central ridge and overlapping arcs make regular coils. Fast, short detached strokes can read as dots. They were already strip geometry. I found no evidence that the body renderer was emitting literal square billboard cards.

The [studies](../Assets/AirflowPrototype/Runtime/Wind/WindFlow.Studies.cs) use open cubic paths, variable end taper and independent envelopes for emergence and decay. The active palm, elbow, upper arm and two-weight skin samples at the flanks follow the evaluated rig. Thirty-two existing surface samples are reused. The wake follows smoothed negative velocity. Detached strokes retain part of the world velocity at birth, then rise and bend independently. A fixed per-actor pool bounds their number. The [URP pass](../Assets/AirflowPrototype/Editor/WindStudies/PassingAir.shader) expands tapered geometry toward the camera, respects opaque depth and varies the edge across two advected masks. There is no full-screen distortion, orbit emitter or rectangular particle card.

In the first renders A largely disappeared, B's long detached flecks floated away from the sprint, and C's two crests crossed into an X. I increased A's intermittent contrast, shortened the moving wake of detached wisps, varied B's idle reach and redirected C's outside edge along the swell. A second problem was specific to frame capture. The portable graph changed bones while the Editor reused the first rendered skin across manual evaluations. [WindPreview](../Assets/AirflowPrototype/Editor/WindPreview.cs) now bakes the current pose onto temporary preview meshes for each draw. The live player never runs that bake. I inspected matched rendered samples at gameplay framing and enlarged crops. No permanent waist orbit or square card was apparent in the new versions. The existing charge and release can still show their original coiled highlights. Occlusion at every camera angle, lighting condition and gear pose remains a visual acceptance check.

## Reference notes

- **Organic motion, A.** A coherent direction can remain legible through brief, offset details and soft displacement near a moving body. The shoulder peel and windborne flecks share a direction but separate in world space. [Sucker Punch's Ghost of Tsushima breakdown](https://blog.playstation.com/2021/01/12/how-stunning-visual-effects-bring-ghost-of-tsushima-to-life/) and [gameplay stills](https://www.forallwe.com/en/post/ghost-of-tsushima-director-s-cut-when-accessibility-becomes-part-of-the-journey).
- **Stroke hierarchy, B.** The contrasting widths in Kazuha's curved wind shapes suggested one clear edge, a thinner return and gaps. Separate rise and erosion windows keep the secondary edge brief. [Kazuha action imagery](https://www.inven.co.kr/webzine/news/?news=273983&site=genshin) and [supplied demo](https://www.youtube.com/watch?v=zif0Lmhrivc).
- **Energy concentration, C.** The directional grouping in Jiyan's combat imagery suggested a compressed source, an expanding crest and one accent on the outside of its travel. [Combat imagery](https://www.sportskeeda.com/esports/wuthering-waves-combat-guide-genshin-impact-players) and [Jiyan showcase](https://www.youtube.com/watch?v=wnxtQsHOy1k).
- **Readability.** The persistent state needs a lower contrast budget than an action. Keeping most of the face and waist clear preserves the release as a distinct event. [Riot's visual effects lesson](https://www.riotgames.com/en/artedu/visual-effects).
- **Technical alternatives.** Sampling the deformed character in VFX Graph and constructing strips from particle histories are useful options for dense flow. Here the bound skin samples, bone landmarks and existing dynamic mesh already provide continuity. A premultiplied edge retains color where several strokes overlap. [Unity skinned mesh sampling](https://docs.unity3d.com/Packages/com.unity.visualeffectgraph@17.0/manual/Operator-SampleSkinnedMesh.html), [VFX Graph ribbon and character examples](https://github.com/Unity-Technologies/VisualEffectGraph-Samples) and [ShaderLab blending](https://docs.unity3d.com/6000.0/Documentation/Manual/SL-Blend.html).

The external review used breakdowns, documentation, sample descriptions and gameplay stills. The linked YouTube footage could not be decoded for continuous playback here. The timing decisions are original and were evaluated on the Windrunner renders. No reference game art or animation was imported.

## Pack audit

The Wind set in `Assets/Spells Pack 2` and its in-pack reference closure cover 27 prefabs, 120 materials, 42 PNGs, 25 FBX assets, 17 Shader Graphs, 9 subgraphs and 4 VFX graphs. See the [dependency inventory](WindAssets.md), including particle and trail records. I reviewed the masks and the aura, buff, casting, hit, trail and projectile options. Their radial meshes, floor seals and layered bursts would compete with an always-on body silhouette. The complete prefabs also bring their own scheduling. Visual Effect Graph is absent from this project, so importing its decal layer would change dependencies.

The original uses Wind_Trail and Noise 9. The three study materials sample **Noise 7 / 3**, **3 / 9** and **9 / 7** respectively from `Assets/Spells Pack 2/Particles/Textures`. They are scalar erosion and drift inputs. No dedicated Wind flipbook or two-channel flow map was identified. Distortion normals would require a screen-color path. A time-shifted first sample offsets the second instead. No package assets, shader packages, render settings, live profiles, collision logic, targeting, projectiles, impacts or progression rules were changed.

## Evidence and cost

[WindStudyCapture](../Assets/AirflowPrototype/Editor/WindStudies/WindStudyCapture.cs) produced **2,336 PNGs** at 1152 × 864 with Unity 6000.6.2f1, D3D11 and an RTX 5070 Ti. Each of four versions uses the same Thief prefab, portable production graph, Training Daggers, key and fill lights, neutral background and 60 Hz simulation. The harness verifies the left foot and right hand positions against the baseline within 1 mm every recorded tick. Identical landmarks do not prove every joint is identical.

- Gameplay framing uses 6 m, 65° vertical field of view and 16° pitch. Rear idle at 25%, 50%, 100%, run at 7.5 m/s and sprint at 15 m/s each last 3 s. Running views are 30° off rear. Jump to fall, front, side, Air Dash, Air Sling, drawn sprint, detail and charge to cancel each last 1.5 s. Detail and Cast use 3.58 m, 38° and 8° pitch. Drain lasts 2.2 s. The HTML advances every third simulated frame, nominally 20 fps.
- Captures are staged movement and production animation events in a disposable preview. Sling uses a straight 26 m/s input, jump and fall use controlled velocities, and Cast poses use a forward target. No inferred collision, cloth physics, live terrain, gameplay camera collision or scene postprocessing is represented. The gallery compares matching camera positions rather than individual free-camera playthroughs.
- All 56 sequences had the expected dimensions, count and valid PNG chunk checksums. Every clip has distinct frames. The four final Drain frames were byte-identical with zero active body vertices and detached particles. The HTML timer, paths, stepping, loop, drain and view selector were exercised in a Node harness with a simulated DOM. Browser playback and mouse-driven Editor review remain manual.

### Measured cost per character at 100% AirPower

| Aura | Idle CPU median / p95, µs | Sprint CPU median / p95, µs | Peak vertices, idle / sprint | Peak detached, idle / sprint | Mean projected area, idle / sprint, px² |
|---|---:|---:|---:|---:|---:|
| Original | 101.0 / 108.4 | 108.4 / 117.0 | 652 / 742 | 10 / 13 | 5,606 / 11,138 |
| A | 55.3 / 58.3 | 55.9 / 60.0 | 358 / 358 | 3 / 3 | 1,461 / 2,013 |
| B | 66.5 / 73.7 | 66.2 / 72.3 | 510 / 510 | 3 / 3 | 3,067 / 5,376 |
| C | 59.6 / 66.7 | 60.0 / 65.7 | 434 / 434 | 3 / 3 | 8,326 / 9,611 |

The controlled Editor benchmark warmed 180 ticks then timed 1,200 calls to `WindFlow.Step` per case. CPU time includes sampling and mesh submission. It excludes drawing, animation evaluation and the capture-only skin bake. The thread allocation counter reported a 0-byte delta across each warmed tick loop. This does not measure native memory, setup, profile switches or GPU work. Each visible body uses one unlit transparent pass with two texture samples. The original renderer remains available for a concurrent cast.

A separate 180-tick pass expands the geometry as the shader does, clips it against the camera frustum and sums projected triangle areas. Overlaps count multiple times, even for faint alpha and surfaces that depth testing may hide. An earlier diagnostic omitted near clipping and encountered an original sprint wisp behind the camera. The corrected pass completed for all eight cases. C has the largest idle fill demand despite a lower CPU cost than B. These are geometric comparisons, **not GPU timings**. A real device GPU capture, high-contrast background review and sustained play with cloth and multiple effects are still required before shipping.

## Validation and reproduction

Unity compilation and rendering completed. **76/76 targeted Edit Mode** and **41/41 targeted Play Mode** cases passed, with no skipped cases. [WindStudyTests](../Assets/WindrunnerProduction/Tests/Editor/WindStudyTests.cs) cover isolated assets, texture resolution, independent settings, power ramp and disappearance, pose stability, movement reversal, reset, charge at zero, and switching mid-shot without duplicate impacts. [The live traversal test](../Assets/WindrunnerProduction/Tests/PlayMode/DaggerPlacementTests.cs) also switches all three profiles, checks one visible renderer, verifies actual main power and restores the original on rebind and teardown. Related coverage includes real Cast release and impact, Sling, Dash, portable movement, dagger carry, cloth, equipment and save regressions. No full-project suite, Windows build or standalone GPU timing was run for these Editor-only studies.

Local evidence from the isolated validation checkout is in `D:\Fork\Windrunner\Logs\WindCurrents\Logs\`. Use `studyReel.log` for render checks, `studyBudget.log` for the CPU and area results, `studyAudit.xml` and `studyPlay.xml` for the targeted suites. The two uncommitted Zone 01 files in the normal checkout were excluded from Unity processing. The validation checkout shared the same production sources as d3053c9d and lacked only its documentation append.

The large frame set is deliberately local. The gallery and labeled still comparison are tracked. To regenerate from the normal project, **close its Editor first**, check for any running Unity processes, then run in PowerShell from the project root. This overwrites only the named captures and log. It runs the benchmark after capturing. For measurement only use `AirflowPrototype.Editor.WindStudyCapture.Benchmark`.

```powershell
if (Get-Process -Name Unity -ErrorAction SilentlyContinue) { throw 'Check running Editors first.' }
& 'C:/Program Files/Unity/Hub/Editor/6000.6.2f1/Editor/Unity.exe' -batchmode -quit -force-d3d11 -projectPath "$PWD" -executeMethod AirflowPrototype.Editor.WindStudyCapture.Render -logFile "$PWD/Logs/WindStudyCapture.log" | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'Check Logs/WindStudyCapture.log' }
```
