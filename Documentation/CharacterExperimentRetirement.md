# TestingCharacter experiment retirement — 2026-11-23

Recovery checkpoint: `38cef9d9` preserves all four incoming edits, including the authored Zone01 scene/TerrainData and the latest Eyes/preview edits. Original implementation: `dec568ea`.

Read-only TD Production verification found three native TCP2 shaders, seven configured materials, 38 PNG textures (including later user imports), the configured prefab, preview Editor, native SG2 Inspector and embedded native shader configurations. The transferred checkpoint is `38fb64c8`; later Head/preview/texture edits were preserved. No TD file was changed or deleted. GUID validation includes installed URP package dependencies and found no unresolved scene/material/prefab references. Prior destination validation is recorded there; a fresh TD Unity run was not performed during retirement.

`Tools/audit_character_retirement.py` scans actual files. Before removal it found no external Windrunner references to the experiment GUIDs and no untracked/ignored files inside its three directories. Evidence: `Logs/BonusObjectives/cleanup-audit.json`.

Removed only `Assets/ShaderCharacter/TestingCharacter`, `CharacterShaderPackage`, `CharacterShaderTools` and their metadata. This removes the exclusive Preview menu, generated shaders/materials, copied/source character art, prefab, preview scene, bake/export scripts and package tests. Recoverable exports/logs were not deleted. Historical implementation reports remain historical records, not installed-feature instructions.

TCP2 itself remains installed: existing VampGirl character materials contain TCP2 configuration; removal of a shared licensed plugin is not justified by retirement of this experiment. Production player, dagger materials, animation and world assets were not changed by cleanup.

Initial post-cleanup Unity 6000.6.2f1 compilation and targeted progression Edit Mode run: **25/25 passed**, `Logs/CharacterShader/bonus-core-01.xml`. This run also included the initial Bonus Objective rules. It is not manual shader/gameplay acceptance or a standalone build.
