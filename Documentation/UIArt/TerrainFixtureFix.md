# UI artwork Play Mode terrain fixture correction

Continued from 0234fa91 on feature/zone01-world-blockout. No production runtime or authored world assets were changed.

## Reproduction and actual cause

The exact failure was MainMenuFlowTests.UIArtJournalAndWayfinderPreserveFourStoriesAndBonuses, inside FourZoneQuestsUseNpcAbilitiesRetriesAndRealSaveReload at its first NPC interaction. The unchanged test reproduced: player (0,275.79,4), NPC (0,19.10,7), range 7 m.

The earlier integration report attributed this to authored elevation. The new read-only scene audit disproves that interpretation: Terrain.activeTerrain selected the additional tile Terrain_(1024.00, 0.00, -1024.00), which does not contain the spawn/NPC coordinates. SampleHeight clamped those out-of-bounds coordinates to that unrelated tile's edge. The test's Approach and Place helpers were using this scene-wide singleton, not the terrain under their test placement.

Actual production bindings before any test relocation:

- Production player and PlayerSession arrival: (0,18.15,0).
- Terrain under arrival: Central basin, surface Y approximately 18.00403.
- NPC: (0,19.10,7), surface beneath it also Y approximately 18.00403.
- The intended approach point (0,*,4) has the same ground height.

PlayerSession still places the player at its authored arrival; it does not use this test helper. There is no evidence of a 257 m spawn/NPC terrain mismatch or inaccessible NPC from this measurement. No production placement correction is warranted by this failure. Broader artistic/traversal acceptance remains manual.

## Correction

Both existing test-only positioning helpers now resolve the enabled terrain whose X/Z bounds contain the desired placement and add that terrain's world Y offset. They still move only the disposable test player, preserving CharacterController disable/enable, Physics.SyncTransforms and original offsets. A missing or overlapping tile fails explicitly instead of silently selecting arbitrary ground. Shared edges use half-open bounds.

UIArtWorldFixture scopes a read-only sceneLoaded audit across the real save/load cycle and unsubscribes through IDisposable. It does not create production objects, replace TerrainData, move NPCs or change geometry. An initial disposable flat-ground experiment failed the bonus qualification assertion and was removed; it is not the final implementation. Every original quest, reward, movement, projectile, save/reload, timing and UI assertion remains enabled.

A new disposable two-terrain test verifies coordinate-based selection, different terrain Y offsets/heights, shared edges, missing terrain and overlapping-terrain rejection. It destroys all temporary TerrainData/GameObjects in finally. This makes ongoing tile additions independent of arbitrary Terrain.activeTerrain selection without pretending genuine missing-ground authoring problems pass.

## Validation

Exact executions and preservation results are in TerrainFixtureValidation.json. The source-worktree and earlier integration evidence remain historical; this report supersedes their unresolved terrain-blocker diagnosis. No Windows build, broad shader suite or desktop control was used. Eight uncommitted authored files are protected by pre/post SHA-256 checks and remain outside the checkpoint.

Final results: compilation and focused Edit Mode 13/13 passed; complete relevant UI Art Play Mode 8/8 passed (original seven plus the multi-tile test). All eight user files are byte-identical. 27 UI/test metadata GUIDs checked; all 998 local Zone 01 references resolve; checked scene/catalog/theme/art-configuration asset GUIDs resolve. Final captures: Logs/UIArt/Captures/639312798631248170; the Journal render was inspected. No import-side-effect restoration was needed.
