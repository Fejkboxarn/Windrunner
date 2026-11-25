# UI artwork integration — work in progress

Baseline: 1cd9f91e, feature/zone01-world-blockout. Isolated branch: codex/ui-art-authoring in D:/Fork/Windrunner-UIArt. User checkout has incoming scene/baking/water-material/new TerrainData edits and is not modified.

## Implemented vertical slices
- Optional theme-owned UIArtConfiguration; screen/part/state lookup with shared inheritance and original fallback.
- Main Menu/session button, selection, background and logo consumers.
- Existing Cast/Sling graphic child layers for target, compression, perfect region and perfect flash. Uses existing owner canvas/clock/visibility; enemy category uses existing Health binding.
- Inspector warnings and explicit configuration preparation. Play Mode persistent inspector edits disabled.
- Inheritance unit test and two replacement/lifecycle Play Mode tests.

## Executed stage-one validation
Latest compilation/Edit Mode **2/2 passed**; replacement Play Mode **3/3 passed**, including keyboard and controller navigation, nested blocking menus, destruction/reacquisition and reload. Twelve captures at720p/1080p/1440p. Inspected actual menu and production target replacements. Diagnostic art is not final artistic acceptance. Optional all-empty configuration installed; fallbacks preserved. Import-only material/URP/settings mutations restored exactly.

Initial isolated-project import/compilation and foundational tests. Log: D:/Fork/Windrunner/Logs/BonusObjectives/ui-art-foundation-edit-01.log. This is a fresh Library, not the user's imported checkout. Never launch another Editor against this worktree while this invocation is alive.

## Required before completion
Validate the two slices (including renders, control navigation, save/reload and revert), then finish all menu/HUD/IMGUI/meter consumers, import helper and warnings, designer-friendly configuration. Complete actual dimensions/art inventory and annotated screenshots at 720/1080/1440. Run full relevant tests, serialized preservation, distinct Windows build and startup. Check no authored/imported files changed through import. Create validated local checkpoints only. Do not claim current partial implementation complete.

Cast perfect artwork currently replaces the center seam while retaining the procedural authoritative tolerance-width band. Verify this deliberate layering in captures; do not claim a static sprite expresses variable timing width. Sling has a center landmark rather than the Cast tolerance band.
