# Windrunner UI artist handoff

Windrunner is a temporary display title. Do not invent a logo identity, subtitle, slogans or lore. Keep all quest text, equipment names, resource balances, distances, bindings and progress counts separate from artwork.

This document describes the inspected production UI and supported artwork assignments. See Validation.json and ImplementationProgress.md for executed checks and remaining manual acceptance. Open AnnotatedGuide.html for actual rendered references.

## Delivery contract

Deliver layered PSD or an organized Figma document plus clearly named transparent PNG exports. Keep editable source files outside Unity Assets. Use sRGB colors for UI artwork. For panels/buttons include a documented 9-slice border with fixed corners and stretch-safe edges/center. Add 2–4 transparent pixels outside visible silhouettes to avoid filtering bleed. Icons/target rings use center pivots; horizontal meters use left-to-right fill and separate frame/fill/mask. Never bake dynamic text into a sprite.

SVG is optional source only unless the project has a verified vector importer; PNG is the supported production raster delivery. Do not ask the artist to supply scripts or prefabs. Include font family, foundry/source, license text, permitted embedding/use, weight and glyph coverage. The existing fallback is Unity LegacyRuntime; do not assume its family is the final licensed font choice.

Name examples: ui_shared_button_normal.png, ui_shared_button_focus.png, ui_cast_charge.png. Keep each state in a separate named file; consistent canvas sizes/pivots prevent jumps. Group PSD/Figma layers as background / frame / fill / icon / dynamic-text reference / focus / annotations. Dynamic-text reference layers must be hidden on export.

## Export inventory

Dimensions below are recommended raster budgets derived from logical layout, not an instruction to change runtime layout. Native menu reference1600x900; Journal/HUD overlay reference1280x720; all scale to safe areas. P0 is required first, P1 completes the handoff, P2 optional decoration. All files use alpha unless marked opaque. Text always remains dynamic.

