# Dagger carry and wind casting

## Controls

Use **Z** or **D-pad Up** during gameplay. The carry preference applies to both weapons. A dagger already in use completes its throw and catch before returning to the selected placement. Rebind ToggleSheathe under Controls. A blocking menu or cutscene owns input while open. Unequipped characters have nothing to move. The existing per-slot dagger loadout saves the player's last choice. Older records default to drawn. Only the preference is saved.

A live AirSlingNodeHealth is the existing damage contract. The controller samples it after a successful paid release, before SlingCommitted. Charging Air Sling and visiting a traversal-only node leave the carry preference alone. During offensive travel and impact, the attack takes priority over the carry preference. Changing equipment keeps that priority. Cancellation, target loss and launch use the same flow cleanup as traversal. An active SlingImpact can retain the hand pose briefly until its action ends or Impact Recovery runs out.

## Air Node throw and catch

Use the existing Air Cast input with a dagger pair equipped. The target's side relative to the facing character selects the hand at the start of charge. Inside 12 cm of the centre plane the usual alternating hand breaks the tie. The hand stays locked through the throw. If one dagger is away, the free hand can throw the other. While both are away or the Arsenal slot is empty, a press does nothing. Replacing the pair clears its active throws.

With blades on the back, hold Cast to bring the open hand beside the hilt. Both blades stay on the back until release. Canceling leaves them there. On a committed release the hand closes the gap in 50 ms, draws for 125 ms and swings for 105 ms. A tap first allows at least 135 ms from charge start to reach the hilt. A drawn dagger retains the low sideways swing. The original charge, perfect window, aim assist and target are sampled on button release.

The existing AirPulseProjectile component runs the outbound swept hit check using the release snapshot. The equipped model itself spins out from the palm. Only the outbound path can credit a hit. The blade arcs back after contact or the configured flight timeout on a miss. The existing reward timer runs independently of the 235–650 ms return flight. The release clip and arm follow-through fade back to the current idle, running or airborne pose. The receiving hand reaches out in the last 100–155 ms of return, depending on closing speed, and closes on the hilt. A very short return can blend straight into the catch. Press **Z** or **D-pad Up** in flight to change the final placement. The throw does not write a new carry preference.

## Tune the production character

1. Open **Tools → Windrunner → Dagger Arsenal**. Select Training Daggers or Farseer's Daggers. The pair asset Inspector has independent left/right hand and back offsets, Euler rotations in degrees and scale multipliers. Hand positions are relative to the existing palm sockets. Back positions are relative to the Humanoid Chest. Local +Y along the weapon points from the grip to the blade tip. The two depth offsets keep the broad blades apart at the crossing. Check a side view after adjusting either depth.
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
2. Aim at nodes on each side while still, running, dashing and airborne. Try both carry states. Hold while sheathed and check the gap next to the handle. The hand should stay clear of charge spirals. Look for the release burst only as the dagger leaves the palm. Release and look for one spinning blade. At a distant node, the empty arm should settle into the normal stride before reaching out for the catch. Check the final placement. Change carry in mid-flight. Check normal and perfect releases, one reward per hit and a clean return to the Dash stride. Try throwing again before the first blade returns.
3. Press Shift+F6 to reset and stage the traversal sphere, jump, aim and release Sling in its marked window. The daggers should stay on the back. Press Shift+F6 again for the enemy. Aim and hold to charge, then release in the window. Expect hands on commitment through contact, followed by a return to the back. Repeat with weapons drawn.
4. Press F6 during charge or travel to hide the targets. Confirm cancellation restores the selected placement. F6 restores targets. F5 returns to the deck. Check Z is blocked while paused and in the Arsenal. Try both pairs, unequip, then re-equip.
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
