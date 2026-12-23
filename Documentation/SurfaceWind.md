# Character surface wind

[Motion gallery](SurfaceWind.html) · [Three-view animated PNG](../Logs/SurfaceWind/Motion.png) · [Still comparison](SurfaceWind.png) · [Local frames](../Logs/SurfaceWind/)

![Unity renders of the current travelling across the bracer, casting pose, painted scarf, diagnostic weights, run cycle and the actual gameplay camera](SurfaceWind.png)

## Review

1. Open `D:\Fork\Windrunner\Documentation\SurfaceWind.html` in a browser. Start with **Forearm**. The actor and lens are frozen. Watch the current cross the raised edges of the leather bracer. **Elbow flex** uses the actual casting pose at half time. Press **M** when paused to compare its mask at the identical frame. The same shortcut pairs **Idle** and **Regions**.
2. **Scarf** and **Rear shoulder** show the fold and sleeve. **Run**, **Sprint**, **Jump**, **Power steps** and **Drain** use controlled inputs on the production portable graph. **Gameplay** shows the actual Airflow Camera in Play Mode on the existing disposable traversal deck. Use Full frame for scale or a crop to inspect the arms. The APNG is a synchronized downsample of Forearm, Elbow flex and Scarf. Clips restart at the cut.
3. In Edit Mode use **Tools → Windrunner → Wind Preview → Surface wind**. **Arm** and **Scarf** follow their respective landmarks. **Full body**, **Gameplay distance**, dragging or changing the orbit and distance sliders return to the manual lens. **Show region masks** displays the drawn surface in cyan for arms, gold for shoulders, violet for torso and rose for the scarf and cloth. Try pause and step, jump, draw daggers and drain. The separate Charge and Release buttons still explicitly exercise the original cast effects. Those effects were excluded from the surface recordings.
4. **Inspect profile** opens [SurfaceWind.asset](../Assets/AirflowPrototype/Editor/SurfaceWind/SurfaceWind.asset). Changing its Inspector values persists edits to this prototype only. Coverage, opacity, speed and brightness each have a normalized main AirPower curve. Regional sliders weight the anatomical masks. Set a signed travel rate to reverse one region. Scale changes the spacing and Deflection changes the influence of the vector field. The [material](../Assets/AirflowPrototype/Editor/SurfaceWind/SurfaceWind.mat) exposes wash, crest, dissolve and gameplay-distance contrast.
5. For finer exclusions, each **Bindings → Paint** accepts an optional linear, UV0-aligned RGBA texture. White preserves the procedural mask. Reduce red for arms, green for shoulders, blue for torso or alpha for scarf and cloth. Keep the assigned source mesh and coordinate data together. The data texture is indexed by vertex, so regenerate the bindings after topology, vertex-order or bind-pose changes.
6. In Play Mode use the window's **Find active wind player**, then choose **Surface wind** explicitly. **Restore original**, closing the window or recreating the presentation owner restores the original. The live player starts on the production effect. The preview code and files are Editor-only. No selected prototype is written onto the prefab or shipped to the player.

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
