# Dagger carry and wind casting

## Controls

Use **Z** or **D-pad Up** during gameplay. The carry preference applies to both weapons. A dagger already in use completes its throw and catch before returning to the selected placement. Rebind ToggleSheathe under Controls. A blocking menu or cutscene owns input while open. Unequipped characters have nothing to move. The existing per-slot dagger loadout saves the player's last choice. Older records default to drawn. Only the preference is saved.

The controller samples AirSlingNodeHealth when Carnage is released and payment succeeds. Only equipped Carnage blades draw automatically. With two Carnage blades both draw. In a mixed loadout, a sheathed Standard or Farseer's blade stays on the back and still uses its overhead throw and return. A blade already drawn manually stays in hand. An offensive Sling draws Carnage immediately through impact. A traversal-only Sling leaves the carry alone until launch. Either successful launch keeps Carnage out for **Sling Draw Seconds** on the player's **Dagger Player** component (default 8). Every launch restarts that interval. Pausing freezes it. A cancelled attempt does not restart or discard an earlier countdown. Set zero to disable the timed hold.

The timer applies only to Carnage normally worn on the back. Press Z or D-pad Up to put a temporary draw away early. The timer never writes the slot. On expiry the regular sheathing action starts once gameplay input is available and any active Sling, throw or catch has finished. The automatic transfer uses Carnage's Sheathe At marker. Removing the last Carnage blade or disabling the player clears the temporary state.

## Air Node throw and catch

Open **Dagger Arsenal** with **I** or **D-pad Right**. Select **Left hand**, **Right hand** or **Both hands**, preview an owned definition, then equip. A matched pair uses two physical blades from one entitlement. On a new game both slots start with Standard Daggers. To reproduce the old mouse layout, leave Standard on the left and equip Carnage on the right.

| Default input | Slot | Internal action kept for old rebinds |
| --- | --- | --- |
| LMB or left trigger | Left | Cast |
| RMB or right shoulder | Right | Sling |

Hold and release the chosen hand on a reachable node. Standard triggers Air Cast. Carnage triggers Air Sling directly on release. The blade stays attached. Farseer's Daggers retain their ordinary throw and shared Second Wind activation (**R** or **D-pad Left**). To use both Second Wind and Sling, equip Farseer's in one hand and Carnage in the other. The right button now uses the right-hand weapon even when it has no Sling. Controls lists Left dagger and Right dagger.

A charge locks its hand. For simultaneous presses the available left hand wins. A busy hand cannot borrow the other weapon. Two Standard flights may overlap, subject to the node's normal cooldown. With Standard and Carnage equipped, you can hold Carnage as Standard releases or while it flies back. Only one hand charges at a time. Sling blocks new throws until it ends. An empty slot does nothing. Changing equipment cancels charging and pending flights. See [hand equipment and node interactions](DaggerNodeInteractions.md) for the target UI, release rules and save migration.

With Standard or Farseer's on the back, hold the chosen throw input to bring the open hand beside the hilt. The throwing blade stays on the back until release. Canceling leaves them there. On a committed release the hand closes the gap in 50 ms, draws for 125 ms and swings for 105 ms. A tap first allows at least 135 ms from charge start to reach the hilt. A drawn dagger retains the low sideways swing. The original charge, perfect window, aim assist and target are sampled on button release.

For Standard and Farseer’s, the existing AirPulseProjectile component runs the outbound swept hit check using the release snapshot. The visible blade starts at the animated grip when it opens and arcs toward the committed ray at the locked node's depth. This allows for movement during the wind-up. It continues along the ray on a miss. Only the outbound path can credit a hit. The blade arcs back after contact or the configured flight timeout on a miss. The existing reward timer runs independently of the 235–650 ms return flight. The release clip and arm follow-through fade back to the current idle, running or airborne pose. The receiving hand reaches out in the last 100–155 ms of return, depending on closing speed, and closes on the hilt. A very short return can blend straight into the catch. Press **Z** or **D-pad Up** in flight to change the final placement. The throw does not write a new carry preference.

## Tune the production character

