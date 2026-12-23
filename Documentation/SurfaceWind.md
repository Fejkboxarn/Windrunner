# Character surface wind

## Movement trails

![Unity movement trail views and a crop from the gameplay camera](WindTrails.png)

Open **Tools → Windrunner → Wind Preview**. Choose **Exposed skin + hair**, **Sprint** and **Full body**. Drag to orbit. Switch **Movement trails** off and on to compare while paused. Use **Gameplay distance** to see how much of the screen the strokes occupy. The window toggle is temporary. For Play Mode, select **Find active wind player** and opt into the same profile.

**Inspect profile → Movement trails** controls intensity, length, width and curl. Set intensity to zero for the skin and hair alone. The [trail material](../Assets/AirflowPrototype/Editor/SurfaceWind/Slipstream.mat) has wash and crest colors. The strokes use the existing split brush, shear and fibre textures. The full-surface backup and the shipping player stay unchanged.

Two strokes lift off the forearms. Shorter filaments follow the fingers above 27% main AirPower. A short world-space history follows turns, fades when movement stops and clears on a teleport, reset or depletion. The renderer reuses WindStrips with one additional dynamic mesh, up to 296 vertices and no particles. The original cast, projectile and impact presentation still runs independently.

[Local side and chase motion](../Logs/WindTrails/Motion.png) covers run, sprint, jump, Air Dash, fall and stop in the Editor preview. [Gameplay camera crop](../Logs/WindTrails/Gameplay.png) shows two changes of direction with real player input on the disposable acceptance deck. Both are animated PNGs at 30 fps. Reproduce the source frames with `AirflowPrototype.Editor.TrailReview.Motion` and the Play Mode test below with `WINDRUNNER_TRAIL_REEL=1`.

Unity 6000.6.2f1 D3D11 in the isolated checkout passed 7/7 SurfaceWindTests in Edit Mode and 1/1 SurfaceWindFollowsGameplayPowerAndCamera in Play Mode. Logs and results are in `Logs/WindCurrents/Logs/` under `trailEdit`, `trailCameraFinal` and `trailMotion`. All four new metadata GUIDs are unique and all 16 distinct profile and trail material GUIDs resolve. No full suite or standalone build was run. Judge visibility in busy vegetation and very tight camera turns in gameplay.

## Exposed skin + hair

![Unity Play Mode. Full hair and the fitted fringe under the hood at empty, half and full power.](HairWind.png)

In **Tools → Windrunner → Wind Preview** select **Exposed skin + hair**, then **Hair**. Toggle **Raise hood** or **Lower hood** on the disposable preview and scrub **Main AirPower**. Rose in the mask view identifies the rigged fringe and temple locks. Edit Mode approximates sway only during drawing. For the actual simulation, use **Find active wind player** in Play Mode and select the same profile.

**Inspect profile** exposes three hair controls. **Hair Intensity** adjusts the cyan-white overlay. **Along Hair** sets signed current speed. **Hair Gust** scales the extra force. Set both intensity and gust to zero to reproduce the skin-only look. Optional hair mask alpha restricts visible currents. The profile uses separate bind-space charts for the original full hair and fitted hood hair, each limited by the four chain weights and distance to their axes. Lift on hair is 19% of the arm limit.

At zero main AirPower the extra force and overlay stop. Ordinary wind and inertia remain. The live comparison applies one head-relative gust to the shared MC Hair team per scaled update. Existing colliders and constraints stay active across outfit swaps. No changes to the Thief prefab, hair assets or regional wind settings are required.

[Local Play Mode motion](../Logs/HairWind/Motion.png) pairs two seconds at full power for each hairstyle. The character is stationary to isolate the locks. For a fresh capture run `HairWindTests` in isolation with `WINDRUNNER_HAIR_REEL=1`. The test writes 60 frames per outfit under `Logs/HairWind/`. The `HairWindReview.Proof` batch method produces separate Edit Mode close-ups and masks.

### Hair validation

