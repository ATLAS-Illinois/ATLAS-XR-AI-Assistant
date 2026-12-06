# UI Quest Display

Last updated: 2026-09-19 (Map stage two; other scene notes retain their original inspection date)

Source: `Assets/Scenes/UI Quest Display.unity`. This is the only enabled scene in `ProjectSettings/EditorBuildSettings.asset` and was also the active Unity Editor scene during inspection.

## Main objects

| Object | Purpose and components |
|---|---|
| Camera Rig | One OVRCameraRig/OVRManager with CenterEyeAnchor, stereo camera anchors, and native left/right optical hand Building Blocks |
| PointableCanvasModule | EventSystem and ISDK PointableCanvasModule; custom navigation sends events through Unity's focused selection |
| Quest Meta Display UI and Input / Quest Display UI | QuestDisplayUI, shared CanvasGroup, SmoothFollow, and menu-reveal MicroGestureCustomEvent |
| Microgesture UI Input Right | OVRMicrogestureEventSource, UINavigator, MicroGestureUINavigatorInput, PinchAndTwistEventSource; references existing right OVRHand/OVRSkeleton |
| Passthrough | OVRPassthroughLayer provides real-world background |
| Passthrough Camera | Meta.XR.PassthroughCameraAccess and imported PassthroughCameraPermissions |
| AI Behaviour | Persistent scene group for AIManager, AppVoiceExperience/WakeWordManager, Wit TTS service/cache/speaker |
| MRUK_Manager | MRUK, enabled; LoadSceneOnStartup and EnableWorldLock are set |
| Waypoint Arrow Root | Root associated with navigation visuals |

## Launcher and pages

The launcher is serialized active in the Editor, while its runtime setting `showMainMenuOnStart=false` hides it and all pages in Start. An editor-active object is not proof that a page is initially shown in the built app.

| Index | Launcher label | Page object | Feature owner |
|---:|---|---|---|
| 0 | Music | Audio Player | SimpleAudioPlayer and twist-to-slider adapter |
| 1 | Assistant | AI | ResetVoiceUIOnEnable, mic toggle; external AI/voice managers |
| 2 | Camera | Camera | PassthroughCameraPictureTaker, independent FollowAtDistance, twist-to-slider adapter |
| 3 | Gallery | Gallery Carousel | CapturedPicturesCarousel (file CarouselManager.cs), ISDK sample CarouselView |
| 4 | Captions | Captions Page | LiveTranslationManager, language controls, twist-to-scroll adapter; AppDictationExperience also present |
| 5 | Map | Map Page | PhoneTether, SpatialAirTag, MapSearch, TMP input, AppDictationExperience |

QuestDisplayUI wires launcher buttons to ShowPage at runtime. Page close buttons call ShowMainMenu. Launcher close calls HideMainMenu. Camera/Gallery buttons switch using indices 2 and 3. Gallery microgestures call CarouselView.ScrollRight/ScrollLeft. The camera capture button calls TakePicture.

Map repair update (2026-09-19): the saved Map Page now has Submit Entry (Connect / Find destination / Use destination), Retry Connection, Change Room, and Change Destination buttons, a Map heading, and a dedicated Distance Text. MapSearch owns the runtime button listeners. SelectOnEnable starts on the existing microphone toggle, and the controls use explicit local navigation. SpatialAirTag uses the separate distance label rather than overwriting instructions. The root display transform, existing close action, rig, and gesture sources are preserved. See the navigation system page for current recovery behavior and validation limits.

The subsequent compass correction selects SpatialAirTag.PhoneHeading in this scene, matching the user's requested phone-turn behavior. Its reusable component initializer still defaults to NorthUp; the saved scene assignment is authoritative for this app.

Stage two adds `WalkingNavigation` and `WalkingRouteProvider` on the same Map Page, linked by `MapSearch.walkingNavigation`. Its initially inactive `Walking Navigation Panel` contains the route viewport, next instruction, distance/time, status, visible attribution and focused Back/Start/End/Recalculate/orientation/zoom/credits controls. The controller temporarily hides the original ten Map children and disables the straight-line compass while showing this panel; Back restores them. The root rectangle, scale (0.00025), placement, camera rig and gesture sources are unchanged. Credits expose separate OSM copyright, map issue and TrailSplits links. The saved route endpoint is TrailSplits' HTTPS pedestrian API and the saved tile template is OSM Standard HTTPS XYZ.

Final Editor verification: one loaded scene, one OVRCameraRig and one EventSystem; Map Page and navigation panel inactive, controllers enabled, scene saved/clean, Play Mode stopped. See `Tools/MapValidation/README.md` for the 306 regression assertions, live public-route request, renderer check and remaining physical-device validation.

## Display and hand configuration

- Root follows CenterEyeAnchor at 0.37 m forward, -0.26 m height, yaw-only heading and 30-degree local X tilt. Camera page follows full rotation independently at 0.37 m.
- Launcher is approximately 0.238 by 0.165 m from saved rectangle/local scale/root scale; actual appearance was not measured on device.
- Project hand mode: HandsOnly; frequency Low.
- Live query found two OVRHand components, one camera rig, and one PointableCanvasModule; zero ISDK Hand/RayInteractor/PokeInteractor/HandGrabInteractor/PointableCanvas/RayInteractable/PokeInteractable components.
- Center-eye camera targets both eyes; no custom per-eye display configuration was established.

## Relationships

This scene changes feature pages rather than loading other scenes. Imported examples are not in the main build flow. Main page-local scripts are serialized directly here, so changing only the three custom prefab assets does not necessarily change the active app.

See [runtime/page flow](_flow.md), [display/input](../systems/display-and-input.md), [AI/voice](../systems/ai-and-voice.md), [camera/navigation](../systems/camera-phone-and-navigation.md), and [prefabs](../prefabs/app-ui.md).