1. Open **Tools → Windrunner → Dagger Arsenal**. Select Standard Daggers, Carnage or Farseer's Daggers. The pair asset Inspector has independent left/right hand and back offsets, Euler rotations in degrees and scale multipliers. Hand positions are relative to the existing palm sockets. Back positions are relative to the Humanoid Chest. Local +Y along the weapon points from the grip to the blade tip. The two depth offsets keep the broad blades apart at the crossing. Check a side view after adjusting either depth.
2. Open **Tools → Windrunner → Animation Authoring Studio V2**. Preview DrawDaggers and SheatheDaggers. Both use a 1.17 s upper-body sweep based on the rear-view demonstration. The hands close around the handles near the shoulders. Keep Draw At near 0.35 and Sheathe At near 0.60 on the pair, inside the contact interval. Keep these actions interruptible and below attacks in priority. Offensive Sling still draws immediately.
3. The editable Thief_*.anim Humanoid clips live in Assets/WindrunnerProduction/Animation/Generated. The live throw uses DaggerCast for phase timing and the existing portable animation graph for the arm and hand pose. DaggerArmPose aims the blade across the palm and allows the forearm to carry the grip. DaggerCast matches the back mount by turning the model about its hilt at pickup. The equipment offsets for ordinary carry remain on the pair. Check shoulder clearance with both hood states. The existing blades have no separate scabbard geometry.
4. Preview CastCharge and CastRelease or CastChargeLeft and CastReleaseLeft for the underlying clips. Keep the IDs paired and their priority above Dash and below Sling. Clip preview omits the equipment and target. Inspect the final pose in Play Mode. Legs and root remain under locomotion control. No animation event spends resources or applies hits.
5. In the in-game Arsenal select a pair, choose **Preview hand / back** and rotate the portrait. Previewing changes neither equipment nor the saved preference.

## Held Air Cast

Select **Assets → WindrunnerProduction → Animation → Generated → WindrunnerAnimationProfile** in the Project window. Under **Air Cast presentation**, adjust **Cast Hold Motion** (default 1, range 0–2) for breathing, arm drift and wrist motion. Set it to zero to isolate target tracking. **Cast Yaw Limit** and **Cast Pitch Limit** cap the additional tracking rotation in degrees, defaulting to 25 and 16. The authored gesture and breathing can add their own rotation.

During Play the locked Air Node guides the spine (35%) and chest (65%). The legs and hips keep their locomotion pose. The last direction carries through the first 0.15 seconds of release and then fades. Cancellation unwinds the aim without acquiring a new node. The offsets use scaled time and do not change the projectile. Clip-only previews have no live target. To check the combined pose, hold Cast for several seconds in the acceptance lane, strafe past the node, release and repeat with the opposite hand. Press F6 during a hold to check loss of lock.

## Disposable acceptance lane

Open **Tools → Windrunner → Acceptance → Play traversal and rewards lane**. This starts StartingWorld with temporary data. Stop Play and launch again to reset. No Zone 01 edits are needed.

1. With Training equipped, press Z twice. Check for one weapon per hand or shoulder and no leftover copies. Sheathe again, sprint, turn, jump and fall. Inspect the crossing, raised and lowered hood, shoulder clearance and landing.
2. Aim at nodes on each side while still, running, dashing and airborne. Try both carry states. Hold while sheathed and check the gap next to the handle. The hand should stay clear of charge spirals. Release and look for one spinning blade without a burst. Sprint toward a node on either side and check for continuous travel from the hand through impact. At a distant node, the empty arm should settle into the normal stride before reaching out for the catch. Check the final placement. Change carry in mid-flight. Check normal and perfect releases, one reward per hit and a clean return to the Dash stride. Try throwing again before the first blade returns.
3. Press Shift+F6 to stage the traversal sphere, jump, aim and release Sling in its marked window. Check that the daggers draw at launch. Within eight seconds stage the enemy with Shift+F6 and repeat. Keep the daggers in hand through contact. Pause, resume and wait eight gameplay seconds from the latest launch. Confirm the normal back transfer. Repeat with weapons drawn manually and verify they remain drawn.
4. Press F6 during charge or travel to hide the targets. Confirm cancellation respects the selected placement and any previous launch timer. F6 restores targets. F5 returns to the deck. Check Z is blocked while paused and in the Arsenal. Try both pairs, unequip, then re-equip.
5. In a separate disposable normal save, sheathe, save, return to title and Continue. Check the same pair and placement, and confirm a different slot retains its own preference.

