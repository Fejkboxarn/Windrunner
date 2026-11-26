# UI Layout Studio

Open **Tools > Windrunner > UI Layout Studio**. The theme's `layout` reference points to `Assets/WindrunnerProduction/Runtime/Resources/UILayoutProfile.asset`. Its empty initial profile preserves production positioning. Artwork remains in UI Art Configuration.

## Arrange and save

1. Select Gameplay HUD (`Hud`), then Bonus objectives or Active quest tracker.
2. Drag the group in the center canvas. Drag its white lower-right handle to resize. The entire group moves; individual glyphs are not separate controls.
3. Select an anchor preset and pivot in Properties. Top-right anchor/pivot with negative X offset keeps a group inset from the right edge. Coordinates are logical units on a 1280-by-720 reference, not physical screen pixels.
4. Enable grid/center snapping; use the mouse wheel to zoom and middle mouse to pan. Set the safe inset and switch the six resolution previews, including 16:10 and ultrawide.
5. Review named warnings. They flag unsafe layouts without rewriting the draft. Check actual long text in Game View: geometric overlap detection cannot measure every font or localized string.
6. **Save layout** explicitly commits the profile. Revert discards the draft. Undo/Redo, Reset selected, Reset screen and the four presets operate on the draft. Presets replace the complete draft; use Undo to recover prior edits.
7. Play normally. The production UI reads the saved profile. No gameplay save slot contains layout data.

## Production preview and limitations

The center canvas is a labeled **geometry preview**, not a rendered imitation of the game. For real artwork, text and controls, enter Play Mode, open the desired real menu/HUD state and select **Paused gameplay preview**. This explicitly pauses Unity; the Studio edits a temporary profile while the actual Game View renders it. Drag boundaries in the Studio and compare in Game View. Turn preview off to restore the saved profile and original pause state. Exit Play Mode before Save layout. No asset is silently committed on exit.

This is Editor-only developer tooling. It is not a shipping runtime overlay and does not capture gameplay mouse input. No desktop mouse/keyboard takeover was used for validation. Human ergonomics, controller use and visual acceptance remain manual.

The canvas shows supported container bounds; production defaults can additionally depend on optional title/logo/subtitle content and live text. Journal columns flow within the panel and permit width editing only; remaining width belongs to relationship context. Column heights follow the panel. The Studio does not claim arbitrary positioning of legacy IMGUI children. Display order remains owned by the existing UI/modal hierarchy. Targeting and Wayfinder are excluded entirely.

## Supported surfaces

| Surface | Existing renderer | Editable groups |
|---|---|---|
| Main, Pause, Settings, Save/Load | uGUI MenuLayout | Navigation and its hitboxes, heading, details/status, input hints; Main title/logo |
| Arsenal | uGUI MenuLayout | Above groups plus live portrait; portrait input remains inside its RectTransform |
| Journal | IMGUI ProgressionJournal | Whole panel, quest-list width, detail width, column gap |
| Gameplay HUD | IMGUI | Quest tracker, Bonus Objective container, prompt/notification, timed retrieval notice |
| Resources | uGUI | AirPower and independent Second Wind group, preserving child fill/frame/text relationships |

Navigation supports row padding, spacing and text alignment, wrapping/reflow and existing focus/scroll behavior. Dynamic objective/prompt containers scroll instead of imposing a fixed objective count. Optional HUD visibility never overrides menu/cutscene/gameplay visibility rules. Essential resource visibility remains gameplay-owned. Very small layouts can still make text impractical: use warnings and actual Game View review.

## Artist workflow

Assign sprites/fonts through the existing UI Art Configuration. They do not replace layout entries. Button sprites still use the existing sliced-image path. Resetting layout does not reset art. No permanent crosshair or boxed Wayfinder was added.

## Follow-up acceptance

- Drag tracker and Bonus HUD independently, save, reopen Unity and inspect actual gameplay placement.
- Resize Bonus HUD with many objectives; scroll through all rows. Check notification text with the intended font.
- Move navigation, use mouse/controller/keyboard, change settings, select a disposable save slot and return.
- Resize Journal columns; rotate the Arsenal portrait and equip through existing controls.
- Compare 720p, 1080p, 1440p, 16:10 and ultrawide with final artwork.
- Toggle paused draft preview, revert, exit Play Mode and confirm the saved asset did not change.

Automated evidence and preserved-file checks are recorded in UILayoutValidation.json. Automated event/raycast coverage is not human usability approval. No full Windows build or unrelated shader sweep is part of this change.

## Executed validation (2026-11-26)

Unity 6000.6.2f1 compiled the implementation. Final focused Edit Mode: **23/23**; Play Mode: **13/13**. Coverage includes real Studio mouse-event dragging, Undo/revert, six resolution/safe-edge cases, draft survival through actual Play Mode domain reload, preview cleanup and blocked Play Mode saving, moved navigation raycasts/focus, artwork substitution, dynamic objectives, the four story quests, targeting/menu visibility and the existing Arsenal selection/rotation/lifecycle integration. A disposable saved profile retained its Bonus Objective position/size/anchor across two separate Editor processes and was then removed.

All eight pre-existing user-authored files stayed byte-identical. Scene local-reference and configuration GUID checks passed. Only the empty layout profile and its theme reference are new production serialized configuration; no world scene or content was edited.

Representative production-rendered captures: [moved navigation](UIArt/LayoutEvidence/MainMenu.png), [long objective container](UIArt/LayoutEvidence/BonusLong.png), [same container scrolled](UIArt/LayoutEvidence/BonusScrolled.png). These images demonstrate geometry and wrapping, not final artwork approval. All raw captures and logs remain under Logs/UIArt/Captures and Logs/BonusObjectives; exact paths and actual PNG dimensions are recorded in the validation JSON.