Unity 6000.6.2f1, D3D11, isolated checkout. 82/82 targeted Edit Mode and 43/43 targeted Play Mode tests passed, including profile changes on the player, outfit swaps, region exclusions, Magica response and restoration. All four new metadata GUIDs were unique and all 18 distinct profile and material references resolved. Evidence is under `Logs/WindCurrents/Logs/` in `hairEdit.xml`, `hairPlay.xml`, `hairPlay.log` and `HairWind/`.

Mean tip span in mm, measured after Magica simulation on a stationary Thief without environmental wind. Each entry averages the diagonals of four tip position bounds over 120 frames at 60 Hz after 42 settling frames. These are ranges of motion over time. They do not measure a static offset from the face.

| Hair | Empty | 25% | 50% | 75% | Full | Drained |
|---|---:|---:|---:|---:|---:|---:|
| Full | 0.11 | 2.82 | 10.42 | 21.50 | 23.86 | 0.49 |
| Under hood | 0.00 | 2.83 | 9.77 | 19.52 | 24.46 | 0.59 |

The first tuning saturated travel at half power. The current smaller, progressive gust preserves headroom. Mesh displacement from the first sampled pose varies by phase. Check hood and face clearance during rapid turns in strong regional winds by eye. This is still an Editor-only comparison. No standalone build was run.

## Skin controls and previous evidence

![Unity comparison of three lift settings, elbow flex, fingertips and neck](SkinWind.png)

1. Open **Tools → Windrunner → Wind Preview**. In Edit Mode the default is **Exposed skin + hair**. Use **Arm**, **Fingers** or **Neck** to follow a joint. Pause and drag **Preview lift (mm)** to compare the same pose. **Use profile** clears the temporary override.
2. **Show region masks** flattens the wind for inspection. Cyan covers bare arms, gold covers fingers and violet covers the sides of the neck. Sleeves, gloves, face, scarf and cloth have no current. The two clothed outfits use separate head and main charts. The third uses its combined body chart.
3. Use **Inspect profile** to persist settings in [SkinWind.asset](../Assets/AirflowPrototype/Editor/SurfaceWind/SkinWind.asset). **Lift Millimetres** sets the peak at full AirPower, from 0 to 25 mm with a 10 mm default. Fingers use 22% and neck sides use 28% of this peak. Separate weights and signed travel rates adjust all three regions. Optional binding paint uses R for arms, G for fingers and B for neck. White keeps the anatomical weights.
4. In Play Mode use **Find active wind player → Compare aura → Exposed skin + hair**. Production still starts on **Original**. Closing the window restores it. **Full surface (backup)** selects the previous profile and material. Local tag `backup/surface-wind-full-1e037f93` preserves the complete previous implementation.

The skinned overlay alone moves along its deformed normals. Its travelling crest attenuates near clothing edges and uses back-face culling and a less-or-equal depth test. The previous variant retains exact-depth rendering. High lift can separate a thin strand from the silhouette or reveal the low-poly outline. Check the effect at gameplay distance and during finger curls. Recheck the island classifications if the model, UV atlas or vertex order changes.

[Local motion comparison](../Logs/SkinWind/Motion.png) shows 72 frames of the three views at 30 fps. To regenerate the source frames in a closed, isolated checkout, use the batch command below with `AirflowPrototype.Editor.SkinWindReview.Render` as the execute method. Output goes to `Logs/SkinWind/`. The diagnostic and three lift values use a fixed clock for each pose.

Unity 6000.6.2f1 with D3D11 passed 82/82 targeted Edit Mode and 42/42 targeted Play Mode tests in the isolated checkout. The tests cover region tags and outfit switching, material and bone sharing, AirPower, lift limits, mask view, profile switching and restoration in the gameplay camera fixture. All seven new metadata GUIDs are unique and all 15 distinct external GUIDs in the profile and material resolve. Local evidence is under `Logs/WindCurrents/Logs/` in `skinEdit.xml`, `skinPlay.xml`, `skinFinal.log` and `SkinWind/`. The close-ups use the Editor preview. No standalone build or manual gameplay acceptance was performed for this variant.

## Full surface archive

[Motion gallery](SurfaceWind.html) · [Three-view animated PNG](../Logs/SurfaceWind/Motion.png) · [Still comparison](SurfaceWind.png) · [Local frames](../Logs/SurfaceWind/)

