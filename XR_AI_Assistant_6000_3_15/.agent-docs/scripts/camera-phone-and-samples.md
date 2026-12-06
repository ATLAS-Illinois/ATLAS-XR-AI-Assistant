# Camera, navigation, and imported sample scripts

Publication note (2026-12-06): dated validation results below are historical records from the local project. `Reports/` paths refer to a private local archive that is not included in this repository. They are not fresh test results for this checkout. See the [project README](../../README.md) for the published setup.

Last updated: 2026-10-12 (Map place-provider, pairing persistence, accuracy and phone-recovery entries)

## Coverage

The original 2026-09-04 scan read 45 C# files / 6,335 lines: four camera/navigation scripts, `Assets/Editor/AutoSetupXR.cs`, root `GlobalSuppressions.cs`, 27 Passthrough Camera sample scripts, and 12 Voice/OpenAI sample files. Those line counts describe that historical scan, not the revised files. Also read `ShaderSampleWater.shader` fully. The three Map scripts and local phone companion entries below were refreshed for the stage-one repair. Package internals were not treated as owned application code; imported gameplay was not rerun by this documentation update.

Related: [camera/phone/navigation system](../systems/camera-phone-and-navigation.md), [imported scene roles](../scenes/imported-samples.md).

## Main application and editor support

| Source path | Purpose and usage context |
| --- | --- |
| `Assets/Scripts/PassthroughCameraPictureTaker.cs` | Camera Page: bind modern Meta camera texture; zoom, capture a masked photo, flash/preview, and expose in-memory pictures for the gallery. Configure camera, mask, images, slider, and flash references. |
| `Assets/Scripts/PhoneTether.cs` | Map Page: validated four-digit pairing, explicit connection states, automatic/manual reconnect, room reset, and independent location/heading freshness. Saves a room only after a fresh fix, restores it on launch, and clears the saved room on reset. Pausing cancels/clears the session; resume reconnects. `HasUsableLocation` adds a 50 m known-accuracy guard while retaining unknown-accuracy legacy compatibility. Queues WebSocket callbacks and rejects old sessions/malformed data. Enhanced timestamps prevent heartbeat freshness inflation; legacy packets use receipt time. |
| `Assets/Scripts/MapSearch.cs` | Map Page: dictation fills reviewable/editable text; explicit Connect, Find destination, and Use destination stages. Photon/OpenStreetMap replaces model-generated coordinates; presents the selected name/address for confirmation. Fresh, usable GPS gates search/acceptance; remembered room, Change room/Retry connection/Change destination support recovery. Cancels/version-guards bounded HTTPS searches and scopes listeners to the active page. Existing `AIManager` field remains serialized but is not used for place search. |
| `Assets/Scripts/Navigation/DestinationSearchData.cs` | Pure request/response helper for Photon-compatible place search: cleaned queries, approximate origin relevance bias, bounded GeoJSON parsing, finite point coordinates, OSM identity, name/address matching, building/transit differentiation, 50 km range and ambiguity rejection. No model-coordinate fallback. |
| `Assets/Scripts/SpatialAirTag.cs` | Map Page: validated target state (including valid `(0,0)`), phone-relative compass selected in the main scene, and straight-line distance. NorthUp remains an alternative. Hides stale guidance and uses a dedicated distance label separate from status/instructions. |
| `Assets/Scripts/Navigation/WalkingNavigation.cs` | Map Page: confirmed destination route preview, Start/End, recovery, dynamic focused navigation, heading mode, zoom, and visible attribution/credits. Fresh/usable GPS gates route request/start/recalculation; guidance visibly pauses for stale/poor fixes. A starting point moved over 50 m triggers a new preview before Start. Back preserves the route while exposing existing pairing controls. |
| `Assets/Scripts/Navigation/WalkingRouteProvider.cs` | Page-local HTTPS POST client for TrailSplits/Valhalla pedestrian routes. Bounded parsing, timeout, request spacing and stale-callback cancellation; no mapping account/key. |
| `Assets/Scripts/Navigation/WalkingRouteData.cs` | Provider-neutral geographic route/maneuver models and GPS progress, off-route and arrival hysteresis. No Unity scene or network dependencies. |
| `Assets/Scripts/Navigation/RouteMapView.cs` | Walking Navigation Panel / Street map: Web Mercator projection, route overview/phone-follow modes, rotation, zoom, visible OSM tiles and seven-day disk cache. No extra canvas/camera. |
| `Assets/Scripts/Navigation/RouteMapGraphic.cs` | Runtime-created masked uGUI route, current-position and destination overlay; requires CanvasRenderer. |
| `Assets/Editor/AutoSetupXR.cs` | Editor initialization hook that switches active build target to Android. No scene attachment. |
| `GlobalSuppressions.cs` | Project-level code-analysis style suppressions for naming, accessibility modifiers, and implicit type usage. No runtime feature. |

