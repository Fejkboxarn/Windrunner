# Spells Pack 2 • Wind inventory

Source folder `Assets/Spells Pack 2` at f9ea1ea4. Local Wind folders and named _Wind resources plus their recursively referenced in-pack GUID dependencies. This counts component records in each prefab file, excluding any nested prefab contents. Shared dependencies (including Ice and Tome) are listed once. A serialized reference does not establish that the dependency runs in URP. No changes were made to vendor files.

## Selection

- **Reused directly** — Wind_Trail supplies the brush edge. Noise 9 supplies scrolling whorls and erosion. The new material samples both as scalar masks. No dedicated vector flow map or Wind flipbook was found. Other sections include Ice and Blizzard flipbooks.
- **Usable with tuning** — Trail, Trail 2, Bilinear_Gradient_2, Glow, Glow 2, Light_3 and Wind_Alpha are softer mask alternatives. ExpansiveWave, Slash, Spiral, Wind meshes and polar trail geometry are possible accents. The distortion normals would need a separate screen sampling path. These alternatives are not runtime dependencies of this implementation.
- **Layer references** — both Projectile prefabs use a TrailRenderer with multiple Shuriken systems. The release, casting and hit variants separate flash, motion and dissipation. Their fixed origins and independent timelines would duplicate our phase control. Shader Graph is installed, but these complete graphs and prefabs have not all been rendered or qualified.
- **Unavailable as shipped in this configuration** — the four .vfx decal graphs require Visual Effect Graph, absent from the resolved project. This also applies to the graph layer of the indicated prefabs. No project package or renderer changes.
- **Poor fit for the brief** — floor seals, magic circles, shields, tomes, debris, Ice and large area storms would mask the body or imply a different ability. No additional damage, audio, timeline, decal or target scripts are brought into the player.

## Prefab records

| Prefab | Particle systems | Trail renderers | Visual effects |
|---|---:|---:|---:|
| Aura_Wind | 7 | 0 | 1 |
| Buff_Wind | 7 | 0 | 0 |
| Casting_Wind_1 | 5 | 0 | 0 |
| Casting_Wind_2 | 6 | 0 | 0 |
| Explosion_Wind_1 | 6 | 0 | 0 |
| Explosion_Wind_2 | 8 | 0 | 0 |
| Projectile_Wind_1 | 4 | 1 | 0 |
| Projectile_Wind_2 | 5 | 1 | 0 |
| Release_Wind_1 | 4 | 0 | 0 |
| Release_Wind_2 | 5 | 0 | 0 |
| Shield_Wind | 6 | 0 | 0 |
| Spell_Wind_1 | 13 | 0 | 1 |
| Spell_Wind_10 | 9 | 0 | 0 |
| Spell_Wind_11 | 7 | 0 | 0 |
| Spell_Wind_1_Hit | 3 | 0 | 0 |
| Spell_Wind_2 | 45 | 0 | 0 |
| Spell_Wind_3 | 13 | 0 | 0 |
| Spell_Wind_3_Hit | 2 | 0 | 0 |
| Spell_Wind_4 | 6 | 0 | 0 |
| Spell_Wind_5 | 6 | 0 | 0 |
| Spell_Wind_6 | 8 | 0 | 0 |
| Spell_Wind_7 | 8 | 0 | 0 |
| Spell_Wind_7_Hit | 4 | 0 | 0 |
| Spell_Wind_8 | 11 | 0 | 0 |
| Spell_Wind_9 | 12 | 0 | 1 |
| Spell_Wind_9_Hit | 3 | 0 | 0 |
| Tome_Wind | 5 | 0 | 1 |

## .cs (4)

- `Particles/Scripts/RP` — `SP2_VFXDecalAnimator.cs` · `SP2_VFXZoneDecal.cs`
- `Particles/Scripts/Shared` — `SP2_RotateObject.cs` · `SP2_VFX_Tome.cs`