![Unity renders of the current travelling across the bracer, casting pose, painted scarf, diagnostic weights, run cycle and the actual gameplay camera](SurfaceWind.png)

## Review

1. Open `D:\Fork\Windrunner\Documentation\SurfaceWind.html` in a browser. Start with **Forearm**. The actor and lens are frozen. Watch the current cross the raised edges of the leather bracer. **Elbow flex** uses the actual casting pose at half time. Press **M** when paused to compare its mask at the identical frame. The same shortcut pairs **Idle** and **Regions**.
2. **Scarf** and **Rear shoulder** show the fold and sleeve. **Run**, **Sprint**, **Jump**, **Power steps** and **Drain** use controlled inputs on the production portable graph. **Gameplay** shows the actual Airflow Camera in Play Mode on the existing disposable traversal deck. Use Full frame for scale or a crop to inspect the arms. The APNG is a synchronized downsample of Forearm, Elbow flex and Scarf. Clips restart at the cut.
3. In Edit Mode use **Tools → Windrunner → Wind Preview → Full surface (backup)**. **Arm** and **Scarf** follow their respective landmarks. **Full body**, **Gameplay distance**, dragging or changing the orbit and distance sliders return to the manual lens. **Show region masks** displays the drawn surface in cyan for arms, gold for shoulders, violet for torso and rose for the scarf and cloth. Try pause and step, jump, draw daggers and drain. The separate Charge and Release buttons still explicitly exercise the original cast effects. Those effects were excluded from the surface recordings.
4. **Inspect profile** opens [SurfaceWind.asset](../Assets/AirflowPrototype/Editor/SurfaceWind/SurfaceWind.asset). Changing its Inspector values persists edits to this prototype only. Coverage, opacity, speed and brightness each have a normalized main AirPower curve. Regional sliders weight the anatomical masks. Set a signed travel rate to reverse one region. Scale changes the spacing and Deflection changes the influence of the vector field. The [material](../Assets/AirflowPrototype/Editor/SurfaceWind/SurfaceWind.mat) exposes wash, crest, dissolve and gameplay-distance contrast.
5. For finer exclusions, each **Bindings → Paint** accepts an optional linear, UV0-aligned RGBA texture. White preserves the procedural mask. Reduce red for arms, green for shoulders, blue for torso or alpha for scarf and cloth. Keep the assigned source mesh and coordinate data together. The data texture is indexed by vertex, so regenerate the bindings after topology, vertex-order or bind-pose changes.
6. In Play Mode use the window's **Find active wind player**, then choose **Full surface (backup)** explicitly. **Restore original**, closing the window or recreating the presentation owner restores the original. The live player starts on the production effect. The preview code and files are Editor-only. No selected prototype is written onto the prefab or shipped to the player.

## Why this rendering path

The untracked installation in this checkout is under `Assets/Piloto Studio`. Its mesh presets live in `Super Magic FX Bundle/Super Magic FX 01/Elemental Mesh FX`. The [vendor component](../Assets/Piloto%20Studio/Shaders_Reforged/StatusFX/OverlayFX.cs) at lines 247–310 appends a cloned material for a single submesh and uses another renderer with matching bones, blend shapes and one slot per submesh for a multi-material skin. The local probe bound each preset to Thief_Main, saw two material slots during display and verified restoration on disable. The two-submesh body variant produced two overlay slots with the same mesh and 170 bone entries. Multi-submesh support works.

The three presets share Piloto Studio/Uber Overlay FX. The comparison used the material component alone. The stock Wind and Water prefabs also contain five particle systems each and Mist contains two. The [Wind render](../Logs/SurfaceWind/pack-Wind.png) has a green edge and bright cuffs. [Water](../Logs/SurfaceWind/pack-Water.png) adds a broad pale coat and an illuminated band. [Mist](../Logs/SurfaceWind/pack-Mist.png) adds strong green fragments. Posed bounds and global panning do not specify paths across each arm or along scarf folds. The component also bakes the posed skin for bounds during updates at lines 369–415. These limitations motivated the project-owned shader and a small renderer binding specific to this preview.

