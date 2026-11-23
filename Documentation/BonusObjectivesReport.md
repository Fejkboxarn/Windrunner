# Bonus Objective integration and character experiment retirement

Date: 2026-11-23. Branch: `feature/zone01-world-blockout`.

Historical implementation report for `8ec17f85`. The subsequent [regression cleanup report](BonusObjectiveRegressionReport.md) supersedes the outstanding automated failures below; this document retains the original evidence and scope.

The requested feature is implemented in the normal project. It is not an all-green production acceptance sign-off: wider world tests expose existing authored-route assumptions and a story Cast test failure reproduced without the new scene/catalog additions.

## Preservation and cleanup

- `38cef9d9` preserves the four incoming user edits before any deletion: Zone01, its editable TerrainData, Eyes material and character preview scene.
- `b84502ed` retires the isolated TestingCharacter source, copied shader package, exclusive tools/tests and metadata after verifying the TD copy. The obsolete import harness was subsequently removed; the guarded Unity runner was retained under `Tools/Invoke-WindrunnerValidation.ps1`.
- TD Production remains on its transferred package checkpoint `38fb64c8` with later user edits. Read-only audit found three shaders, seven materials, 38 PNGs, configured prefab, preview tooling, native Inspector and complete serialized dependencies, including installed URP components. No TD files were modified. This is current dependency/configuration verification plus its prior transfer evidence, not a fresh render of the user's subsequent TD material edits.
- All 80 retired GUIDs were checked against retained Windrunner source/serialized text; no external references were found. The shared TCP2 plugin is retained: VampGirl's Top material references the existing `UserMy TCP2 Shader` (GUID `54622491310554d4fac6876bd40d8301`).
- The final world preservation gate permits only the scene and catalog additions. No original scene blocks were removed. Thirty-six blocks were added; only WorldRoot's child list, the player's component list and the Journal binding/anchors changed among existing blocks. TerrainData, height/paint data, roads, foliage, imported assets and original actors remain unchanged relative to the recovery checkpoint.

## Implemented architecture

- Bonus activities are optional `QuestDefinition` records in the existing catalog. The existing `ProgressionService`, `QuestRecord`, occurrence ledger and slot writer remain authoritative.
- Box/sphere regions bind explicitly to a player. Local-space swept segment tests discover activities during fast complete crossings, including rotated boxes. Session-local multi-owner presence supports overlapping regions without storing stale occupancy in saves.
- Default exit hides presentation and preserves progress, suspending outside credit. Continue-outside and reset-current-attempt policies are explicit. Reset does not replay already credited death tickets. Reset with consumed collections is rejected because it would make some activities impossible to finish.
- Kill requirements reuse verified `EnemyProgressionAdapter` facts. Collection uses existing interactions, facts and persistence views. Capture uses existing Pursuit challenge completion. Alternative qualifying IDs, unique targets, parallel requirements, any/all groups and sequential groups are supported.
- `BonusPursuitBinding` is an opt-in lifecycle adapter over PursuitHost, not a motion/capture authority. Bound bonus pursuits cancel eligibility outside preserve regions and restart through existing host methods on reentry/retry. Story pursuit activation semantics are unchanged.
- Completion and reward claims are one durable transaction. Existing unlock rewards feed the existing dagger ownership system. Unsupported XP/numeric reputation configurations are rejected; story chapters and ranks are untouched. Repeatable bonus reward payouts are deliberately not enabled.
- The cinematic-theme bonus HUD has deterministic overlap priority, Journal-based explicit selection, progress, completion and menu/cinematic suppression. Discovery does not change story tracking. Journal lists discovered bonuses separately by detail heading in its existing optional-quest navigation.
- Wayfinder target, angle, state and setting remain unchanged. A measured rendered overlap was corrected with an explicitly bound HUD exclusion rectangle; glyphs move below bonus text while it is displayed. The original three-argument presentation API is retained.
- The authoring window provides five templates, new stable IDs, duplication, stage/requirement editing, existing dagger unlock selection, validation, box/sphere Scene handles, bound region placement and prefab/placeholder collectible placement with Undo. Invalid placeholder IDs and missing targets/volumes are reported.

## Authored examples

`WorldRoot/BonusObjectives — Optional examples` contains **Basin creatures** (three kills using the existing encounter) and **Practice supplies** (three consumable placeholder interactions beside it). Neither grants a fabricated reward or participates in the four-story-quest sequence. Pickups use non-blocking trigger colliders and an existing material. Both groups are movable/removable without terrain changes.

See [designer guide](BonusObjectives.md) for configuration, supported policies and direct Scene Play testing. The native authoring tests cover placement Undo/Redo and catalog save/import. Mouse-driven ergonomics, an authoring-window screenshot and Scene-handle interaction remain manual; desktop control was not used.

## Executed validation