## .fbx (25)

- `Particles/Models` — `Area_LowPoly.fbx` · `Circular_Area_LowPoly.fbx` · `Cone.fbx` · `ExpansiveWave.fbx` · `Ice_Wind.fbx` · `Ice_Wind_2.fbx` · `Ice_Wind_3.fbx` · `Rock 2.fbx` · `Rock_Erosion.fbx` · `SP2_Plane.fbx` · `SP2_Shield.fbx` · `SP2_Sphere.fbx` · `Slash.fbx` · `Spiral 2.fbx` · `Spiral 3.fbx` · `Tome.fbx` · `Trail_Mesh_Polar_Mesh.fbx` · `Wind 2.fbx` · `Wind 3.fbx` · `Wind 4.fbx` · `Wind 5.fbx` · `Wind_6.fbx` · `Wind_Attraction.fbx` · `Wind_Shuriken.fbx` · `Wind_Tornado.fbx`

## .mat (120)

- `Particles/Materials/Ice/Aura` — `Aura_Ice_Wind.mat`
- `Particles/Materials/Ice/Buff` — `Buff_Ice_Wind.mat`
- `Particles/Materials/Ice/Projectiles` — `Projectile_Ice_1_Wind.mat` · `Projectile_Ice_2_Wind.mat` · `Projectile_Ice_2_Wind_Explosion.mat`
- `Particles/Materials/Ice/Spells` — `Ice_Wind 2.mat` · `Ice_Wind 3.mat` · `Ice_Wind 4.mat` · `Ice_Wind 5.mat` · `Ice_Wind 6.mat` · `Ice_Wind.mat`
- `Particles/Materials/Shadow/Buff` — `Buff_Shadow_Wind.mat`
- `Particles/Materials/Shadow/Spells` — `Spell_Shadow_2_Wind.mat` · `Spell_Shadow_3_Wind.mat` · `Spell_Shadow_7_Wind.mat` · `Spell_Shadow_8_Wind.mat`
- `Particles/Materials/Water/Buff` — `Buff_Water_Wind.mat`
- `Particles/Materials/Water/Spells` — `Spell_Water_6_Wind.mat`
- `Particles/Materials/Wind/Aura` — `Aura_Wind.mat` · `Aura_Wind_Expansive Wave.mat` · `Aura_Wind_Glow 2.mat` · `Aura_Wind_Glow.mat` · `Aura_Wind_Intro.mat` · `Aura_Wind_Trails.mat` · `Aura_Wind_Wind.mat`
- `Particles/Materials/Wind/Buff` — `Buff_Wind.mat` · `Buff_Wind_Energy.mat` · `Buff_Wind_Glow 2.mat` · `Buff_Wind_Glow.mat` · `Buff_Wind_Wind.mat`
- `Particles/Materials/Wind/Projectiles` — `P_Wind_Cloud.mat` · `P_Wind_Dust.mat` · `P_Wind_Glow 2.mat` · `P_Wind_Glow.mat` · `Projectile_Wind_1_Air.mat` · `Projectile_Wind_1_Casting.mat` · `Projectile_Wind_1_Explosion.mat` · `Projectile_Wind_1_Impact.mat` · `Projectile_Wind_1_Trail.mat` · `Projectile_Wind_1_Trail_Mesh.mat` · `Projectile_Wind_1_Waves.mat` · `Projectile_Wind_2_Casting Trails.mat` · `Projectile_Wind_2_Casting.mat` · `Projectile_Wind_2_Explosion.mat` · `Projectile_Wind_2_Shuriken.mat` · `Projectile_Wind_2_Shuriken_2D.mat` · `Projectile_Wind_2_Trail.mat` · `Projectile_Wind_2_Waves.mat` · `Projectile_Wind_2_Wind.mat`
- `Particles/Materials/Wind/Shield` — `Shield_Wind.mat` · `Shield_Wind_Cloud.mat` · `Shield_Wind_Expansive Wave.mat` · `Shield_Wind_Glow 2.mat` · `Shield_Wind_Glow.mat` · `Shield_Wind_Wind.mat`
- `Particles/Materials/Wind/Spells` — `Spell_Wind_10_Area Intro.mat` · `Spell_Wind_10_Area.mat` · `Spell_Wind_10_Decal Conjuration.mat` · `Spell_Wind_10_Horizontal Area.mat` · `Spell_Wind_10_Rays.mat` · `Spell_Wind_10_Wind Area.mat` · `Spell_Wind_10_Wind Explosion.mat` · `Spell_Wind_11_Explosion.mat` · `Spell_Wind_11_Glow.mat` · `Spell_Wind_11_Trail.mat` · `Spell_Wind_1_Dust_Hit.mat` · `Spell_Wind_1_Glow.mat` · `Spell_Wind_1_Hit.mat` · `Spell_Wind_1_Tornado A.mat` · `Spell_Wind_1_Tornado B.mat` · `Spell_Wind_1_Tornado C.mat` · `Spell_Wind_1_Tornado_Intro.mat` · `Spell_Wind_1_Wind.mat` · `Spell_Wind_1_Wind_Area Small.mat` · `Spell_Wind_1_Wind_Area Small_Intro.mat` · `Spell_Wind_1_Wind_Area.mat` · `Spell_Wind_2_Expansive Wave.mat` · `Spell_Wind_2_Rocks.mat` · `Spell_Wind_2_Steam_Glow.mat` · `Spell_Wind_2_Wind.mat` · `Spell_Wind_3_Expansive Wave 2D.mat` · `Spell_Wind_3_Expansive Wave_Explosion.mat` · `Spell_Wind_3_Explosion.mat` · `Spell_Wind_3_Wind.mat` · `Spell_Wind_4_Wave.mat` · `Spell_Wind_4_Wind.mat` · `Spell_Wind_5_Cloud.mat` · `Spell_Wind_5_Hit.mat` · `Spell_Wind_5_Slash.mat` · `Spell_Wind_6_Area.mat` · `Spell_Wind_6_Wind.mat` · `Spell_Wind_7_Casting.mat` · `Spell_Wind_7_Hit.mat` · `Spell_Wind_7_Laser.mat` · `Spell_Wind_7_Steam.mat` · `Spell_Wind_7_Wind.mat` · `Spell_Wind_8_Attraction.mat` · `Spell_Wind_8_Cone.mat` · `Spell_Wind_8_Trail.mat` · `Spell_Wind_9_Glow 2.mat` · `Spell_Wind_9_Glow.mat` · `Spell_Wind_9_Hit.mat` · `Spell_Wind_9_Orb Wave.mat` · `Spell_Wind_9_Orb.mat` · `Spell_Wind_9_Wind A.mat` · `Spell_Wind_9_Wind Area.mat` · `Spell_Wind_9_Wind Area_Intro.mat` · `Spell_Wind_9_Wind B.mat` · `Wind_Cloud.mat` · `Wind_Distortion.mat` · `Wind_Dust.mat` · `Wind_Glow 2.mat` · `Wind_Glow.mat` · `Wind_Sparks.mat` · `Wind_Trail.mat`
- `Particles/Materials/Wind/Tome` — `Tome_Wind.mat` · `Tome_Wind_Cloud.mat` · `Tome_Wind_Expansive Wave_2D.mat` · `Tome_Wind_Glow.mat` · `Tome_Wind_Trails.mat`