| ID / suggested stem | Screen and purpose | States | Suggested export / aspect | Slice / scaling / motion | Priority  Reference |
|---|---|---|---|---|---|---|
| UI-SHARED-BUTTON / ui_shared_button | Main/Pause/Settings/SaveLoad/Arsenal navigation | normal, focused, pressed, disabled | 1264x116, ~10.9:1; variable wrapped row height | 9-slice, stretch center, retain focus transition | P0  [View](References/main-placeholder.png) |
| UI-SHARED-SELECTION / ui_shared_selection | Focus accent separate from label | normal/focused | Native3px-wide vertical marker; author24x128 strip if retained | vertical scale; no baked label | P0  [View](References/main-placeholder.png) |
| UI-MAIN-BACKGROUND / ui_main_background | Full-screen title backdrop | normal | 1920x1080 or2560x1440,16:9, opaque allowed | crop/stretch plan must be reviewed at all3sizes | P0  [View](References/main-placeholder.png) |
| UI-MAIN-LOGO / ui_main_logo | Optional future identity replacing dynamic temporary title | normal | max1264x270, fits632x135 logical box | aspect preserved; transparent, no invented identity | P0  [View](References/main-placeholder.png) |
| UI-MENU-PANEL / ui_menu_panel | Shared menu/confirmation surface | normal | author corner detail at2x; dimensions vary by page | 9-slice; no dynamic text | P1  [View](References/main-placeholder.png) |
| UI-SAVE-SLOT / ui_save_slot | Independently progressing save entry frame | normal/focused/disabled | shared button budget, taller for wrapped metadata | 9-slice; no baked time/world/save name | P1  [View](References/save.png) |
| UI-DIALOG-WARNING / ui_dialog_warning | Confirmation/error icon | Normal Warning part | 128x128,1:1; fits48x54 logical box | preserve silhouette at small scale | P1  [View](References/settings.png) |
| UI-JOURNAL-PANEL / ui_journal_panel | Journal background/frame | normal |2432x1320 for1216x660logical | 9-slice; dynamic title/content | P1  [View](References/journal.png) |
| UI-JOURNAL-TAB / ui_journal_tab | All quests / Stories / Challenges categories | normal/selected | reuse shared controls; width follows category text | 9-slice | P1  [View](References/journal.png) |
| UI-QUEST-STATUS / ui_quest_status | Quest status marker | available/active/ready-to-turn-in/completed |128x128,1:1 for22px icon | transparent icon, dynamic count separate | P1  [View](References/journal.png) |
| UI-QUEST-REWARD / ui_quest_reward | No separate reward-image region currently exists; use Notification/Icon for completion notices | not separately consumed | Do not commission yet | optional future authored content, not an entitlement | Deferred  [View](References/journal.png) |
| UI-RELATIONSHIP / ui_relationship | Rank icon beside dynamic rank text | normal | 128x128 for22px icon | transparent; rank label remains text | P1  [View](References/journal.png) |
| UI-ARSENAL-FRAME / ui_arsenal_frame | Equipment row selection | normal/focused/equipped | shared row budget | 9-slice; leave live character viewport unobstructed | P1  [View](References/arsenal.png) |
| UI-ARSENAL-ICON / ui_arsenal_icon | Pair/ability icon | normal/disabled |128x128,1:1 for44px HUD | existing per-item definitions already expose icons | P1  [View](References/arsenal.png) |
| UI-METER-FRAME / ui_airpower_frame | Main resource outline | empty/normal/full | 1050x56 export for approximately 525x28 logical visible artwork; do not flatten the meter | separate frame/fill/mask/highlight; scalable | P0  [View](References/hud.png) |
| UI-RESERVE-FRAME / ui_secondwind_frame | Smaller reserve with distinct identity | empty/normal/full | main visual at64% geometry | preserve numeric amount and flash timing | P0  [View](References/hud.png) |
| UI-BONUS-HEADER / ui_bonus_header | Area objective header/decoration | active/completed |620px-wide budget for310px logical region | dynamic title/progress; no giant opaque block | P1  [View](References/bonus-active.png) |
| UI-WAYFINDER-ICON / ui_wayfinder_icon | World-anchored objective | on-screen |128x128,1:1 for36px logical icon | transparent floating icon, no surrounding panel | P0  [View](References/hud.png) |
| UI-WAYFINDER-ARROW / ui_wayfinder_arrow | Off-screen/behind-camera direction | off-screen |128x128,1:1 | center pivot, points up before rotation | P0  [View](References/off-screen-guidance.png) |
| UI-CAST-TARGET / ui_cast_target | Selected available Air Node | selected/charging/perfect |256–512square;108/132px logical plus bloom | separate silhouette, no baked charge | P0  [View](References/target-placeholder.png) |
| UI-CAST-CHARGE / ui_cast_charge | Moving compression ring | charging |256–512square | scale follows authoritative clock, not a new animation | P0  [View](References/cast-charging.png) |
| UI-CAST-PERFECT / ui_cast_perfect | Timing landmark and confirmed flash (separate files) | opportunity/confirmed |256–512square | center pivot; tolerance width must remain truthful | P0  [View](References/cast-perfect.png) |
| UI-SLING-TARGET / ui_sling_target | Sling-node selected marker | selected/charging/perfect |256–512square;116/142px logical plus bloom | independent from ordinary Air Node artwork | P0  [View](References/target-placeholder.png) |
| UI-SLING-ENEMY / ui_sling_enemy | Health-bound compatible enemy marker | selected/charging/perfect |same Sling budget | inherits Sling art unless overridden; no eligibility changes | P0  [View](References/target-placeholder.png) |
| UI-SLING-CHARGE / ui_sling_charge | Sling compression/perfect/flash (separate files) | charging/opportunity/confirmed |256–512square | actual existing clocks; no gameplay delay | P0  [View](References/sling-charging.png) |
| UI-NOTIFICATION / ui_notification | Completion/resource/area notification | normal/success/error | 1120x208 for560x104 logical contextual panel; timer420x34 and milestone480x36 screen pixels | 9-slice, dynamic text, preserve lifetime | P1  [View](References/off-screen-guidance.png) |
| UI-DIVIDER / ui_divider | Existing simple separators can remain generated | no independent assignment | No export required | keep theme colors | P2  [View](References/main-placeholder.png) |

## Unsupported or absent states

No permanent center crosshair. No separate current out-of-range/invalid target reticle: these are hidden by targeting availability. Do not create a fake screenshot for them. Settings currently use navigable text/value rows rather than native slider/toggle/dropdown widgets; do not order unused controls merely because conventional menus often contain them. UI debug overlays are development-only and are not artist work.

## Import and assignment

Import PNG exports below Assets/Windrunner/UI/ArtistAssets, using screen folders. Choose Sprite(2D and UI), enable alpha, use Full Rect where required, set borders in Sprite Editor and inspect at native display scale. Assign in the theme-owned UI Art Configuration through Tools > Windrunner > UI Artwork. Shared entries inherit into screens; explicit screen/state sprites override. Empty sprites keep the original appearance. Air Cast inherits Air Node art; Sling enemy inherits Sling art. Fonts/title/transition duration remain in the existing UI Theme.

