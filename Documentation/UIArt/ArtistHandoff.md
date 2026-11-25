# Windrunner UI artist handoff — draft, awaiting rendered verification

Windrunner is a temporary display title. Do not invent a logo identity, subtitle, slogans or lore. Keep all quest text, equipment names, resource balances, distances, bindings and progress counts separate from artwork.

This draft records inspected layout bounds. Runtime integration and screenshot coverage are still being validated; it is not yet the final deliverable. See CurrentUIAudit.md and ImplementationProgress.md.

## Delivery contract

Deliver layered PSD or an organized Figma document plus clearly named transparent PNG exports. Keep editable source files outside Unity Assets. Use sRGB colors for UI artwork. For panels/buttons include a documented 9-slice border with fixed corners and stretch-safe edges/center. Add 2–4 transparent pixels outside visible silhouettes to avoid filtering bleed. Icons/target rings use center pivots; horizontal meters use left-to-right fill and separate frame/fill/mask. Never bake dynamic text into a sprite.

SVG is optional source only unless the project has a verified vector importer; PNG is the supported production raster delivery. Do not ask the artist to supply scripts or prefabs. Include font family, foundry/source, license text, permitted embedding/use, weight and glyph coverage. The existing fallback is Unity LegacyRuntime; do not assume its family is the final licensed font choice.

Name examples: ui_shared_button_normal.png, ui_shared_button_focus.png, ui_cast_charge.png. Keep each state in a separate named file; consistent canvas sizes/pivots prevent jumps. Group PSD/Figma layers as background / frame / fill / icon / dynamic-text reference / focus / annotations. Dynamic-text reference layers must be hidden on export.

## Export inventory

Dimensions below are recommended raster budgets derived from logical layout, not an instruction to change runtime layout. Native menu reference1600x900; Journal/HUD overlay reference1280x720; all scale to safe areas. P0 is required first, P1 completes the handoff, P2 optional decoration. All files use alpha unless marked opaque. Text always remains dynamic.