## .playable (24)

- `Demo/Timelines/Wind/Aura` — `Aura_Wind_Timeline.playable`
- `Demo/Timelines/Wind/Buff` — `Buff_Wind_Timeline.playable`
- `Demo/Timelines/Wind/Projectiles` — `Explosion_Wind_1_Timeline.playable` · `Explosion_Wind_2_Timeline.playable` · `Projectile_Wind_1_Timeline.playable` · `Projectile_Wind_2_Timeline.playable`
- `Demo/Timelines/Wind/Shield` — `Shield_Wind_Timeline.playable`
- `Demo/Timelines/Wind/Spells` — `Spell_Wind_10_Timeline.playable` · `Spell_Wind_11_Timeline.playable` · `Spell_Wind_1_Timeline.playable` · `Spell_Wind_2_Timeline.playable` · `Spell_Wind_3_Timeline.playable` · `Spell_Wind_4_Timeline.playable` · `Spell_Wind_5_Timeline.playable` · `Spell_Wind_6_Timeline.playable` · `Spell_Wind_7_Timeline.playable` · `Spell_Wind_8_Timeline.playable` · `Spell_Wind_9_Timeline.playable`
- `Demo/Timelines/Wind/Tome` — `Tome_Wind_Timeline.playable`
- `Particles/Timelines/Tomes` — `VFX_Tomes_Timeline.playable`
- `Particles/Timelines/Wind/Aura` — `VFX_Aura_Wind_Timeline.playable`
- `Particles/Timelines/Wind/Spells` — `VFX_Spell_Wind_10_Timeline.playable` · `VFX_Spell_Wind_2_Timeline.playable` · `VFX_Spell_Wind_7_Timeline.playable`