Exact run history, failures and build warnings are in [BonusObjectivesValidation.json](BonusObjectivesValidation.json).

| Check | Actual result |
|---|---|
| Final focused Edit Mode, including authoring, rewards, failure retry and Wayfinder | **48/48 passed** (`bonus-final-edit-08.xml`) |
| Final focused Play Mode, including real PursuitHost area cancellation/reentry, ability adapters, menu overlap and collection/reload | **12/12 passed** (`bonus-final-play-04.xml`) |
| Wider production Edit Mode run | **170/171 passed**; existing additional-route spacing gate failed |
| Wider production Play Mode run | **82/85 passed**; two story Cast-credit tests and the historical eight-node assertion failed |
| Controlled pre-integration scene/catalog story test | Same Cast-credit failure reproduced; integrated files restored byte-for-byte afterward |
| Zone scene/progression/missing-script validation | Passed; four story definitions retained |
| World serialization/content preservation | Passed; exact allowed block/file changes above |
| Windows Development build | Succeeded: 0 errors, 73 warnings, 42.3096404 seconds; details recorded in JSON |
| Standalone D3D11 rendering | Final candidate exit 0; production HUD screenshots inspected; memory-only capture workflow, no real save slots |

The broad runs preceded the final targeted lifecycle/layout refinements; the focused runs and final build cover those refinements. No unexecuted full-suite rerun is represented as passing.

Rendered evidence is under `Logs/BonusObjectives/RenderedRelease`: area entry, simultaneous story/bonus progress, leaving/reentry, collection increments/completion, real moving-target capture increments and completion/reward feedback. Kill facts are explicitly scripted for presentation. Collections and captures call their actual production interaction methods. The capture/reward example exists only in standalone memory and grants a disposable unlock entitlement, not a real playthrough reward. These are automated presentation checks, not manual combat or artistic acceptance. The before-fix overlap is retained under `RenderedFinal`; the corrected view is in `RenderedRelease`.

## Remaining gates and limitations

1. **Story Cast verification is not green.** `FourZoneQuestsUseNpcAbilitiesRetriesAndRealSaveReload` and its cinematic variant fail at “Real Cast projectile must credit the configured activity.” The non-cinematic failure reproduces with the recovery checkpoint's scene and catalog. The exact underlying existing test/gameplay cause is not established; do not claim the four quests fully gameplay-verified from this task.
2. **Existing manual Air Node authoring differs from the old fixture.** There are nineteen nodes, while an old test expects eight. `HillsideRoute (1)` includes measured consecutive hierarchy-order gaps of 53.80, 52.75, 55.56, 174.43 and 64.46 metres versus the old 35m gate. These placements were preserved. Some outdated single-scene-root/count checks were clarified; the actual spacing failure was retained, not silenced.
3. **Manual gameplay acceptance:** real kills while a story quest and bonus overlap; moving-target interception with desired Cast/Sling profiles; death/respawn; preferred-resolution UI readability; Journal selection; save/load completion permanence; and the complete four-story-quest path. No manual pass is assumed.
4. **Authored content and supported limits:** no XP economy, numeric NPC reputation, final collectible art or repeatable bonus payouts were invented. Collection reset is unsupported with the consumed-object policy. Configure retryable Pursuit profiles/challenges for repeated captures; a non-replayable exhausted target cannot supply an arbitrary larger count.
5. **Warnings:** final build details remain in JSON. Existing vendor/project obsolete APIs, particle-mesh Read/Write notices and 165 mesh-collider pre-bake notices remain. No imported source or rendering setting was changed to suppress them. New obsolete object-search calls and the development-build preprocessor warning in the evidence tool were corrected.

## Short manual follow-up

1. Open Zone01 directly and press Play for an unsaved memory session. Find the two labeled groups in the Hierarchy; enter the Basin creatures volume and kill one existing creature. Leave/reenter: the count must remain. With the story hunt accepted, the same death should advance both.
2. Enter Practice supplies and interact with each sphere. Each counts once, disappears after successful persistence, and the third completes the activity. Pause/open Journal/Arsenal: bonus text must hide until the final blocking interface closes.
3. In a disposable slot, complete/save/load/reenter. Completion must remain and no reward should repeat. Production examples intentionally have no reward. Use a disposable authoring copy with an existing dagger entitlement to test unlock presentation.
4. In the Studio, create a capture template, assign an existing configured Pursuit challenge/host and player, bind BonusPursuitBinding and its region, then test escape/retry, exit/reentry and interception. Confirm no capture consumes the target while the bonus cannot receive credit.
5. Exercise the original four NPC quests and manually authored node routes separately. The known automated failures above remain acceptance gates. Test authoring Undo/Redo and Scene handles in disposable content before editing a real activity.

No push, merge, main-branch change, terrain redesign, new combat authority or final story content was introduced.
