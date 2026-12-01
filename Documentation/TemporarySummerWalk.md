# Temporary summer walkaround

Open Tools > Windrunner > Temporary > Open Summer Walkaround, then press Play.
Scene: Assets/TempSummerWalk/Summer_Playable.unity.
Uses the existing production player, orbit camera, input and services in a copied TriForge summer scene. Spawn is on clear terrain near the original demo camera. Direct play has no active save slot.
Original summer scene, Zone 01, shared environment assets and build settings are unchanged. This is a throwaway walkaround, not a new production level.
Validation: Unity compilation and scene save/reopen succeeded; temp-summer-walk-smoke-03 passed 1/1 Play Mode tests, asserting session startup, no save slot and real keyboard-driven planar movement. Earlier smoke attempts exposed test-only unfocused input and temporary-settings cleanup, both corrected. No full build or regression sweep.
Revert the single temporary-scene checkpoint to remove this experiment.
