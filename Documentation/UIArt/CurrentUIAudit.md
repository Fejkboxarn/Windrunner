# Production UI ownership audit

Inspected source at baseline 1cd9f91e. This is an implementation audit, not visual acceptance. Artwork consumers are validated in the separate Validation.json execution record.

| Surface | Actual rendering owner / framework | Existing artwork authority | Replacement limitation at baseline |
|---|---|---|---|
| Main Menu, Pause, Settings, Save/Load, confirmations, Gallery placeholder | WindrunnerFrontend/MenuLayout, SessionMenu; runtime uGUI Canvas 150 | WindrunnerUITheme; font, colors, title, logo Sprite, background Texture2D | Buttons/selection marks constructed in C#; replacing a scene Image does not survive page reconstruction. Settings use navigation rows, not conventional sliders/dropdowns. |
| Arsenal | Same MenuLayout + DaggerPreview render target | DaggerPair icon, theme, actual rotatable character camera | Equipment rows share navigation styling. Preserve the live RawImage viewport and its lifetime. |
| Journal | ProgressionJournal + ProgressionUiTheme; IMGUI | Theme font/colors; generated 1px panel | Card/Button cached GUIStyles; quest status/progress text dynamic. No prefab Image to replace. |
| Story tracker/notifications | ProgressionJournal IMGUI | Same shared styles | Text and progress generated from authoritative snapshot; do not bake labels/counts into sprites. |
| Bonus Objectives | BonusObjectiveHud IMGUI | Theme font/colors | 310x260 logical region at (28,170) on 1280x720 canvas; progress stays dynamic. |
| Wayfinder | ObjectiveWayfinder.WayfinderPresentation IMGUI | Theme font/colors | 36x36 glyph icon/arrow, 200x24 label and distance; transparent floating presentation. Must not gain a panel. |
| AirPower | AirPowerProgressBarUI uGUI bridge + INab procedural progress bar shader | Existing serialized meter/plugin material and leased runtime material | Shader drives live animated fill/loss; artwork must retain the established animation clock rather than snap to balance. |
| Second Wind | DaggerPlayer.CreateReserveMeter/DrawReserve uGUI | Main meter material clone; SecondWind.meterSprite fallback | Runtime recreates images, 64% of main meter geometry, text is dynamic. |
| Dagger badge | DaggerPlayer uGUI | DaggerPair.icon/accent | 44x44 logical icon, 145x52 live ability status; catalog assets already expose icons. |
| Air Node / Air Cast reticle | AirTargetChargeUI + AirTargetChargeGraphic, runtime uGUI | AirTargetUISettings geometry/colors; procedural mesh | Selected available target only; authoritative TimingProgress01, perfect center/width, PerfectReleased flash. 108px idle/132px charging before bloom. |
| Air Sling node/enemy reticle | AirSlingTargetChargeUI + AirSlingTargetChargeGraphic, runtime uGUI | AirSlingTargetUISettings geometry/colors | DisplayTarget/IsCharging/TimingProgress01, InitialBoostDelivered flash; 116px idle/142px charging. Health binding distinguishes enemy without altering eligibility. |
| World target appearance | AirNode and AirSlingNode visual/prefab components | Authored renderer/material/VFX references | World meshes and impact VFX are not the screen reticle. Audit before changing; preserve world content. |
| Input/animation debugging | PlayerDebugHUD/AirTargetDebugHUD/AnimationRecordingOverlay | Development-only procedural text | Excluded from artist delivery; must remain functional. |

## Supported targeting states

The actual reticle owners render a selected available target, charging/compression, perfect timing landmarks and confirmed perfect flash. They fade on loss, hide behind camera, and clear presentation under GameplayPresentationBlocked. Invalid/out-of-range targets do not receive a separate marker. Do not fabricate an out-of-range screenshot or request unused artwork. World target eligibility/selection/interaction animations are separate components, not proof of additional screen-space states.

No permanent crosshair exists or is requested. Artwork cannot change CurrentTarget, line-of-sight, target score, hit radius, timing window, camera or menu leases.

## Inspected sizing and layout

Session menu reference resolution is 1600x900, height-scaled and safe-area constrained. Main navigation spans x=.075 to .47 (632 logical pixels), rows minimum58 with 8 spacing; labels wrap and can increase height. Logo region x=.075-.47,y=.72-.87 (632x135). Suggested 2x exports are sampling budgets, not hardcoded runtime size requirements: button1264x116 with 9-slice borders, logo1264x270 with alpha padding. Background16:9 at1920x1080 or2560x1440 depending texture budget.

Journal reference1280x720; main panel1216x660 at(32,24), text18px, heading22px, title32px. Wayfinder36px icon suggests128px square export, center pivot, transparent edges. Target icons should be256/512px square centered with clear alpha; their actual geometry grows with charge/perfect bloom. Perfect timing elements must stay separate from the target silhouette.

## Input, transitions and caching

SessionMenu retains input/time/cursor leases and page focus memory. UIFocusFeedback owns unscaled focus accent and label shift; UIPageMotion owns page transitions/reduced-motion. Target canvases use existing visibility groups and preWillRenderCanvases blocking. Art adapters may replace only render resources and must not create new input owners, per-frame hierarchy rebuilds or cloned materials.



## Integrated replacement consumers

The original owners remain authoritative for input, target selection, values, clocks and visibility. UIArtImage adapts their existing uGUI images; TargetArtLayers adapts the Cast/Sling graphic children; ResourceArtLayers reads the existing animated shader fill; UIArtDrawing adapts existing IMGUI panels/icons/controls. No UI Toolkit or replacement Animator/navigation framework was introduced. WindrunnerUITheme owns one optional UIArtConfiguration.

Contextual native boxes were also found: RelationshipContact (180x26 NPC indicator), TimedRetrieval (420x34 timer/notice), and ProgressionJournal's 480x36 cinematic notice. Their backgrounds now use optional Hud/Frame or Notification/Panel with exact original fallback. No interaction or timing code changed.

Current limitations are explicit in ArtistHandoff: IMGUI control textures must be standalone; their per-entry UI materials/tints are unsupported and warned about. Dagger item icons and world mesh/VFX references remain in their existing authored definitions. Unsupported reserved parts warn rather than silently pretending to display. No new final artwork is assigned.