The project follows the vendor's shared-skin approach for all regions, including single-material clothing. This leaves every original material array alone. A renderer feature would require pipeline integration, additional filtering for preview cameras and changes outside the scope of a reversible selection. No renderer feature, pipeline setting or extra Animator is required. The isolated package import updated blend metadata on three copies of the vendor materials. Original Piloto assets were excluded from the checkpoint. They are optional for the package comparison only.

## Technical evidence

- [Binding and lifetime](../Assets/AirflowPrototype/Runtime/Wind/WindFlow.Surface.cs) create temporary SkinnedMeshRenderers at identity under each source, sharing the same mesh, root, bone palette, weights, quality and blend-shape values. Five skins are visible in the standard outfit. Inactive outfit pieces follow their originals. Face, hair, weapons and boots are outside the effect. The alternative body uses an arms-only mask.
- [Authoring](../Assets/AirflowPrototype/Editor/SurfaceWind/SurfaceAuthoring.cs) stores two half-float texels per vertex for the neutral pose, arm weights and coordinates along a wrist–elbow–shoulder path. Source geometry is never edited. Elbow shape comes from the actual skinned vertices. Angular coordinates are computed after interpolation. Cloth and torso use separate charts. The scarf uses the red dye in the production main map and neck position, plus the active hood mesh. Moving the arm or twisting the spine therefore carries its coordinates with it. The preview uses real skinned rendering with per-render matrix recalculation, with no bake in the surface update.
- [SurfaceWind.shader](../Assets/AirflowPrototype/Editor/SurfaceWind/SurfaceWind.shader) samples a signed RG flow map and a tapered multi-channel stroke texture. Two offset advection phases travel across each chart. Erosion uses Spells Pack 2 Wind_Trail, Noise 9 and Noise 3. The separate state clock integrates the speed curve using scaled time. Deflection, the thinner return stroke and a short turned tip break up the main wash. Premultiplied transparency uses the original opaque depth with Equal and disables depth writing. No vertex extrusion, camera-facing cards, orbiting strips or detached particles. Camera-distance contrast recovers part of the crest lost to filtering.
- [WindFlow](../Assets/AirflowPrototype/Runtime/Wind/WindFlow.cs) gets the existing WindPlayer main AirPower fraction. At zero every overlay is disabled immediately. The reserve, spending and rewards are unchanged. During the preview the study replaces only the ambient draw branch. Production charge, release, projectile and impact reception remain on their existing paths.

### Surface-only renders

Unity 6000.6.2f1, URP, D3D11, RTX 5070 Ti. The [controlled reel](../Assets/AirflowPrototype/Editor/SurfaceWind/SurfaceMotion.cs) uses the Thief prefab, portable session and Training Daggers. It steps animation and the shader separately for the locked-arm control. The bending shot changes elbow angle from 161.74° to 99.78°. Animation feedback poses the gesture without a cast or projectile. Each recorded sample checks zero ambient strips and zero detached wisps. The project has no active VFX Graph layer in this setup. The rig contains no ParticleSystems. The [gameplay test](../Assets/WindrunnerProduction/Tests/PlayMode/SurfaceWindPlayTests.cs) excludes scene particle renderers only for the camera submission, restoring them in a finally block. The test drove the character 14.67 m via a disposable Input System keyboard, checked normalized power, exhausted and refilled the resource, and returned to the original. The production camera followed the player throughout.

There are **984 PNGs** at 30 displayed frames per second, including 72 gameplay frames at 1440 × 810. The 12 controlled sequences are 1024 × 768. Each has 72 samples except Power steps, which has 120. Bend and Flex mask play at half time. Jump uses controlled rise and fall inputs. All PNG dimensions, checksums and frame counts were checked. The gallery's file paths, stepping, loop, synchronized diagnostic switch and drain readout were checked with a Node DOM simulation. No desktop takeover or manual browser review was performed.

### Locked-pose comparison

A fixed front view was sampled 16 times at each power, 125 ms apart. A difference exceeds 12 in at least one 8-bit RGB channel. The second column compares against the untreated pose. The third compares successive samples. Background was defined by the uniform clear color within one channel unit. This is a thresholded camera-specific check.