Do not edit production assets during Play Mode. Use temporary clones for comparisons and save only deliberate Edit Mode assignments. Confirm fallback by clearing a single assignment, then Undo to restore. Test normal/focused/disabled controls and actual ability timing before accepting a delivery.

## Screenshot index

Actual captures are included in References/ and AnnotatedGuide.html. Main Menu and acquired targets were rendered at 1280x720, 1920x1080 and 2560x1440. The curated major-screen references are 1920x1080. All listed major screens now have three-resolution captures in Logs/UIArt/Captures/639312235184803360. Real input-driven Cast/Sling charge and perfect-event captures from isolated production-component fixtures are included in References and the guide; their event-order assertions passed. They use the current fixture Game View size, not all three target resolutions.

## Assignment map and limits

Use Tools > Windrunner > UI Artwork > Select Configuration. The existing Windrunner UI Theme owns this asset, plus fonts, colors, row spacing, focus/entry duration, sounds and optional title presentation. Do not create another theme or modify gameplay profiles to install art.

- Shared / Button applies to session navigation and Journal buttons. Screen-specific overrides win; Tab inherits Button, Arsenal Equipped inherits Frame, equipment/save Frame inherits Button.

- MainMenu / Background and Logo override the existing theme texture/logo. Panel is an optional decorative overlay in session screens; keep navigation and portrait regions transparent. Warning decorates confirmation dialogs. Selection decorates the existing focus indicator.

- Journal / Panel, Background, Tab, Button, QuestStatus, Objective, Relationship, MeterBackground and MeterFill are supported. Hud / Panel styles the tracker. Notification / Panel and Icon style contextual notification presentation. BonusObjective / Panel, Icon and Objective decorate the actual area HUD.

- Journal scroll controls use Scrollbar, ScrollbarThumb and directional ScrollUp/Down/Left/Right. Standalone full-texture sprites are required for GUIStyle controls (buttons/tabs/panels/scrollbars); packed sprites keep their fallback. These legacy IMGUI controls do not use custom UI materials or per-entry tint. Use artwork color and the existing theme colors. Explicit icon drawing supports sprite UVs and tint.

- AirPower and SecondWind support MeterBackground, MeterFill, MeterMask, Frame, Highlight, Icon, Empty, Full and LowResource. SecondWind inherits AirPower. Geometry stays inside the original meter canvas; width/height fractions apply to both. Assigning only decorative frame/highlight/icon/state art overlays the original procedural meter. Assigning Fill, Background or Mask explicitly switches the fill to layered sprites; unassigned fill/background use neutral theme defaults. Clearing every assignment restores the original shader. Native animated fill timing and numeric amounts remain live.

- AirNode is the inherited Cast style. AirCast can override it. AirSling and SlingEnemy are independent, with enemy inheriting Sling. Target, Charge, PerfectWindow and PerfectFlash consume actual state. Scale/offset apply to these layers only. Charge compression follows the existing clock. Cast's procedural tolerance-width band remains visible; custom PerfectWindow replaces its center landmark, not its variable width.

- Wayfinder accepts Icon and Arrow only. No background/frame slot is consumed. Keep alpha clear, center pivot; arrow points upward before the existing directional rotation. Untracked or unavailable objectives hide rather than selecting another invented state.

- DaggerPair assets already expose per-item icons and accents, and retain that authored content. Do not replace the real portrait viewport. Existing 3D node meshes/highlights, FEEL and impact VFX remain in their original prefab/settings owners; screen reticle artwork does not replace them.

Settings currently have navigable text/value rows, not sliders, switches or dropdown widgets. Toggle/Slider enum values are reserved and have no current consumer. Do not order these assets. Decorative states with no gameplay signal remain unsupported. Fonts must be Unity Font assets supported by the existing legacy text components; TMP font assets are not interchangeable.

## Practical acceptance

1. Exit Play Mode. Select Configuration and assign one sprite to Shared / Button / Normal. Enable Sliced only after setting Sprite Editor borders. Save deliberately.

2. Open MainMenu and enter Play Mode. Navigate with keyboard/controller, open Settings and return; verify labels, focus and disabled rows. Clear the assignment outside Play Mode to compare the placeholder, then Undo.

3. Test Journal, Arsenal and Save/Load using disposable saves. Verify dynamic counts, selected equipment, live character rotation and no obscured controls.