| ID / suggested stem | Screen and purpose | States | Suggested export / aspect | Slice / scaling / motion | Priority |
|---|---|---|---|---|---|
| UI-SHARED-BUTTON / ui_shared_button | Main/Pause/Settings/SaveLoad/Arsenal navigation | normal, focused, pressed, disabled | 1264x116, ~10.9:1; variable wrapped row height | 9-slice, stretch center, retain focus transition | P0 |
| UI-SHARED-SELECTION / ui_shared_selection | Focus accent separate from label | normal/focused | Native3px-wide vertical marker; author24x128 strip if retained | vertical scale; no baked label | P0 |
| UI-MAIN-BACKGROUND / ui_main_background | Full-screen title backdrop | normal | 1920x1080 or2560x1440,16:9, opaque allowed | crop/stretch plan must be reviewed at all3sizes | P0 |
| UI-MAIN-LOGO / ui_main_logo | Optional future identity replacing dynamic temporary title | normal | max1264x270, fits632x135 logical box | aspect preserved; transparent, no invented identity | P0 |
| UI-MENU-PANEL / ui_menu_panel | Shared menu/confirmation surface | normal | author corner detail at2x; dimensions vary by page | 9-slice; no dynamic text | P1 |
| UI-SAVE-SLOT / ui_save_slot | Independently progressing save entry frame | normal/focused/disabled | shared button budget, taller for wrapped metadata | 9-slice; no baked time/world/save name | P1 |
| UI-DIALOG-WARNING / ui_dialog_warning | Confirmation/error icon | warning/error | 128x128,1:1 provisional until consumer measured | preserve silhouette at small scale | P1 |
| UI-JOURNAL-PANEL / ui_journal_panel | Journal background/frame | normal |2432x1320 for1216x660logical | 9-slice; dynamic title/content | P1 |
| UI-JOURNAL-TAB / ui_journal_tab | Story/relationship/bonus category | normal/selected | reuse shared controls; width follows category text | 9-slice | P1 |
| UI-QUEST-STATUS / ui_quest_status | Active/completed/failed marker | active/completed/failed |128x128,1:1, consumer size needs render verification | transparent icon, dynamic count separate | P1 |
| UI-QUEST-REWARD / ui_quest_reward | Reward decoration, never an entitlement itself | normal |128x128,1:1 provisional | transparent | P1 |
| UI-RELATIONSHIP / ui_relationship | Rank/progress separator and fill | normal/complete | horizontal strip; measure final native row | stretch center; rank label remains text | P1 |
| UI-ARSENAL-FRAME / ui_arsenal_frame | Equipment row selection | normal/focused/equipped | shared row budget | 9-slice; leave live character viewport unobstructed | P1 |
| UI-ARSENAL-ICON / ui_arsenal_icon | Pair/ability icon | normal/disabled |128x128,1:1 for44px HUD | existing per-item definitions already expose icons | P1 |
| UI-METER-FRAME / ui_airpower_frame | Main resource outline | empty/normal/full | pending native meter shader bounds; don't flatten entire meter | separate frame/fill/mask/highlight; scalable | P0 |
| UI-RESERVE-FRAME / ui_secondwind_frame | Smaller reserve with distinct identity | empty/normal/full/ready | main visual at64% geometry | preserve numeric amount and flash timing | P0 |
| UI-BONUS-HEADER / ui_bonus_header | Area objective header/decoration | active/completed |620px-wide budget for310px logical region | dynamic title/progress; no giant opaque block | P1 |
| UI-WAYFINDER-ICON / ui_wayfinder_icon | World-anchored objective | on-screen |128x128,1:1 for36px logical icon | transparent floating icon, no surrounding panel | P0 |
| UI-WAYFINDER-ARROW / ui_wayfinder_arrow | Off-screen/behind-camera direction | off-screen |128x128,1:1 | center pivot, points up before rotation | P0 |
| UI-CAST-TARGET / ui_cast_target | Selected available Air Node | selected/charging/perfect |256–512square;108/132px logical plus bloom | separate silhouette, no baked charge | P0 |
| UI-CAST-CHARGE / ui_cast_charge | Moving compression ring | charging |256–512square | scale follows authoritative clock, not a new animation | P0 |
| UI-CAST-PERFECT / ui_cast_perfect | Timing landmark and confirmed flash (separate files) | opportunity/confirmed |256–512square | center pivot; tolerance width must remain truthful | P0 |
| UI-SLING-TARGET / ui_sling_target | Sling-node selected marker | selected/charging/perfect |256–512square;116/142px logical plus bloom | independent from ordinary Air Node artwork | P0 |
| UI-SLING-ENEMY / ui_sling_enemy | Health-bound compatible enemy marker | selected/charging/perfect |same Sling budget | inherits Sling art unless overridden; no eligibility changes | P0 |
| UI-SLING-CHARGE / ui_sling_charge | Sling compression/perfect/flash (separate files) | charging/opportunity/confirmed |256–512square | actual existing clocks; no gameplay delay | P0 |
| UI-NOTIFICATION / ui_notification | Completion/resource/area notification | normal/success/error | measure each existing owner; shared strip style | 9-slice, dynamic text, preserve lifetime | P1 |
| UI-DIVIDER / ui_divider | Optional separator | normal | narrow scalable strip | can remain generated | P2 |

## Unsupported or absent states

No permanent center crosshair. No separate current out-of-range/invalid target reticle: these are hidden by targeting availability. Do not create a fake screenshot for them. Settings currently use navigable text/value rows rather than native slider/toggle/dropdown widgets; do not order unused controls merely because conventional menus often contain them. UI debug overlays are development-only and are not artist work.

## Import and assignment

Import PNG exports below Assets/Windrunner/UI/ArtistAssets, using screen folders. Choose Sprite(2D and UI), enable alpha, use Full Rect where required, set borders in Sprite Editor and inspect at native display scale. Assign in the theme-owned UI Art Configuration through Tools > Windrunner > UI Artwork. Shared entries inherit into screens; explicit screen/state sprites override. Empty sprites keep the original appearance. Air Cast inherits Air Node art; Sling enemy inherits Sling art. Fonts/title/transition duration remain in the existing UI Theme.

Do not edit production assets during Play Mode. Use temporary clones for comparisons and save only deliberate Edit Mode assignments. Confirm fallback by clearing a single assignment, then Undo to restore. Test normal/focused/disabled controls and actual ability timing before accepting a delivery.

## Screenshot index

Pending executed renders. Expected evidence directory: Logs/UIArt/Captures in the isolated worktree. Do not treat an expected path as an existing or reviewed screenshot. Final handoff must include annotated production Main/Pause/Settings/SaveLoad/Journal/Arsenal/HUD and actual target-state captures, plus resolution checks at1280x720,1920x1080,2560x1440.
