# Display and input script reference

Last updated: 2026-09-04

All 13 scripts below were read in full, including their `.meta` GUIDs. Serialized usage was searched across all `Assets` scenes and prefabs. Twelve have references in `Assets/Scenes/UI Quest Display.unity`; `CanvasFollower` has none. Source inspection establishes intended behavior and saved wiring, not verified device operation.

| Script | Purpose and usage | Saved main-scene placement |
|---|---|---|
| [QuestDisplayUI.cs](../../Assets/Scripts/QuestDisplayUI.cs#L15) | Assign launcher, page/button entries, and shared CanvasGroup. Call `ShowPage`, `ShowMainMenu`, `HideMainMenu`, or `ShowMainMenuIfHidden` to manage mutually exclusive feature pages and fades. | `Quest Display UI`; launcher hidden on startup; six feature entries. |
| [UINavigator.cs](../../Assets/Scripts/UINavigator.cs#L5) | Requires a Unity EventSystem and navigable Selectables. Exposes directional movement and submit for whichever control holds focus. Default selection should be appropriate for the active page. | `Microgesture UI Input Right`; default Music button. |
| [MicroGestureUINavigatorInput.cs](../../Assets/Scripts/MicroGestureUINavigatorInput.cs#L3) | Put alongside `UINavigator`, assign `OVRMicrogestureEventSource`; bridges swipe/ThumbTap into focus movement/submit. U/H/J/K/Space keyboard test mode is optional. | `Microgesture UI Input Right`; right hand source; keyboard mode enabled. |
| [MicroGestureCustomEvent.cs](../../Assets/Scripts/MicroGestureCustomEvent.cs#L4) | Assign a Meta microgesture source and connect its UnityEvents to context-specific actions. It subscribes while enabled. Exposed twist events currently have no producing code. | Display root tap reveals launcher if all pages hidden. Gallery left/right events scroll the ISDK sample carousel. |
| [PinchAndTwistEventSource.cs](../../Assets/Scripts/PinchAndTwistEventSource.cs#L15) | Assign tracked `OVRHand` and `OVRSkeleton`; emits start, signed normalized twist, and end. A valid skeleton containing named thumb/index tip bones is effectively required. Tune pinch thresholds and twist angles on this shared source. | `Microgesture UI Input Right`, right hand/skeleton; scene defaults 0.7 start, 0.3 release, 5-degree activation, 90-degree full range. |
| [PinchAndTwistCustomEvent.cs](../../Assets/Scripts/PinchAndTwistCustomEvent.cs#L4) | Page-level relay from the shared twist source. Assign it to a page and connect consumers to its events. Keyboard I/O simulates rotation with `incrementKeyboardValue` controlling speed. | Music, Camera, Captions; keyboard speed 2, 2, 1 respectively. |
| [UpdateSliderOnPinchAndTwist.cs](../../Assets/Scripts/UpdateSliderOnPinchAndTwist.cs#L4) | Assign local twist adapter and Slider. Adjusts a 0..1 slider by gesture deltas; optional debug Slider shows raw signed values. Enable only for the intended page. | Music and Camera; sensitivity 1; optional debug Slider assigned for Music. |
| [UpdateScrollOnPinchAndTwist.cs](../../Assets/Scripts/UpdateScrollOnPinchAndTwist.cs#L4) | Assign local twist adapter and ScrollRect. Adjusts vertical normalized scroll position; sensitivity controls direction/rate. | Captions page; sensitivity 3. |
| [CarouselManager.cs](../../Assets/Scripts/CarouselManager.cs#L7) | Class is named `PassthroughCameraSamples.CapturedPicturesCarousel`, unlike the file name. Assign picture taker, content parent, and RawImage prefab. Rebuilds gallery on enable or explicit `RebuildCarousel`. | Gallery Carousel; source is Camera page picture taker; prefab is `Default Carousel Picture`. |
| [CanvasFollower.cs](../../Assets/Scripts/CanvasFollower.cs#L3) | Assign camera transform; snaps on enable and lerps a canvas toward a point in camera-forward direction. All camera references are required. | No serialized scene/prefab use found under `Assets`; alternative helper. |
| [FollowAtDistance.cs](../../Assets/Scripts/FollowAtDistance.cs#L4) | Assign target transform and distance. Late-updating follower with positional/rotational speed limits, optional yaw-only orientation, and `SnapNow` entry point. | Camera page; CenterEyeAnchor, 0.37 m, full rotation inheritance. |
| [SmoothFollow.cs](../../Assets/Scripts/SmoothFollow.cs#L3) | Assign head target and desired distance/height/tilt. Provides a smooth horizontal display follow. `requireOVRHeadset` stops motion without an HMD. `onlyUseYRotation` selects the main heading behavior. | Quest Display UI; CenterEyeAnchor; 0.37 m forward, -0.26 m height, 30-degree tilt. |
| [SelectOnEnable.cs](../../Assets/Scripts/SelectOnEnable.cs#L5) | Assign a target Selectable to establish focus as a page becomes active; requires EventSystem availability at that time. | Launcher and all six pages; Map target is null, others assigned. |

## External components directly used

- Meta Core `OVRMicrogestureEventSource` reads the associated `OVRHand.GetMicrogestureType()` and emits recognized gesture callbacks. Its installed implementation was read fully to verify this source is the project input provider.
- Meta Core `OVRHand` and `OVRSkeleton` supply pinch strength, confidence, pointer pose, and fingertip transform availability. The custom scripts do not require ISDK ray/poke/grab interactors for their focus-based path.
- ISDK sample `Oculus.Interaction.Samples.CarouselView` provides `ScrollLeft`/`ScrollRight` and content centering for the gallery. Its installed implementation was read fully. This is actual ISDK reuse, separate from hand-ray selection.
- Unity uGUI supplies EventSystem, Selectable navigation, Button submit, Slider, ScrollRect, CanvasGroup, and RawImage.

For interaction mappings, exact placement, lifecycle constraints, and the replication boundary, see [Display and input](../systems/display-and-input.md).
