# UI Art Authoring in the world-building checkout

Integrated on feature/zone01-world-blockout from source checkpoints 1121959a and f9bd965b using cherry-pick -x. Destination commits: 6b4abf48 and 3c4e6a22. Both source commits descend directly from destination baseline 1cd9f91e; no conflicts or compatibility adaptations were required. All 89 source-changed files, including metadata, tests and annotated references, were transferred. No movement, acquisition, charge/release rules, quest definitions, world scene or imported assets are changed by these commits.

The eight pre-existing user-modified/untracked world-building files remain uncommitted and are excluded from integration commits. A byte-for-byte backup and SHA-256 manifest are retained locally under Logs/UIArtIntegration/PreservedUserWork and user-work.json. A clean integration checkpoint does not imply discarding or committing that user work.

## Replace the Main Menu background

1. Exit Play Mode. Import a PNG into Assets/Windrunner/UI/ArtistAssets/MainMenu. Use 1920x1080 or 2560x1440 for a 16:9 background; keep text separate.
2. Select the PNG in Project, then Tools > Windrunner > UI Artwork > Prepare Selected Artist PNGs. Inspect alpha and size in the Texture Inspector. Click Apply if you change import settings.
3. Choose Tools > Windrunner > UI Artwork > Select Configuration. Expand Entries and find MainMenu / Background / Normal. Assign the imported Sprite; use white Tint to preserve its colors. If an entry does not exist, add an array element with those values rather than creating a duplicate.
4. Save the configuration deliberately. Open the existing MainMenu scene and enter Play Mode. Check the title, navigation and save-summary text against the background at 720p, 1080p and 1440p.
5. Stop Play Mode. Clear the Sprite to return to the existing theme background; Undo restores your assignment. Persistent presentation assets are intentionally read-only during Play Mode.

## Replace button artwork

1. Import standalone transparent PNGs below ArtistAssets/Shared. Prepare them using the same command. In Sprite Editor set borders around fixed corners, then Apply. Suggested export: 1264x116 for the nominal 632x58 logical row; wrapped rows can be taller.
2. In Configuration, assign Shared / Button / Normal and enable Sliced. This supplies the shared button family. Use MainMenu / Button instead for an override confined to the title menu.
3. Add matching Focused, Pressed and Disabled entries if delivered. Missing states inherit Normal. Keep labels out of the PNG; existing text remains dynamic. Use Selection for the separate menu focus accent.
4. Test keyboard/controller focus, Continue's disabled state with no disposable save, and Settings/Back navigation. Shared artwork reaches Journal controls too, so use standalone full-texture sprites for these GUIStyle consumers. IMGUI controls retain native dimming and do not consume per-entry UI materials/tints.
5. Clear only the override to inherit Shared. Clear Shared to return to the original procedural appearance. Use Undo for an Edit Mode comparison; never replace production save data to test the artwork.

## Replace Air Sling and enemy targeting artwork

1. Import centered transparent 256x256 or 512x512 sprites into ArtistAssets/Targeting; use the same canvas/pivot for target, charge ring, perfect landmark and flash. Prepare Selected Artist PNGs. Keep these unsliced.
2. In Configuration assign AirSling / Target / Normal. Add AirSling / Charge / Charging, PerfectWindow / Normal and PerfectFlash / Perfect for the other layers. Optional Target / Charging and Target / Perfect provide state-specific silhouettes.
3. Assign SlingEnemy / Target / Normal for a separate Health-bound compatible enemy silhouette. Missing enemy layers inherit AirSling. AirCast similarly inherits AirNode; neither changes target eligibility.
4. Scale and Offset affect presentation only. Leave Material empty unless an appropriate UI material has been supplied. Tint controls color/opacity. The ring compression and perfect flash continue following the existing ability clocks.
5. Choose Tools > Windrunner > Acceptance > Play traversal and rewards lane (see ManualAcceptanceGuide.md and AcceptanceFollowup.md), acquire a Sling node/enemy, charge, release and check perfect feedback. Open blocking menus, destroy/lose a target and reacquire it. No permanent center crosshair should appear; target visuals disappear when no valid target is selected.
6. Clear each Sprite to compare the original layer. Do not alter gameplay timing profiles to compensate for artwork. Cast retains its truthful procedural tolerance-width band beneath the optional landmark.

## Artist handoff and limitations

Give the artist ArtistHandoff.md plus AnnotatedGuide.html and the entire References directory. Existing captures show actual menu/HUD/targeting replacements; cyan graphics are diagnostic, not final artwork. The production configuration is intentionally unassigned so appearance stays unchanged until explicit assignment. Wayfinder supports floating Icon/Arrow only, not a panel. Unsupported target states are hidden rather than represented by fabricated indicators.

Validation evidence for this destination is recorded in IntegrationValidation.json. Historical source-worktree results remain in Validation.json. Windows builds, standalone startup and unrelated shader suites are omitted for this initial integration. Final delivered-art contrast, artist import ergonomics and manual gameplay acceptance remain separate; no desktop control is performed.

## Historical initial destination validation (2026-11-26)

- Unity 6000.6.2f1 compilation and focused Edit Mode: 13/13 passed.
- Focused Play Mode: 6/7 passed. Passed cases cover menu artwork/focus/keyboard/controller, resource display/fallback, target category/state layers, modal/destroy/reacquire/reload lifecycle, and real-input Cast/Sling perfect-event ordering.
- The four-story Journal/Wayfinder wrapper failed before its UI assertions at first NPC use. Diagnostic rerun and original-placeholder control both report player (0,275.79,4), NPC (0,19.10,7), outside interaction range 7. This test fixture samples current terrain for its player placement; the original interaction rules and NPC content are unchanged by the UI integration. The test is not skipped or weakened; its assertion now reports the exact rejection. Full current-world quest/UI walkthrough acceptance remains blocked by this authored layout mismatch. The historical source-worktree pass does not count as a destination pass.
- All eight pre-existing user files remain byte-identical. Source UI commits transfer unchanged; the only subsequent C# change is the diagnostic assertion message. Serialized preservation results are in IntegrationValidation.json.
- No Windows build, standalone startup or unrelated shader suite was run. No desktop control, push or merge. Existing artist references remain available; they depict the validated source fixture, not an assertion that the current authored layout passes all story flows.

## Terrain blocker correction

The initial 257 m diagnosis above is superseded by [TerrainFixtureFix.md](TerrainFixtureFix.md). The test sampled a newly added, unrelated Terrain.activeTerrain tile outside its bounds. Correct positional terrain selection reports the real spawn/NPC surface at Y=18.00403; no production relocation is required by that failure. Exact reruns are recorded in TerrainFixtureValidation.json.