4. In the existing traversal acceptance fixture, acquire an Air Node and Sling node/enemy. Hold/release the real ability input; verify timing feedback, target destruction, menu hiding, reacquisition and scene reload. Never judge timing from a static artist mockup.

5. Test meters at empty/partial/full and during gains/spending. Verify Second Wind visibility and numeric balances. Test Wayfinder on/off screen with bright and dark scenery.

6. Inspect delivered art at 720p, 1080p, 1440p and enlarged UI scale; review readability, alpha fringes, corners and focus. Final artwork contrast and artistic quality require manual acceptance.



Inspector helpers: **Add missing supported artwork slots** appends empty Normal entries without replacing existing assignments; Undo reverses it. Use **Select shared theme** for fonts, spacing and focus/entry durations. Native Sprite inspection provides the asset preview. Empty assignments are explicitly labeled placeholder/inherited. Test Play Mode with a disposable configuration; persistent configuration inspection is read-only.


Additional contextual surfaces: **Hud / Frame** replaces the 180x26 screen-pixel NPC relationship label background; **Notification / Panel** also replaces the 420x34 retrieval timer and 480x36 milestone/skip notice. Keep these 9-slice frames restrained and leave enough interior room for live text. Their original native boxes remain when unassigned. They do not change objective clocks or interaction range.

Reference coverage: the guide includes an active Bonus Objective alongside a story objective, and an asserted off-screen Wayfinder projection. Its diagnostic Arrow assignment is a clear upward arrow before the existing direction rotation; the captured off-screen guidance points left. Cast/Sling capture files show actual input-driven events in a plain disposable fixture. Distinct invalid/out-of-range/consumed reticles are not currently rendered and have no fabricated examples. Enemy targeting is present in the acceptance-lane target reference; no separate enemy charge close-up is claimed.

## Exact layer filenames

Each delivered file has a unique identifier formed from **family / layer / state**, for example `UI-AIRPOWER / fill / normal` -> `ui_airpower_fill_normal.png`. A family row above is a shared export budget, not a request to flatten its separate layers.

| Family | Separate exports | State / geometry contract |
|---|---|---|
| UI-AIRPOWER and UI-SECONDWIND | background, frame, fill, mask, highlight, icon, empty, full, low | All use Normal assignments; empty/full/low are separate parts selected by displayed balance. Long layers use the meter budget; icons128x128. Mask white/opaque area reveals fill; transparent area cuts it out. Keep same canvas and alignment across long layers. |
| UI-CAST | target, charge, perfect_window, perfect_flash |256/512 square; target can have normal/charging/perfect variants. Window and flash are separate exports. The real tolerance band is retained under the optional window landmark. |
| UI-SLING and optional UI-SLINGENEMY overrides | target, charge, perfect_window, perfect_flash |Same centered square budget; enemy inherits Sling for missing parts. Never bake timing progress into the target silhouette. |
| UI-JOURNAL | tab, selection, quest_status, objective, relationship |Tab/selection scalable row backgrounds. Status128x128 icons support Available, Active, ReadyToTurnIn and Completed; objective icons support Normal/Completed; relationship uses Normal. Selection is a full row treatment, unlike the menu's narrow selection strip: provide a Journal override. |
| UI-BONUS | panel, icon, objective |Panel620x520 sampling budget for310x260 logical area; icons128x128, normal/completed. All text/counts stay live. |
| UI-NOTIFICATION | panel, icon |Panel9-sliced; icon128x128 normal/completed. Includes contextual, timer and milestone backgrounds described above. |
| UI-JOURNAL-SCROLL | track, thumb, up, down, left, right |Standalone PNGs, consistent native-control scale. Export32px-wide track/thumb with stretch-safe centers; directional buttons32x32. Current native scrollbar width is skin-owned, so review at native size. Optional normal/focused/pressed files; disabled controls retain native dimming. |
| UI-SHARED-BUTTON | normal, focused, pressed, disabled files |uGUI menus consume all four; Journal consumes normal/focused/pressed and retains native disabled dimming. Missing states inherit Normal. |

No final artwork, logo or font license is invented by this work. Delivery acceptance must include the layered source, export manifest, font license and an in-engine review of the actual assigned sprites. The current diagnostic cyan graphics are test-only and are never installed in the production configuration.

Final reference capture set: 639312235184803360, validated by ui-art-final-play-01 (7/7). The highlighted menu row demonstrates Focused tint while Continue demonstrates Disabled state. The Journal reference shows the actual selected-row, completed-status and completed-objective sprite consumers. These diagnostic assets are created and destroyed in tests; the saved production art configuration remains empty.