Automated tests use the same lane. SheathedCastTraversalAndOffensiveSling writes disposable camera captures in Logs/weapon-*.png. These are isolated Unity renders and may include marker or particle effects from the lane.

## Initial throw validation before the charge and catch adjustment

Unity 6000.6.2f1 in the isolated WindCurrents checkout passed 52/52 selected Edit Mode tests (dagger rules, action playback, production regressions and wind) and 25/25 selected Play Mode tests (abilities, four story quests, Arsenal, movement, wind and throws). Local results are under Logs/throwEdit.xml and Logs/throwPlay.xml in that checkout. DaggerSideDrawThrowAndRecall uses the real input, player and a temporary Air Node. Set WINDRUNNER_CAPTURE_THROW=1 for the paired views. The temporary target has no art.

At a fixed 60 Hz the right drawn and left sheathed captures caught at frame indices 52 and 51 after release, each with a single impact. The moving carry change caught at 47, with the blade staying in hand. Destroying the target gave zero impacts and a catch at 137. The test also covers canceled draw, a second throw with the other hand, blocking a third, pause and equipment replacement.

Review hood and cloak clearance, quick turns, dagger scale and catch timing in the actual level. These targeted checks did not include a standalone build or full project suite.

## Sheathed charge and recovery validation

Unity 6000.6.2f1 in the isolated WindCurrents checkout passed 24/24 selected Edit Mode checks (Logs/poiseEdit.xml) and 28/28 selected Play Mode checks (Logs/poisePlay.xml). Three animation context tests initially requested the right clip after diagonal input left the character facing across the ledge. The disposable fixture now walks forward before resetting and supplies one explicit right-side target. It checks the back draw through a flip interruption and the same release through the transition off the ledge.

At 60 Hz in the 15 m lane the left grip hovered 10.8 cm from the hilt and closed to 4 mm at transfer. The idle tests measured 20 frames near rest with the sheathed start and 21 with the drawn start before the catch. Both produced a single impact. The moving carry toggle also produced one impact and the removed target produced none. The paired Unity capture is local at Logs/DaggerPoise/Motion.png. Check the feel of the additional 175 ms between a held sheathed release and the start of the swing during live traversal. No full suite or Windows build for this adjustment.

## Clear hand and wrist validation

On the original sheathed left throw the back mount forced the wrist around the hilt. The forearm-to-palm angle was 104.9 degrees while charging. During extension the requested blade direction crossed the forearm, producing a 154.2 degree change in blade rotation in one 60 Hz frame (Logs/gripBefore.log). With the corrected grip and outside draw, the matching left capture measured 4.7 degrees at hold and a maximum 49.8 degree blade step through draw and strike. The right hold measured 13.4 degrees with a maximum 55.6 degree step. Both had zero hand charge geometry, and the release burst and impacts still played. Local slow-motion comparison in Logs/DaggerPickup/Motion.png.

Unity 6000.6.2f1 in the isolated WindCurrents checkout passed 31/31 selected Edit Mode checks (Logs/gripEdit.xml) and 8/8 selected Play Mode checks (Logs/gripVerify.xml). An initial sprint assertion measured only 0.214 m of travel in 21 frames. Under perfect slowdown that window ended 0.109 game seconds into the draw. The test now requires departure within a bounded interval and measures through departure. Sprint reached 0.753 m at 0.307 s against the same 0.22 m threshold. No gameplay timing settings changed. Inspect hilt clearance during sharp turns and with the hood raised in live gameplay. No full suite or standalone build for this adjustment.

## Overhead draw and tilted serve

A sheathed throw draws the hilt up first. The blade leaves the back angle independently of the hand position, turns over a bent elbow and follows the shoulder forward. A drawn throw starts behind the hip and sweeps up and across the chest. The portable animation job shares the capped shoulder turn across the spine and chest. Both throws inherit the final grip rotation at departure. The spin plane follows the blade tip and locked shot direction. The hand now follows through for another 25 ms before completing its blend back to locomotion. The charge, hit and return clocks are unchanged.

