# Display and input

Publication note (2026-12-06): dated validation results below are historical records from the local project. `Reports/` paths refer to a private local archive that is not included in this repository. They are not fresh test results for this checkout. See the [project README](../../README.md) for the published setup.

Last updated: 2026-10-18 (live feature adapters and restored media pinch-and-twist)

## UI-first preview mode

The main scene now assigns `QuestDisplayUI.visualShell` to `RayBanDisplayShell` on the same display root. `previewEnabled` selects the redesigned shell. `liveFeaturesEnabled` connects app settings, Camera, Photos, Music, Assistant, Captions and Maps during Play Mode. Social screens remain offline samples. The original six feature entries, old menu, rig, hand references and follower values are retained. The original `showMainMenuOnStart=false` behavior remains: a thumb tap reveals the display. The authored preview is visible in Edit Mode for design review.

- Three native uGUI/TMP pages: quick settings, sample notifications, and a two-column scrollable app launcher. Apps include WhatsApp, Instagram, Messenger, Messages, Calls, Camera, Music, Photos, Captions, Assistant, Maps and Tutorials. Each launcher entry opens its composition through `RayBanFeatureScreen`. The six original features use live adapters in Play Mode; social entries use sample content and Tutorials is local help.
- The logical Canvas is 600 × 600 with local scale .000198 under the existing scale-2 root. Its width is approximately .238 m, matching the old launcher width; its taller square shape accommodates four visible app rows. The rig and `SmoothFollow` placement remain unchanged.
- Right-hand microgestures still feed `UINavigator` and native EventSystem buttons. At a horizontal page edge, left/right changes dashboard pages. Vertical app navigation scrolls the focused row into view. Focus animates the tile material, glyph scale and badge. Back returns to the previous app; Quick settings includes Close display.
- Shared reveal/submit and close/reveal events are guarded for the same frame. `UINavigator` honors consumed move events and avoids inactive default controls. In Editor Play Mode, Space reveals/selects, U/H/J/K move, and Escape backs out or hides. Existing optical and pinch/twist sources are retained.
- During shell startup, `QuestDisplayUI.Awake` initializes it before feature Start calls. Legacy pages and the assigned `AI Behaviour` / raw `Passthrough Camera` roots are initially suspended. The Camera bridge activates the existing raw-camera component only while its screen is visible. The Music bridge leases the existing Audio Player root while hiding its legacy graphics and gesture components. The compositor `Passthrough` remains intact; serialized service assignments are preserved.
- Preview shutdown does not reactivate suspended services during `OnApplicationQuit`; reactivating them while Unity tears down Play Mode can instantiate the Voice SDK's `AudioBuffer` too late. Normal component disable still restores suspended states, and the Editor restores saved scene states after Play Mode.
- To return to existing features, stop Play Mode, disable `Preview Enabled` on `RayBanDisplayShell`, then start Play Mode. This branch hides the preview tree and uses the original router. Hot-switching between service modes during Play is not the supported workflow.
- The shell's built hierarchy is editable in the scene. `Tools > Ray-Ban Display > Rebuild visual preview` regenerates it from source and replaces manual edits inside that generated tree. `Open visual preview` provides an isolated render; no camera or EventSystem is added to the main scene.
- Fonts: Noto Sans Regular/Bold SDF with OFL sources in `Assets/Art/RayBanDisplay/Fonts`. Tiles and glyphs are native mesh graphics. Reference provenance and sample-data boundaries are in `Assets/Art/RayBanDisplay/ATTRIBUTION.md` and `Reports/2026-10-18-RayBanUI/design-reference.md`.

`RayBanFeatureScreen` has shared layout/focus helpers plus Media, LiveMedia, Communication, LiveAssistant, LiveCaptions, LiveNavigation and Utilities partials. Edit Mode renders retain sample media for layout review. In Play Mode, `liveFeaturesEnabled` routes all six original features and settings to real app components. Messaging uses mock replies and Calls/Instagram use local previews. Audio only and Do not disturb explicitly show that they are not connected.

