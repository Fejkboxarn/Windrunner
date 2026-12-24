# Dagger hands and shared node targets

## Playing

Open Dagger Arsenal with I, D-pad Right or the Pause menu. Pick a hand, inspect a weapon, then use Equip left or Equip right. Both hands applies the whole owned pair. Inspecting a weapon only changes the preview. [Controls and carry](DaggerCarry.md) covers the bindings, the draw timer and the return animation.

| Equipped definition | Stable ID | Node hit | Additional ability |
| --- | --- | --- | --- |
| Standard Daggers (existing Training Daggers asset) | training | Air Cast | None |
| Carnage | carnage | Air Sling | None |
| Farseer's Daggers | farseer | Air Cast | Second Wind |

The left and right slots address the matching physical blades of an owned pair. The same definition can occupy both slots once. Each model is mounted once per definition and side and reused. The temporary Carnage art uses the existing blade proportions, a separate prefab and a red blade material. The icon is shared with Standard pending artwork.

## Persistence and compatibility

- The existing DaggerLoadout owns leftHand and rightHand with an explicit handsInitialized flag. Before first initialization the old equipped ID feeds both slots, including an empty loadout. If a definition is removed or unowned its slot clears. The ownership ledger, other unlocks, sheathing preference, quests and stored reserve survive.
- The Arsenal starter list includes Carnage so both actions are accessible without a new unlock quest. Only Carnage opts into grantOnHandMigration for existing saves. It is added once if missing. The normal starter remains Standard on both hands. An initialized save does not keep receiving starters.
- The former equipped field mirrors identical hands and is empty on a mixed loadout. Use LeftDagger and RightDagger to read slots. Downgrading a mixed save to a pair-only client is unsupported. Flight, charge and temporary placement stay transient.
- Farseer's asset and Second Wind rules are unchanged. The shared active effect, HUD, overflow listener and reserve remain single even with two matching blades. Either hand carrying Farseer's enables the existing effect. The right button no longer grants universal Sling independently of equipment. Pair-wide effects prefer the active definition, left first if both have an active. No second active binding was added.

## Execution

1. PlayerInputReader still reads the existing rebindable actions. DaggerPlayer.Requested selects the ready side once per charge, respects gameplay ownership and checks the pair's NodeAbility. AirCaster and AirSlingController consume only a matching request. Production players with no weapons cannot cast. Prototype fixtures without a DaggerPlayer retain their original control path.
2. Both targeters score the same AirNode registry with their existing targeting rules. AirSlingNode is an empty compatibility subclass retaining the old script GUID. Its landing, presentation and enemy references deserialize into the shared base. Existing prefabs, quest fields and transform overrides need no rewrite. Author a new marker with a single AirNode. Assign an optional target and a safe feet landing point. Without one, the landing defaults to the root plus its top offset. Legacy enemy companions retain their serialized adapter references.
3. Charge quality is sampled on the original release clock. DaggerCast owns the actual equipped blade and its socket transfer. The portable arm pose follows the chosen hand even during another montage. AirPulseProjectile still creates a transient flight component per release. It never clones the equipped weapon.
4. Standard uses the original committed ray, aim assist, speed, swept hit radius, cooldown and delayed reward. Carnage seeks its locked moving target from the departing grip at the configured projectile speed. It requires a hit within the existing lifetime. A highlighted target alone cannot trigger payment or movement.
5. The Sling controller revalidates the target, reachability, landing capsule and resources at contact. Only a paid hit begins the existing Sling delay, curve, impact and launch. The visible outbound flight adds time before this sequence. A target lost before contact costs nothing. An obstruction after commitment can cancel traversal without an invented refund or remote damage. Offensive damage still requires reaching impact. No new root motion or movement writer was introduced.
6. AirflowProgressionAdapter listens for Cast hits. Wind Relay and Pursuit resolve the actual interaction against the authored method flags. Sling objective credit uses NodeImpact, not blade departure. Enemy defeat remains gated on a lethal impact. The existing progression, objective IDs and Wayfinder anchors remain in place.