Use **WINDRUNNER_CAPTURE_THROW=1** and **WINDRUNNER_CAPTURE_WIND=1** with the rendered Play Mode test **DaggerSideDrawThrowAndRecall** to record both strokes. Compare the seq-style frames and the WindGame camera in the isolated checkout's Logs folder. The test samples at 60 Hz. At the first in-flight sample it checks the last hand-relative rotation directly because the projectile detaches in Update before the next portable pose. The next five samples measure free spin.

At 60 Hz the largest stationary blade turn before departure fell from 49.8° left and 55.6° right (Logs/serveBase.log) to 24.4° on both back draws. The drawn serves measured 27.7° left and 27.3° right. Both back draws peaked 52 cm above the throwing shoulder. The serves followed through 43–44 cm across the shoulder line. Free spin peaked at 19.2° per frame in all six trials. One early test counted the last held frame as free spin (Logs/serve03.log). The corrected test separately requires departure within 0.5° of the final grip, checks that last held step and verifies the subsequent spin.

Unity 6000.6.2f1, isolated WindCurrents checkout, D3D11. Passed 8/8 selected Play Mode (Logs/servePlay.xml) and 31/31 selected Edit Mode (Logs/serveEdit.xml). The test lane recorded one impact per valid throw, none on a miss, and 20–21 frames near rest before the stationary catches. Local comparisons are Logs/DaggerServe/Motion.png and Logs/DaggerServeSlow/Motion.png. Sheathed is on the left in both. Check the feel while turning sharply and with the hood up in live play. No full suite or Windows build for this animation change.

## Airborne charge and throw priority

Open **Tools > Windrunner > Dagger Animation Blends** for [per-action movement and carry tuning](AnimationStudioV2.md). The player keeps the selected hand through a jump or the reward spin. The portable graph retains the full-body action underneath the final arm pose. The solver follows the animated torso during spins. Equipped throws no longer emit a hand burst, including through the legacy fallback. The node impact, surface wind and non-dagger wind preview are unchanged.

The prior spin veto left up to 0.855 m between hand and hilt and caused a 116.9° pickup step in the 60 Hz traversal lane (Logs/prioritySpinBase.log). Removing only the veto still inverted the wrist when the torso spun past the world-space elbow target. With the torso frame, left and right sheathed throws held hover gaps up to 0.107 and 0.115 m, with 0.001 and 0.008 m gaps on pickup. Both drawn throws and both back draws hit once during a jump with the production Flip feedback event injected while charging. The largest torso-relative blade step across the four spins was 26.5°. The largest world-space step was 64.8° including the character's rapid rotation. The plain jump retained its charge pose. A perfect slowdown could leave the test at 0.293 game seconds after 60 frames. The watchdog now allows 96 frames while enforcing departure within the original 0.36 game seconds.

Unity 6000.6.2f1 with D3D11 in the isolated WindCurrents checkout passed 9/9 targeted Play Mode tests (Logs/priorityFinal.xml) and 41/41 targeted Edit Mode tests (Logs/blendVerified.xml). The latter includes draft isolation, actual hand sampling, motion and carry separation, a disposable animation module save/reload and Studio rendering. Local evidence is in Logs/DaggerSpin/Motion.png and Logs/ProductionMigration/dagger-blends.png. The pictured draft values are examples. No production profile was saved. Manual checks remain for live chaining through the reward spin, sharp turns, and mouse-driven tuning. No standalone build or full project suite for this change.

## Sling timer and fast throws

The old display blended the departing hand into a swept projectile starting at the earlier button release over 0.12 s. At 15 m/s the 0.28 s back draw alone lets the player cover 4.2 m. In the same short-range test before and after the change, the smallest step toward the node improved from -0.177 m to +0.118 m. Both runs observed seven pre-impact samples and one hit (Logs/sprintBase.log and Logs/sprintA.log). Hit detection, aim assist, reward timing and the catch path are unchanged.