Feature controls use the existing `RayBanTile` submit/move path (`PageId=-2`). Directional navigation reaches header Back and the active screen's controls. Thread Back restores inbox focus; call-preview Back restores recents. Escape follows the same nested Back behavior. The remaining sample screens do not invoke legacy services. Live media also uses `RayBanFeatureScreen.Twist` to subscribe directly to the existing optical twist source. Legacy page-specific pinch/twist handlers stay suspended to avoid simultaneous input.

`Open visual preview` has an app selector and local action buttons for reviewing screens without Play Mode or a headset. The preview renderer clones only the UI into a temporary preview scene, then closes it. Feature screen captures and updated Play Mode checks are in `Reports/2026-10-18-RayBanScreens`; the original launcher baseline remains in `Reports/2026-10-18-RayBanUI`.

This is a visual recreation, not native Ray-Ban hardware integration or an optical/pixel-identity claim. Physical Quest gestures, composition and legibility require device validation.

## Live app controls (2026-10-18)

- `RayBanAppSettings` stores independent app volume (0–100%) and interface brightness (25–100%) under namespaced PlayerPrefs keys. App volume adjusts the existing Unity listener gain; it does not change the Quest system volume or microphone gain. Brightness multiplies UI renderer RGB without changing authored alpha, shared materials, scene lighting or passthrough. Preferences apply on shell startup. Editor layout controls do not write preferences.
- Quick settings shows the Quest battery/charging status from `SystemInfo` on standalone Android. Editor/Link explicitly says the reading is available on the headset, because Unity's host battery is not the Quest battery. The fictional accessory battery indicator was removed. Unknown device readings show unavailable.
- `RayBanCameraBridge` uses the original `PassthroughCameraAccess`, accepts only an advancing sensor feed, clears stale preview after one second and requires a newer frame after a shutter request. Captures have a two-second deadline and preserve the preview's centered crop/1x–3x digital zoom. Async GPU readback is preferred; unsupported graphics backends have a bounded, shutter-only synchronous fallback. Neither path captures the compositor/UI or promises exact shutter-time pixels. Missing/stale camera input never substitutes a sample image.
- Photos uses `PassthroughCameraPictureTaker.CapturedPictures`, with owned-texture cleanup and a bounded 24-photo session album. Empty galleries are explicit and disable previous/next; captured photos are shown with preserved aspect ratio. No camera images are saved to disk or uploaded. Persistence across app restarts is not implemented.
- `RayBanMusicBridge` reuses the original `SimpleAudioPlayer`, three assigned AudioClips, artwork and AudioSource. It captures/restores the legacy presentation state without reparenting or creating another source. Opening Music does not autoplay. Play/pause/resume, next/previous, real duration/progress and natural track-end advance are supported. Closing the display or changing pages preserves playback; app suspension pauses it, and releasing the bridge stops playback/restores legacy states. This is local music playback, not Spotify or phone media control.
- Main scene authoring binds settings and all six adapters using `Tools > Ray-Ban Display > Rebuild visual preview`; it preserves the original rig, router entries and optical input references. Stop Play Mode before switching redesigned/legacy mode.
- Maps' room/destination section is display-only on both desktop and headset. `RayBanFeatureScreen.LiveNavigation` retains its saved TMP text/placeholder references but disables editing, activation and raycasts, and excludes its container from button navigation. Speak supplies a new value; Connect/Find destination confirms it. Swipes skip the readout. Stale EventSystem selection recovers to Speak (Back if unavailable). No virtual or desktop text keyboard is offered by this screen. The hidden original MapSearch input remains the controller/dictation data source. Validation is recorded in `Reports/2026-10-18-MapReadout`.
- `Tools > Ray-Ban Display > Validate live controls in Play Mode` exercises real settings and muted local playback. It temporarily disconnects camera input for failure checks and restores preference keys, audio gain and the camera reference after success, failure or interruption. Physical camera pixels, Quest battery, optical input and Android behavior require device testing. See the dated report for actual verification results.