## .png (42)

- `Particles/Textures` — `Area 19.png` · `Area.png` · `Aura_Wind.png` · `Bilinear_Gradient_2.png` · `Buff_Wind.png` · `Distortion.png` · `Distortion_Normal.png` · `Expansive Wave 2.png` · `Expansive Wave 2_Normal.png` · `Expansive Wave 5.png` · `Expansive Wave 7.png` · `Expansive Wave 9.png` · `ExpansiveWave.png` · `Glow 2.png` · `Glow.png` · `Ice_Wind_Alpha.png` · `Light_3.png` · `Noise 1.png` · `Noise 2.png` · `Noise 3.png` · `Noise 4.png` · `Noise 7.png` · `Noise 8.png` · `Noise 9.png` · `Shuriken.png` · `Spiral_Alpha.png` · `Tome_Decal.png` · `Trail 2.png` · `Trail.png` · `Wind 2_Alpha.png` · `Wind_Alpha.png` · `Wind_Conjuration.png` · `Wind_Conjuration_Alpha.png` · `Wind_Trail.png` · `Zone 2.png`
- `Particles/Textures/Rock 2` — `Rock 2_Albedo.png` · `Rock 2_Metallic.png` · `Rock 2_Normal.png`
- `Particles/Textures/Tome_Wind` — `Tome_Wind_Albedo.png` · `Tome_Wind_Emission.png` · `Tome_Wind_Metallic.png` · `Tome_Wind_Normal.png`

## .prefab (27)

- `Prefabs/Wind/Aura` — `Aura_Wind.prefab`
- `Prefabs/Wind/Buff` — `Buff_Wind.prefab`
- `Prefabs/Wind/Projectiles` — `Casting_Wind_1.prefab` · `Casting_Wind_2.prefab` · `Explosion_Wind_1.prefab` · `Explosion_Wind_2.prefab` · `Projectile_Wind_1.prefab` · `Projectile_Wind_2.prefab` · `Release_Wind_1.prefab` · `Release_Wind_2.prefab`
- `Prefabs/Wind/Shield` — `Shield_Wind.prefab`
- `Prefabs/Wind/Spells` — `Spell_Wind_1.prefab` · `Spell_Wind_10.prefab` · `Spell_Wind_11.prefab` · `Spell_Wind_1_Hit.prefab` · `Spell_Wind_2.prefab` · `Spell_Wind_3.prefab` · `Spell_Wind_3_Hit.prefab` · `Spell_Wind_4.prefab` · `Spell_Wind_5.prefab` · `Spell_Wind_6.prefab` · `Spell_Wind_7.prefab` · `Spell_Wind_7_Hit.prefab` · `Spell_Wind_8.prefab` · `Spell_Wind_9.prefab` · `Spell_Wind_9_Hit.prefab`
- `Prefabs/Wind/Tome` — `Tome_Wind.prefab`