| AirPower | Mean changed pixels | Mean moving pixels | Changed background pixels |
|---|---:|---:|---:|
| 25% | 1,689 | 701 | 0 |
| 50% | 5,796 | 2,780 | 0 |
| 75% | 9,590 | 5,671 | 0 |
| 100% | 11,468 | 8,197 | 0 |

At zero the image was pixel-identical to the [bare control](../Logs/SurfaceWind/ZeroControl.png). Viewed successive frames show the stroke crossing the buckle, wrapping the elbow and following the scarf without an exterior halo. The first pass had a conspicuous horizontal chest stripe and nearly lost the low-power crest. The final pass angles the torso path, softens its wash, keeps small highlights at 25% and adjusts filtering for the gameplay camera. The effect is deliberately restrained at gameplay distance, particularly when the forearms point away from the viewer. Some narrow folds compress the line, and a stroke can momentarily run over the shoulder fastener. No supplementary particle stage was added.

### Cost and verification

| Case | CPU update median / p95 | Preview submission and readback off, median / p95 | On, median / p95 |
|---|---:|---:|---:|
| Idle | 4.8 / 5.3 µs | 3.195 / 3.732 ms | 3.350 / 4.189 ms |
| Run | 4.8 / 5.4 µs | 3.361 / 3.622 ms | 3.450 / 3.768 ms |

The Editor CPU sample warmed 120 ticks then timed 1,200 WindFlow steps per case. The managed thread counter reported a zero-byte delta during each measured loop. Setup, renderer creation, animation evaluation and native allocations are excluded from that claim. The five visible layers add 9,017 vertices and 14,689 triangles. The draw comparison alternated order on a frozen pose over 64 pairs after 12 warm pairs, with identical 1024 × 768 framing. Includes preview setup, synchronization and readback. The median differences of 0.155 and 0.089 ms are small relative to timing variance. They do not measure isolated GPU time or predict a standalone frame budget.

Unity compilation and **80/80 targeted Edit Mode** and **42/42 targeted Play Mode** cases passed without skips. [Surface tests](../Assets/WindrunnerProduction/Tests/Editor/SurfaceWindTests.cs) compare every vertex on five visible meshes over six combined elbow, chest and hood changes with a 0.00001 local-unit tolerance. They verify masks and chart shape, raised/lowered hood switching, two submeshes, blend shapes, resource curves, pause, clean switching and ownership. Tests ran in the isolated WindCurrents checkout. See `Logs/WindCurrents/Logs/surfaceEdit.xml`, `surfacePlay.xml` and `surfaceFinal.log` there. No full-project suite, standalone build, other graphics API or GPU profiler pass. Review shadowed and bright backgrounds, raised hood cloth, sharp camera turns and low resolution before any deployment. Equal-depth rendering assumes the source material writes matching opaque depth. The chart depends on the authored vertex order and a graphics API supporting vertex ID and texture loads.

## Regeneration

The large frame set stays under `Logs/SurfaceWind`. The gallery, sample sheet and source are tracked. With the project closed and no other Editor using it, run the following from the project root. This overwrites the local review frames. The optional vendor comparisons require the installed Piloto package and may cause Unity to upgrade imported materials, so use a disposable checkout for those. The commands below regenerate only the project-owned review and gameplay sequences.

```powershell
if (Get-Process -Name Unity -ErrorAction SilentlyContinue) { throw 'Check running Editors first.' }
$editor='C:/Program Files/Unity/Hub/Editor/6000.6.2f1/Editor/Unity.exe'
& $editor -batchmode -quit -force-d3d11 -projectPath "$PWD" -executeMethod AirflowPrototype.Editor.SurfaceCapture.Render -logFile "$PWD/Logs/surfaceReel.log" | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'Check Logs/surfaceReel.log' }
$env:WINDRUNNER_SURFACE_REEL='1'
try {
    & $editor -batchmode -force-d3d11 -projectPath "$PWD" -runTests -testPlatform PlayMode -testFilter SurfaceWindFollowsGameplayPowerAndCamera -testResults "$PWD/Logs/surfaceCamera.xml" -logFile "$PWD/Logs/surfaceCamera.log" | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'Check Logs/surfaceCamera.log' }
} finally { $env:WINDRUNNER_SURFACE_REEL=$null }
```