The final regression isolates one stationary node at a time and asserts the exact lock. In the rendered 15 m/s test with nodes 2.5 m either side and 19 m ahead of the start, every outbound step advanced toward the node over 17 sampled frames per side. The smallest advances were 0.229 m left and 0.221 m right. Each throw hit once. After a successful attack and a traversal launch, the sheathing action began 8.009 gameplay seconds after the second launch, including a separate pause check. See Logs/sprintSides.xml and Logs/DaggerSprintFlight.png in the isolated WindCurrents checkout.

Unity 6000.6.2f1 with D3D11 passed 42/42 targeted Edit Mode tests (Logs/slingFlightEdit.xml) and 9/9 targeted Play Mode tests (Logs/slingFlightFinal.xml). No scene, prefab or profile edits. Manual checks remain for fast direction changes and passing a node before the hand opens. No full suite or standalone build for these changes.

## Carnage-only automatic draw validation

The two new socket checks failed with the original pair-wide draw (Logs/selectDrawBaseline.xml). In the isolated WindCurrents checkout, Unity 6000.6.2f1 D3D11 passed 2/2 focused Play Mode cases (Logs/selectDrawFirst.xml), 5/5 additional Play Mode cases (Logs/selectDrawPlay.xml) and 25/25 Edit Mode cases including serialized references (Logs/selectDrawEdit.xml).

The production player kept Standard on its own back socket during the attack and impact. Both mixed hand arrangements threw Standard from the back and restored it there while Carnage stayed in hand. The checks include Farseer substitution, dual Carnage, pause, manual carry and the second launch restarting the timer. Sheathing began 8.009 gameplay seconds after that launch. The portable graph retains the existing shared locomotion stance and transfer gesture. Manually check the empty hand during the gesture from the gameplay camera. No standalone build.

## Dagger size and run preview

Standard, Carnage and Farseer's use a uniform 0.75 root scale on their display prefabs. The hand and back socket multipliers stay at 1. Changing them to 0.75 as well would shrink the blades twice. Gameplay hits and throw speeds are independent of model scale.

For forward running open **Tools → Windrunner → Animation Authoring Studio V2**. In **Assignment & tuning → Destination**, choose **Ground → MoveForward** (Run_Fast_Loop). Under **Timing & Speed** adjust **Base speed ×** from 1.0, compare **Unsaved draft** with **Saved production**, then **Save** or **Revert**. Other directions have separate assignments. Check diagonal blends and foot contact in **Test draft in lane** before saving.

Unity 6000.6.2f1 in Logs/WindCurrents passed 27/27 targeted Edit Mode tests (Logs/daggerSizeEdit.xml) and 3/3 Play Mode tests (Logs/daggerSizePlay.xml) including Arsenal, recall, mixed carry and Sling. Only the three root scale lines changed in the prefab data. Check the smaller silhouette in gameplay. Animation settings remain unchanged.

## Sprint carry transfer

Hold W + Left Shift on level ground with AirPower. Press Z, keep sprinting until the reach finishes and press Z again. The hands should reach the grips before the blades move between back and hand. Releasing and reapplying sprint during the reach should leave the transfer in progress.

The looping AirDash presentation (priority 15) previously rejected both equipment clips (priority 1), which caused immediate attachment fallback. The animation session lets these two clips take over the interruptible sprint pose. The bridge restores the loop only if the dash is still active. The gameplay dash, authored transfer markers, locomotion settings and combat priorities are unchanged.

Unity 6000.6.2f1 in the isolated WindCurrents checkout reproduced both failures (Logs/sprintCarryBefore.xml). Targeted checks passed 17/17 Edit Mode (Logs/sprintCarryEdit.xml) and 6/6 Play Mode (Logs/sprintCarryFinal.xml). The rendered lane run (Logs/sprintCarryGround.xml, 2/2 overlapping tests) used a copy of the current 0.85x forward speed and a wider disposable deck. Both grounded handoffs reached full pose weight at 15 m/s. Left/right grip gaps measured 1.0/3.0 cm drawing and 1.1/3.1 cm sheathing. Inspect the authored blade angles and cloak clearance during turns manually.