## .shadergraph (17)

- `Particles/Shaders` — `SP2_VFX_AnimatedMesh.shadergraph` · `SP2_VFX_AnimatedParticle.shadergraph` · `SP2_VFX_AuraDecal.shadergraph` · `SP2_VFX_Cloud.shadergraph` · `SP2_VFX_DecalConjuration.shadergraph` · `SP2_VFX_Distortion.shadergraph` · `SP2_VFX_ExpansiveWave.shadergraph` · `SP2_VFX_Laser.shadergraph` · `SP2_VFX_PolarMesh.shadergraph` · `SP2_VFX_Shield.shadergraph` · `SP2_VFX_SimpleMesh.shadergraph` · `SP2_VFX_SimpleParticle.shadergraph` · `SP2_VFX_SphereArea.shadergraph` · `SP2_VFX_SwirlParticle.shadergraph` · `SP2_VFX_Tomes.shadergraph` · `SP2_VFX_Trail.shadergraph` · `SP2_VFX_Wind.shadergraph`

## .shadersubgraph (9)

- `Particles/Shaders/SubGraphs` — `SP2_AnimatedNoise.shadersubgraph` · `SP2_AnimatedTexture.shadersubgraph` · `SP2_ColorMixing.shadersubgraph` · `SP2_ConjurationMask.shadersubgraph` · `SP2_Dither.shadersubgraph` · `SP2_SimpleAnimatedTexture.shadersubgraph` · `SP2_SoftParticle.shadersubgraph` · `SP2_SquareMask.shadersubgraph` · `SP2_VertexAnimation.shadersubgraph`

## .signal (25)

- `Demo/Signals/Buffs` — `Buff_Exit_Signal.signal` · `Buff_Signal.signal`
- `Demo/Signals/Tomes` — `Tomes_Signal.signal`
- `Demo/Signals/Wind/Aura` — `Aura_Wind_Signal.signal`
- `Demo/Signals/Wind/Projectiles` — `Casting_Wind_1_Signal.signal` · `Casting_Wind_2_Signal.signal` · `Explosion_Wind_1_Signal.signal` · `Explosion_Wind_2_Signal.signal` · `Release_Wind_1_Signal.signal` · `Release_Wind_2_Signal.signal`
- `Demo/Signals/Wind/Shield` — `Shield_Wind_Signal.signal`
- `Demo/Signals/Wind/Spells` — `Spell_Wind_10_Intro_Signal.signal` · `Spell_Wind_10_Signal.signal` · `Spell_Wind_11_Signal.signal` · `Spell_Wind_1_Loop_Signal.signal` · `Spell_Wind_1_Signal.signal` · `Spell_Wind_2_Signal.signal` · `Spell_Wind_3_Explosion_Signal.signal` · `Spell_Wind_3_Signal.signal` · `Spell_Wind_4_Signal.signal` · `Spell_Wind_5_Signal.signal` · `Spell_Wind_6_Signal.signal` · `Spell_Wind_7_Signal.signal` · `Spell_Wind_8_Signal.signal` · `Spell_Wind_9_Signal.signal`

## .vfx (4)

- `Particles/VFXGraphs/Tomes` — `SP2_Tome_Decal.vfx`
- `Particles/VFXGraphs/Wind/Aura` — `SP2_Aura_Wind_Glow_Decal.vfx`
- `Particles/VFXGraphs/Wind/Spells` — `SP2_Spell_Wind_1_Decal.vfx` · `SP2_Spell_Wind_9_Decal.vfx`