`Tools/PhoneTracker/` is companion website source outside Unity's `Assets`: `tracker.js` manages sensors, freshness, relay sessions, and recovery; `app.js` binds the page controls; `index.html` preserves room/QR pairing. `config.example.js` contains empty deployment placeholders and `.gitignore` excludes local `config.js`. `tracker.test.cjs` simulates sensor/socket recovery without live location or relay access. Its README covers the protocol, deployment, and device checks. These local files have **not** changed `djmikelee.github.io/quad-tracker/`; deployment is a separate step.

## October 12 implementation and validation boundary

The local tracker now remembers only its room, accepts one strict `?room=1234` parameter, and provides existing-room entry and a copyable bookmark/home-screen link. Invalid/duplicate room parameters and inaccessible storage fail safely. Reload does not restart sharing automatically. Screen Wake Lock status and retry make automatic-sleep protection visible; hiding suspends the watch/socket and clears live readings, while returning resumes an already-active session with new sensor callbacks. Stop prevents that resume. GPS and heading payload fields/timestamps are unchanged.

The known-accuracy limit is 50 metres, in addition to 15-second location freshness; unknown accuracy is still accepted for the deployed legacy format. Unity saves a room after a fresh fix rather than after relay connection alone. **Change room** forgets it. No stored location history, Android manifest/player/provider change, or native background-location component is introduced.

The source changes do not establish new Unity compilation or physical-device acceptance. Phone-specific checks passed 30 simulated cases, JS syntax checks, and a background mobile-size UI review; see `Reports/2026-10-12-fixes/phone-tracker-validation.md`. The site remains unpublished. Actual phone/Quest location, network interruption, screen lock/unlock and outdoor route confirmation still require deployment and device testing. Browser wake lock cannot guarantee GPS when manually locked or backgrounded; a native companion is separate work. Historical camera/sample coverage and earlier validation remain unchanged below.

## Passthrough Camera sample shared infrastructure

Paths below start at `Assets/PassthroughCameraApiSamples/`.

| Relative source path | Purpose and usage context |
| --- | --- |
| `PassthroughCamera/Scripts/PassthroughCameraDebugger.cs` | Static filtered logging helper for the legacy camera samples. |
| `PassthroughCamera/Scripts/PassthroughCameraPermissions.cs` | Shared Android camera/scene permission requester. Used by sample camera prefab; also directly attached in the main assistant scene. An explicit caller must request permissions. |
| `PassthroughCamera/Scripts/PassthroughCameraUtils.cs` | Legacy sample camera support checks, Android camera enumeration/intrinsics, and pixel-to-world rays. Shared by viewing, projection, and detection samples. |
| `PassthroughCamera/Scripts/WebCamTextureManager.cs` | Legacy sample camera lifecycle with a selected eye/resolution and permission component. Used by the sample camera prefab; the modern assistant photo path uses `PassthroughCameraAccess` instead. |
| `PassthroughCamera/Editor/PassthroughCameraEditorUpdateManifest.cs` | Build preprocessor that checks/adds headset-camera permission in the Android manifest, with an editor dialog if missing. Runs independent of which sample scenes are built. |

## Camera demonstration scripts

| Relative source path | Purpose and usage context |
| --- | --- |
| `CameraViewer/Scripts/CameraViewerManager.cs` | `CameraViewer` scene/prefab: bind legacy camera feed to a RawImage and show permission state. |
| `BrightnessEstimation/Scripts/BrightnessEstimationManager.cs` | `BrightnessEstimation` scene/prefab: estimate brightness from camera pixels and publish averaged changes. |
| `BrightnessEstimation/Scripts/BrightnessEstimationDebugger.cs` | Same scene: display brightness and fire dark/light threshold events for banners. |
| `CameraToWorld/Scripts/CameraToWorldManager.cs` | `CameraToWorld` scene: visualize headset/camera poses and frustum rays, freeze/resume a snapshot with controller input, reset on recentering. |
| `CameraToWorld/Scripts/CameraToWorldCameraCanvas.cs` | Camera canvas prefab: present live frames or a copied snapshot and permission/debug text. |
| `CameraToWorld/Scripts/CameraToWorldRayRenderer.cs` | Ray marker helper: toggle the middle section of camera-frustum debug rays. |
| `ShaderSample/Scripts/ShaderSampleManager.cs` | `ShaderSample` manager prefab: set camera texture as the shader material input and show permission state. |

The companion `ShaderSample/Shaders/ShaderSampleWater.shader` creates a water/reflection-style effect from the camera feed, a normal map, and detail texture. It is sample visual content, not the assistant's photo processor.

## Local object-detection demonstration scripts

Paths below are relative to `Assets/PassthroughCameraApiSamples/MultiObjectDetection/`; all support the standalone `MultiObjectDetection` sample scene and its prefabs.

