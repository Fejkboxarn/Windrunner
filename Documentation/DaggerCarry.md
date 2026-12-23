# Dagger carry and wind casting

## Controls

Use **Z** or **D-pad Up** during gameplay. Both weapons move together. Rebind ToggleSheathe under Controls. A blocking menu or cutscene owns input while open. Unequipped characters have nothing to move. The existing per-slot dagger loadout saves the player's last choice. Older records default to drawn. Only the preference is saved.

A live AirSlingNodeHealth is the existing damage contract. The controller samples it after a successful paid release, before SlingCommitted. Charging, a traversal-only node and ordinary Air Cast never request weapons. During offensive travel and impact, the attack takes priority over the carry preference. Changing equipment keeps that priority. Cancellation, target loss and launch use the same flow cleanup as traversal. An active SlingImpact can retain the hand pose briefly until its action ends or Impact Recovery runs out.

## Tune the production character

1. Open **Tools → Windrunner → Dagger Arsenal**. Select Training Daggers or Farseer's Daggers. The pair asset Inspector has independent left/right hand and back offsets, Euler rotations in degrees and scale multipliers. Hand positions are relative to the existing palm sockets. Back positions are relative to the Humanoid Chest. Local +Y along the weapon points from the grip to the blade tip. The two depth offsets keep the broad blades apart at the crossing. Check a side view after adjusting either depth.
2. Open **Tools → Windrunner → Animation Authoring Studio V2**. Preview DrawDaggers and SheatheDaggers. Both use a 1.17 s upper-body sweep based on the rear-view demonstration. The hands close around the handles near the shoulders. Keep Draw At near 0.35 and Sheathe At near 0.60 on the pair, inside the contact interval. Keep these actions interruptible and below attacks in priority. Offensive Sling still draws immediately.
3. The editable Thief_*.anim Humanoid clips live in Assets/WindrunnerProduction/Animation/Generated. The reference motion was keyframed for this rig. No live solver or video files are required. Check the transition at reduced playback speed, particularly with the hood raised and the cape in motion. The existing blades have no separate scabbard geometry.
4. Preview CastCharge and CastRelease for the high right-hand sweep. CastChargeLeft and CastReleaseLeft use a low gather and upward palm snap. Keep those IDs paired. A fresh animation session starts on the right. Only an accepted release animation advances the side. Cancellation or recovery of the held pose keeps the same side. Moving poses compensate for the forward lean. Stationary poses have stronger torso rotation. Charge shares the moving pose in flight and release has its own airborne clip. Keep charge and release above Dash and below Sling in priority. Explicitly save Studio changes. AirCaster > Wind Emission remains the player-local offset for charge, burst and the first trail point. The visible trail joins the original projectile path over 75 ms. No animation event spends resources, applies damage or launches a projectile.
5. In the in-game Arsenal select a pair, choose **Preview hand / back** and rotate the portrait. Previewing changes neither equipment nor the saved preference.

## Held Air Cast

Select **Assets → WindrunnerProduction → Animation → Generated → WindrunnerAnimationProfile** in the Project window. Under **Air Cast presentation**, adjust **Cast Hold Motion** (default 1, range 0–2) for breathing, arm drift and wrist motion. Set it to zero to isolate target tracking. **Cast Yaw Limit** and **Cast Pitch Limit** cap the additional tracking rotation in degrees, defaulting to 25 and 16. The authored gesture and breathing can add their own rotation.

During Play the locked Air Node guides the spine (35%) and chest (65%). The legs and hips keep their locomotion pose. The last direction carries through the first 0.15 seconds of release and then fades. Cancellation unwinds the aim without acquiring a new node. The offsets use scaled time and do not change the projectile. Clip-only previews have no live target. To check the combined pose, hold Cast for several seconds in the acceptance lane, strafe past the node, release and repeat with the opposite hand. Press F6 during a hold to check loss of lock.

## Disposable acceptance lane

Open **Tools → Windrunner → Acceptance → Play traversal and rewards lane**. This starts StartingWorld with temporary data. Stop Play and launch again to reset. No Zone 01 edits are needed.

1. With Training equipped, press Z twice. Check for one weapon per hand or shoulder and no leftover copies. Sheathe again, sprint, turn, jump and fall. Inspect the crossing, raised and lowered hood, shoulder clearance and landing.
2. Face forward. Hold and release Cast on successive floating Air Nodes while still, running, dashing and airborne. Look for alternating arms, a single torso burst and trail, unchanged dagger placement, normal/perfect timing and the expected reward. While holding Dash, check the stride through the shot and the return to Dash presentation afterward.
3. Press Shift+F6 to reset and stage the traversal sphere, jump, aim and release Sling in its marked window. The daggers should stay on the back. Press Shift+F6 again for the enemy. Aim and hold to charge, then release in the window. Expect hands on commitment through contact, followed by a return to the back. Repeat with weapons drawn.
4. Press F6 during charge or travel to hide the targets. Confirm cancellation restores the selected placement. F6 restores targets. F5 returns to the deck. Check Z is blocked while paused and in the Arsenal. Try both pairs, unequip, then re-equip.
5. In a separate disposable normal save, sheathe, save, return to title and Continue. Check the same pair and placement, and confirm a different slot retains its own preference.

Automated tests use the same lane. SheathedCastTraversalAndOffensiveSling writes disposable camera captures in Logs/weapon-*.png. These are isolated Unity renders and may include marker or particle effects from the lane.
