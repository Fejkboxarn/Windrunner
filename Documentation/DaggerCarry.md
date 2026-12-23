# Dagger carry and wind casting

## Controls

Use **Z** or **D-pad Up** during gameplay. Both weapons move together. Rebind ToggleSheathe under Controls. A blocking menu or cutscene owns input while open. Unequipped characters have nothing to move. The existing per-slot dagger loadout saves the player's last choice. Older records default to drawn. Only the preference is saved.

A live AirSlingNodeHealth is the existing damage contract. The controller samples it after a successful paid release, before SlingCommitted. Charging, a traversal-only node and ordinary Air Cast never request weapons. During offensive travel and impact, the attack takes priority over the carry preference. Changing equipment keeps that priority. Cancellation, target loss and launch use the same flow cleanup as traversal. An active SlingImpact can retain the hand pose briefly until its action ends or Impact Recovery runs out.

## Tune the production character

1. Open **Tools → Windrunner → Dagger Arsenal**. Select Training Daggers or Farseer's Daggers. The pair asset Inspector has independent left/right hand and back offsets, Euler rotations in degrees and scale multipliers. Hand positions are relative to the existing palm sockets. Back positions are relative to the Humanoid Chest. Local +Y along the weapon points from the grip to the blade tip. The two depth offsets keep the broad blades apart at the crossing. Check a side view after adjusting either depth.
2. Open **Tools → Windrunner → Animation Authoring Studio V2**. In the action assignments, use DrawDaggers and SheatheDaggers. Assign a non-looping Humanoid shoulder reach to the moving/fallback slot first. Configure context variants, speed, segment, fades, priority, interruption and weighted masks in the existing draft. Review the preview, Undo or Revert unwanted edits, then explicitly save. Keep equipment below gameplay actions in priority and interruptible. The pair's Draw At and Sheathe At are normalized transfer markers. The attack always draws immediately.
3. The installed walk/run equip clips reach toward the waist. The two back-reach slots are deliberately empty, so transfer is immediate. The crossed weapons use the existing render models without new scabbard geometry. The pose still needs artist review for finger closure and extreme shoulder, cape and forearm intersections.
4. CastRelease uses a segment of Buff for grounded poses and Buff_Air in flight. Tune the three contexts in the same Studio. AirCaster > Wind Emission is a player-local offset for charge, burst and the first trail point. The visible trail joins the original projectile path over 75 ms. The swept gameplay path still starts at Cast Origin. No animation event spends resources, applies damage or launches a projectile.
5. In the in-game Arsenal select a pair, choose **Preview hand / back** and rotate the portrait. Previewing changes neither equipment nor the saved preference.

## Disposable acceptance lane

Open **Tools → Windrunner → Acceptance → Play traversal and rewards lane**. This starts StartingWorld with temporary data. Stop Play and launch again to reset. No Zone 01 edits are needed.

1. With Training equipped, press Z twice. Check for one weapon per hand or shoulder and no leftover copies. Sheathe again, sprint, turn, jump and fall. Inspect the crossing, raised and lowered hood, shoulder clearance and landing.
2. Face forward. Hold and release Cast on a floating Air Node while still, running and airborne. Look for a single torso burst and trail, no weapon movement, normal/perfect timing and the expected reward.
3. Press Shift+F6 to reset and stage the traversal sphere, jump, aim and release Sling in its marked window. The daggers should stay on the back. Press Shift+F6 again for the enemy. Aim and hold to charge, then release in the window. Expect hands on commitment through contact, followed by a return to the back. Repeat with weapons drawn.
4. Press F6 during charge or travel to hide the targets. Confirm cancellation restores the selected placement. F6 restores targets. F5 returns to the deck. Check Z is blocked while paused and in the Arsenal. Try both pairs, unequip, then re-equip.
5. In a separate disposable normal save, sheathe, save, return to title and Continue. Check the same pair and placement, and confirm a different slot retains its own preference.

Automated tests use the same lane. SheathedCastTraversalAndOffensiveSling writes disposable camera captures in Logs/weapon-*.png. These are isolated Unity renders and may include marker or particle effects from the lane.