| Relative source path | Purpose and usage context |
| --- | --- |
| `DetectionManager/Scripts/DetectionManager.cs` | Coordinate camera readiness, model readiness, detection runs, pause state, and controller-triggered environment markers. |
| `DetectionManager/Scripts/DetectionSpawnMarkerAnim.cs` | Marker prefab: rotate model, face label toward wearer, store/display YOLO class name. |
| `DetectionManager/Scripts/DetectionUiBlinkText.cs` | Blink a sample UI label. |
| `DetectionManager/Scripts/DetectionUiMenuManager.cs` | Loading/start/no-permission UI and counts; emits pause changes and gates controller input. |
| `DetectionManager/Scripts/DetectionUiTextWritter.cs` | Typewriter label animation with optional sound and begin/end events. |
| `EnvironmentRaycast/Scripts/EnvironmentRayCastSampleManager.cs` | Environment-raycast prefab: check scene permission and return hit positions from camera rays. |
| `SentisInference/Scripts/SentisInferenceRunManager.cs` | Load the local model/labels, execute inference, and supply detection outputs to the UI. Requires matching converted model and input dimensions. |
| `SentisInference/Scripts/SentisInferenceUiManager.cs` | Convert output boxes/classes to pooled annotations and depth-raycast marker positions. Requires camera manager, detection canvas, and display assets. |
| `SentisInference/Scripts/SentisObjectDetectedUiManager.cs` | Size and place detection canvas from camera intrinsics and capture pose. |
| `SentisInference/Editor/SentisModelEditorConverter.cs` | Custom Inspector command that converts YOLO ONNX with non-max suppression and uint8 quantization to `Model/yolov9sentis.sentis`. |

## Imported sample launcher scripts

Paths below are relative to `Assets/PassthroughCameraApiSamples/StartScene/Scripts/`.

| File | Purpose and usage context |
| --- | --- |
| `StartMenu.cs` | Builds sample-selection buttons from scenes at build indices 1 onward, then loads the selected index. Assumes launcher occupies index 0. |
| `ReturnToStartScene.cs` | Persistent sample helper: controller Start returns to build index 0; manages a controller tooltip. |
| `DebugUIBuilder.cs` | Constructs sample menu UI using DebugButton/Label/Slider/Divider/Toggle/Radio/TextField prefabs and UIHelpers/LaserPointer. |
| `HandedInputSelector.cs` | Updates legacy OVRInputModule ray source to the active left/right controller anchor. |
| `LaserPointer.cs` | Legacy OVRCursor beam/hit visual with focus-loss/recovery handling. |

The launcher's assumptions are not the assistant's routing model: current build index 0 is `UI Quest Display`, and no imported sample scene is listed in build settings.

## Imported Meta Voice samples

Paths below start at `Assets/Samples/Meta - Voice SDK - Immersive Voice Commands/77.0.0/TTS Voices/Scripts/`. These support the sample `TTSVoices` scene and `TTSSpeakerPanel` prefab, not the main app's custom caption/translation managers.

| File | Purpose and usage context |
| --- | --- |
| `SimpleDropdownList.cs` | Reusable sample dropdown with generated toggle cells and option/index events. |
| `TTSCacheToggle.cs` | Switch among streaming/temporary/persistent/preload disk-cache modes and clear loaded TTS clips. |
| `TTSFileToggle.cs` | Cycle the Wit TTS output file/audio type and refresh cached audio. |
| `TTSStreamToggle.cs` | Toggle Wit TTS streaming and refresh cached audio. |
| `TTSSpeakerEffectSelect.cs` | Select character/environment SSML sound effects for a TTSSpeaker. |
| `TTSSpeakerVoiceSelect.cs` | Select among configured preset voice IDs for a TTSSpeaker. |

The separate imported `TTSLipSync` scene uses package TTS/lip-sync components and model prefabs; it introduces no additional C# files under this imported sample directory.

## Imported OpenAI samples

Paths below start at `Assets/Samples/OpenAI/8.6.4/`. Each sample uses its own `OpenAIConfiguration`, TMP chat UI, and streamed audio components. Their presence does not establish that the custom assistant uses OpenAI at runtime.

| Relative source path | Purpose and usage context |
| --- | --- |
| `Assistant/AssistantBehaviour.cs` | `OpenAIAssistantSample`: hosted assistant/thread conversation with streaming response UI, image-generation tool, audio transcription, and spoken replies; creates/deletes sample remote resources during its lifecycle. |
| `Assistant/AssemblyInfo.cs` | License comment only; no declarations/runtime behavior. |
| `Chat/ChatBehaviour.cs` | `OpenAIChatSample`: chat-completion history, streaming replies, image-generation function calls, recorded audio transcription, and text-to-speech. |
| `Chat/AssemblyInfo.cs` | License comment only; no declarations/runtime behavior. |
| `Realtime/RealtimeBehaviour.cs` | `OpenAIRealtimeSample`: realtime audio/text session with transcripts, image-generation tool, and suppression of recording during playback to avoid feedback. |
| `Realtime/AssemblyInfo.cs` | License comment only; no declarations/runtime behavior. |

Each OpenAI sample folder has its own `.asmdef`. These samples reference older model/API names in their source; current API availability was not tested or researched in this source-understanding pass.