## Purpose and intent

This is a compact, head-following smart-glasses interface implemented in a Quest scene. The user's stated intent is a Ray-Ban Meta Display replication attempt. The code supports that intent through a hidden-until-requested launcher, focused selection, thumb microgestures, pinch-and-twist adjustment, and feature pages. This documents source and saved scene configuration; it does not assert successful headset testing or fidelity to Ray-Ban hardware.

## Entry point and page lifecycle

- Main scene: `Assets/Scenes/UI Quest Display.unity`. The active `Quest Display UI` root owns `QuestDisplayUI`, `CanvasGroup`, `SmoothFollow`, and a `MicroGestureCustomEvent`.
- `QuestDisplayUI` defines six entries in this order: Music (`Audio Player`), Assistant, Camera, Gallery (`Gallery Carousel`), Captions, and Map. It connects each entry button to `ShowPage(index)` during `Start`; callers should use these page/menu methods rather than independently leaving multiple pages active. [Code](../../Assets/Scripts/QuestDisplayUI.cs#L29), [scene entries](../../Assets/Scenes/UI%20Quest%20Display.unity#L16360).
- `showMainMenuOnStart` is false in the scene. Startup hides the launcher and all six pages. The root remains enabled. Its microgesture tap event calls `ShowMainMenuIfHidden`, which only opens the launcher if no page and no launcher are active. [Code](../../Assets/Scripts/QuestDisplayUI.cs#L72).
- Page switches fade the shared group out, deactivate all pages, activate one page, then fade back in. Each leg is 0.25 seconds in the scene, so a normal transition has about 0.5 seconds of fade time. [Code](../../Assets/Scripts/QuestDisplayUI.cs#L136).
- `SelectOnEnable` establishes page-local focus when a page opens. Seven scene instances cover launcher and pages. The Map stage-one repair assigns its microphone toggle as initial focus, with `MapSearch` also restoring microphone focus when entering room/destination entry or using recovery controls. Closing/navigating away from a page disables its page-specific gesture event adapters and cancels Map speech/search activity.

## Display placement and optics boundary

- `SmoothFollow` targets `CenterEyeAnchor`. Scene values are distance 0.37 m, height offset -0.26 m, position smooth time 0.12 s, rotation lerp speed 12, local X tilt 30 degrees, headset-presence required, and yaw-only behavior. This produces a panel below the forward view that follows horizontal head heading. It is not a rigid image locked to the headset's full orientation. [Code](../../Assets/Scripts/SmoothFollow.cs#L34), [scene configuration](../../Assets/Scenes/UI%20Quest%20Display.unity#L16454).
- The launcher is a world-space Canvas. Its saved rectangle is 475.3223 by 330.0962, local scale 0.00025, under a root of scale 2. Its nominal width and height are therefore about 0.238 m by 0.165 m before content-specific layout; this calculation is from saved transforms, not a measured headset field of view.
- Camera uses `FollowAtDistance` on its page, also targeting `CenterEyeAnchor` at 0.37 m, with full rotation inheritance, yaw-only false, positional follow speed 100 m/s, and rotation speed 720 degrees/s. The camera page follows independently of its parent display's general layout. [Code](../../Assets/Scripts/FollowAtDistance.cs#L37).
- None of the custom display scripts implements eye-specific rendering, optical distortion, or a Ray-Ban display viewport. The center-eye Camera is serialized to both eyes (`m_TargetEye: 3`) with all-layer culling; left/right camera masks also include all layers. This is evidence of a Quest UI simulation, not an established monocular display recreation. [Camera settings](../../Assets/Scenes/UI%20Quest%20Display.unity#L23188).
- `CanvasFollower` is an alternative full-forward-position follower, but its script GUID has no saved scene or prefab reference under `Assets` in this scan.

## Gesture and focus flow

```mermaid
flowchart LR
    H[Right OVRHand] --> M[OVRMicrogestureEventSource]
    M --> N[MicroGestureUINavigatorInput]
    N --> U[UINavigator / Unity EventSystem]
    U --> B[Focused UI button or control]
    M --> C[MicroGestureCustomEvent]
    C --> P[Launcher reveal / Gallery carousel]
    H --> T[PinchAndTwistEventSource]
    T --> A[Active page PinchAndTwistCustomEvent]
    A --> S[Slider or caption ScrollRect]
```

- `Microgesture UI Input Right` owns the focus navigator, microgesture adapter, Meta event source, and custom twist source. Both gesture sources reference the right `OVRHand`; the twist source also references its skeleton. Left-hand tracking presence does not mean there is a left-hand navigation event source. [Scene wiring](../../Assets/Scenes/UI%20Quest%20Display.unity#L24866).
- Thumb swipe right/left moves focus right/left; swipe forward/backward moves up/down; thumb tap submits the selected control. Keyboard equivalents are U/H/J/K and Space, enabled in the scene. [Mapping](../../Assets/Scripts/MicroGestureUINavigatorInput.cs#L53).
- `UINavigator` sends uGUI move/submit events through `EventSystem`, with explicit/geometric neighbor fallback and pointer-click fallback for controls without submit handling. It does not cast hand rays or detect poke/grab interactions. The main default selectable is the Music button. [Navigation](../../Assets/Scripts/UINavigator.cs#L39).
- Map uses explicit page-local navigation links for its microphone, editable input, state-dependent Submit Entry button (Connect / Find destination / Use destination), Retry Connection, Change Room, and Change Destination controls. Dictation fills the field for review; submitting connects/searches, and a found destination requires confirmation. A separate Map heading and distance label keep connection/instruction text visible. The main scene uses phone-relative compass guidance, as requested: turn the flat phone to rotate the arrow. It is not calibrated to headset yaw. These controls reuse the existing focus/microgesture path without changing the rig, display-root placement, or following behavior. Physical gesture usability remains a device-test requirement. [Map flow and deployment boundary](camera-phone-and-navigation.md).
- `MicroGestureCustomEvent` adds page-specific UnityEvents. Gallery maps swipe left to ISDK sample `CarouselView.ScrollRight` and swipe right to `ScrollLeft`; this is separate from global focus navigation. Its exposed `OnTwistLeft`/`OnTwistRight` events are never invoked by this script. [Adapter](../../Assets/Scripts/MicroGestureCustomEvent.cs#L59), [gallery wiring](../../Assets/Scenes/UI%20Quest%20Display.unity#L29835).
- Pinch-and-twist begins after index pinch strength reaches 0.7, requires high-confidence data, and emits its start event after at least 5 degrees of twist. Release below 0.3 ends it. Ninety degrees maps to signed value +/-1, with a 1-degree deadband and 0.01 minimum emitted normalized delta. [Gesture source](../../Assets/Scripts/PinchAndTwistEventSource.cs#L78).
- Twist is measured from the change in the hand pointer-ray up vector around the negative current forward axis. Despite the helper's name, fingertip positions are not used in that angle calculation. Resolved thumb/index tip transforms are still required as a gate. [Angle calculation](../../Assets/Scripts/PinchAndTwistEventSource.cs#L166).
- In the redesigned shell, Camera and Music consume signed twist events through `RayBanFeatureScreen.Twist` as described below. The preserved legacy pages use `UpdateSliderOnPinchAndTwist` (sensitivity 1); legacy Captions uses `UpdateScrollOnPinchAndTwist` (scene sensitivity 3). Keyboard I/O belongs to those legacy adapters and is not a twist shortcut for the redesigned media pages. [Slider](../../Assets/Scripts/UpdateSliderOnPinchAndTwist.cs#L26), [scroll](../../Assets/Scripts/UpdateScrollOnPinchAndTwist.cs#L25).
- Gallery rebuilds from the picture taker's in-memory `CapturedPictures` list when enabled, instantiating `Assets/Prefabs/Default Carousel Picture.prefab` entries with `RawImage`. ISDK's sample `CarouselView` handles motion; the custom builder does not implement the scroll animation itself. [Builder](../../Assets/Scripts/CarouselManager.cs#L16).

## Implications for future work

- Preserve the microgesture/focus interaction model when extending this replication. A comprehensive ISDK ray/poke/grab rig would introduce a different interaction path; its absence is not proof that hand input is missing.
- The current sources consume optical Quest `OVRHand` data. They do not implement a wristband, EMG input, or a native Ray-Ban hardware connection.
- Keep page-specific handlers enabled only in their intended context. Global focus navigation and active page custom events can receive the same swipe/tap; ordering and unintended simultaneous actions need device validation.
- Required dependencies include a valid `EventSystem`, non-null gesture sources, correct UI navigation links, right hand and skeleton references, and page-local selection targets. `UINavigator.SendMove`/`SendSubmit` now return safely when no EventSystem exists.
- The twist source now ends a gesture on invalid/missing hand data, source disable, or application pause. The tip resolver still stops retrying after a populated skeleton lacks matching tip names; that pre-existing edge case is not a reproduced runtime failure.

## Restored media twist (2026-10-18)

`RayBanFeatureScreen.Twist.cs` reuses the single existing right-hand `PinchAndTwistEventSource` in the main scene. No new hand detector, input system, rig, scene reference, or settings change is needed. An optional serialized source assignment can disambiguate another scene containing multiple sources.

- While Camera is open with a fresh live frame, pinch the right index finger and thumb and rotate the hand. Positive/right twist increases centered digital zoom; negative/left twist decreases it, within 1x–3x. The zoom readout supports fractional values. The existing Zoom button still cycles whole-number stops, and capture consumes the same viewfinder crop.
- While Music is open and its existing player is available, the same gesture changes only that AudioSource's volume from 0–100%. The status line displays the percentage and the hidden legacy slider stays synchronized. Quick settings remains the independent global app gain. Adjusting volume never starts playback.
- Signed samples represent an absolute offset from pinch start; the adapter applies their incremental differences. Repeated samples do not accumulate, and reversing direction responds immediately after reaching a limit.
- Opening another page, hiding/disabling the display, pausing, losing camera availability, or receiving an invalid sample cancels the adjustment. A new page cannot adopt an already-held twist. Tracking loss and release arrive through the existing source's end event. Edit Mode sample/render copies do not subscribe.
- Physical microgesture focus/submit is suppressed once twist intent crosses its threshold, during active adjustment, and for a short release cooldown. Ordinary pinch/tap selection remains available before rotation intent. Keyboard Back/Escape remains available. Application pause is guarded; ordinary Editor window focus changes do not suspend the optical source, preserving background Link operation.

Validation: Unity compiled successfully; the existing-source UnityEvent Play Mode suite passed 118 checks covering Music gain/clamps, direction changes, lifecycle, cross-page isolation, and unavailable-camera behavior. The runtime reported HMD present, but no fresh camera frame arrived during the 12-second wait, so positive live zoom/crop checks were skipped. This suite does not generate physical hand motion or prove optical gesture usability. Physical Camera/Music gestures and a rebuilt standalone Android app still require testing. See media twist report (local-only archive: `Reports/2026-10-18-MediaTwist/README.md`; not included in this repository).

## Related documentation

- [Display/input script reference](../scripts/display-and-input.md)
- [Project overview](../project-overview.md)
- [Main scene](../scenes/ui-quest-display.md)


## Remaining feature connections (2026-10-18)

- `RayBanAssistantBridge` leases the existing AI Behaviour group and its Wit/Gemini/buffered TTS pipeline while the legacy page stays hidden. Listen explicitly starts recognition; Stop, closing the page and pausing cancel pending work. Text is rendered literally and paged using TMP layout; optional backend imagery is aspect fitted. Serialized old output references remain unchanged.
- `RayBanCaptionBridge` activates only the existing `LiveTranslationManager`, with old controls hidden. Start captions is explicit. Source/target languages and original/translated view operate on real backend state. Long transcripts show the latest layout page. The backend now serializes recognition transitions, rejects late callbacks and closes recognition on hide/pause/destroy. Network and microphone failures surface as local status messages.
- `RayBanMapBridge` leases the original MapSearch, PhoneTether, WalkingNavigation/provider and RouteMapView. The original renderer is temporarily placed in the compact route view and its transform is restored on release. The new input has runtime listener binding (authoring-time UnityEvent listeners do not survive scene serialization). Room connection, speech, place lookup, confirmation, route controls, zoom/orientation and credit links call existing controllers. Opening the page does not connect a remembered room automatically; Connect/Retry remain explicit. Closing Maps ends its phone session as the original page did.
- The phone still supplies GPS and must run the existing tracker with the required connectivity and location access. This UI integration does not add a native background location service.
- Tutorial navigation remains local. WhatsApp, Instagram, Messenger, Messages, Calls and notification samples have no connected service and keep DEMO/sample labels. Audio only and Do not disturb remain explicitly unconnected.
- Debug keyboard gesture shortcuts yield while a text input is focused; physical optical gesture callbacks are unchanged. Existing imported Latin/CJK font assets are reused as the new UI font fallbacks. Brightness binds late-created map graphics and fallback text submeshes.
- Preview rendering marks cloned feature controllers as presentation copies and disables copied map loaders; capturing a UI preview cannot release live service leases or start map downloads.

Validation reports: `Reports/2026-10-18-RayBanLiveControls/playmode-validation.txt` and `Reports/2026-10-18-RayBanLiveFeatures/offline-validation.txt`. These are Editor/offline checks, not proof of real microphone, AI/cloud, GPS, camera or Quest gesture behavior. See the dated reports for actual completed results.

Final October 18 validation passed 67 settings/media checks and 54 remaining-feature checks (121 total). UI renders were visually reviewed. The scene is saved/clean, Play Mode stopped, compilation idle, and the final Console had no errors and two environment warnings. Package/Player settings hashes are unchanged. Full implemented behavior and the required physical retest are recorded in `Reports/2026-10-18-RayBanLive/README.md`.

### Subsequent Quest Link check (October 18, 14:57)

The connected runtime identified `Meta_Link_Quest_3`. The Editor-only `RayBanQuestLinkValidation` passed 28 live smoke checks: fresh 1280 × 960 camera input (150 advancing frames in five seconds), zoom, one RAM-only capture and Photos binding, Assistant idle preparation, caption language controls, Maps idle lifecycle, UI brightness, and local music play/pause/resume. Optical hand data was tracked in 342 of 358 sampled Unity frames; physical navigation gestures were not exercised by the validator. See Link report (local-only archive: `Reports/2026-10-18-QuestLink/README.md`; not included in this repository).

Assistant initialization caused the installed Voice SDK to prewarm a physical microphone buffer. `Microphone.IsRecording` counted one active device after the page closed despite no active recognition request; the count returned to zero after Play Mode exited. That initial finding led to the subsequent microphone lifetime fix and focused regression (local-only archive: `Reports/2026-10-18-AssistantMic/README.md`; not included in this repository). Do not equate recognition request state alone with stopped physical microphone capture.

Final Link Console: zero errors and four warnings, including missing MRUK room data. The scene remained clean and Play Mode stopped. Actual recognition/TTS, translation, phone GPS/routes, gesture usability and standalone Android remain unverified in this run.