## Adding content

In Tools > Windrunner > Dagger Arsenal create a pair with a unique, permanent ID. Choose Node Ability in the Inspector, assign both models, offsets, scales, accent and icon. Use the existing unlock ID or register a starter. Opt into the old pair migration only for a deliberate one-time grant. Check the preview and both grips through grounded and airborne actions. Additional weapons can reuse either executor without code changes.

For a new interaction, append an explicit value to NodeAbility without renumbering existing values. Provide its label, targeting and cost checks, bind its executor to the existing hand request and route a validated outbound contact in AirPulseProjectile. Use an explicit miss path, publish the correct gameplay event once and test both hands against both serialized node forms. Keep ability selection out of the marker, mesh and display name.

## Validation on Unity 6000.6.2f1

D3D11 batch runs used the isolated Logs/WindCurrents checkout, the committed Zone 01 and disposable saves. The main working scene was never opened or saved. The local evidence paths below are relative to that checkout. Logs, images and build output are excluded from Git.

- Logs/nodeEdit4.xml passed 95/95 targeted Edit Mode tests including both serialized node forms, weapon assets, grip sampling through assigned animations, migration, ownership, reserve, quest and scene checks. The production zone validator now checks each terrain's collider and data instead of assuming exactly one terrain.
- Logs/nodePlay4.xml passed 48/48 targeted Play Mode tests. Includes simultaneous inputs, rapid alternating blades on the same node, empty aim, low power, occupied landing, target loss, interrupted flight, character deactivation, swaps, jump and spin, recovery, charging across menus, hand-specific aiming, offensive impact, timed sheathing, Relay, Pursuit, four story chapters, bonus objectives, slot copies, reserve failures and the 9-to-13 same-slot reload. Deactivation simulates player loss, not an authored death sequence.
- After the final text layout change, Logs/handsRenderedFinal.xml passed 2/2 repeat Play Mode tests with rendered capture. Logs/DaggerHands/Motion.png is a slowed four-way comparison in the disposable lane. Each row uses the same marker for both abilities. On the former Air marker the left Standard hit once and the left Carnage paid 5 AirPower at contact and launched once. The former Sling marker gave the same results on the right. A separate mixed right Carnage run also launched once. No Carnage run issued Cast credit. The models left the correct side, returned to the equipped socket and no active flight object remained. The mixed Arsenal preview is in Logs/ProductionMigration/dagger-mixed-639336704910733626.png.
- StandaloneWindows64 Development build, all four enabled scenes, succeeded in 48.67 seconds with 0 errors and 89 warnings. Logs/UIArt/UIArtwork-20261224-005514-build.json contains 65 shader warnings, 18 C# warnings, a Polyart analyzer warning, two stripped debug shaders, mesh read/write and pre-baking warnings, and one FEEL Cinemachine warning. Shadow_Dagger is included in the particle renderer warning. The new Carnage prefab has no particle renderer. No C# warnings were attributed to the changed files. The build's scene validation passed four story quests and two bonus regions. The standalone executable was not playtested.
- This is targeted coverage. A wider exploratory run and the comparison before node consolidation (Logs/nodeEdit2.xml and Logs/nodeBaseline.xml) exposed two additional Zone01VolumeTests failures. NativeRegionsProfilesAndCameraBindings expects an active global region and RenderRegionalFallbackAndDisabledComparisons reports inactive Woodland. They are outside the 95-test selection. No volume settings changed. The previous multiple-terrain validator failures from those same runs are covered and pass in nodeEdit4.

Manual acceptance should check the live authored scene, both mouse and rebound controller throws, and fast direction changes during a close-range throw. Test a new game and an older mixed progression slot. Confirm a Sling-only objective ignores a Standard hit, then connect with Carnage. The validator reports five existing HillsideRoute (1) gaps above 35 m, including one around 174 m. The test lane proves the interactions, not that every authored route can be traversed end-to-end. No range, placement or world edits were made.
