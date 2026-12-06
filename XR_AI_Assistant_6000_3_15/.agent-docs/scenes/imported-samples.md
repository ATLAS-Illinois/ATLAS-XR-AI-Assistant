# Imported sample scenes

Last updated: 2026-09-04

## Build status and interpretation

All 28 scenes below are imported demonstrations. None is in `ProjectSettings/EditorBuildSettings.asset`; that file contains only `Assets/Scenes/UI Quest Display.unity`. Example assets can still be reused by the assistant, and their editor scripts can affect builds. A scene's presence does not prove its demonstration is an app feature.

Roles below were inferred from full owned/imported source reads, direct scene object/component references, and prefab roles. Package prefab internals were treated at the surface level. These scenes were not executed in this analysis. Per-scene metadata pages provide more detailed serialized inventories.

## Passthrough Camera API samples

Paths start at `Assets/PassthroughCameraApiSamples/`.

| Scene path | Role and important components |
| --- | --- |
| `StartScene/StartScene.unity` | Controller-operated sample launcher. `StartMenu`, `DebugUIBuilder`/UI helper prefabs, camera rig, and return helper. Generates buttons from configured build indices. |
| `CameraViewer/CameraViewer.unity` | View raw legacy camera feed in a canvas. Camera rig, `WebCamTextureManager`, `CameraViewerManagerPrefab`, EventSystem. |
| `BrightnessEstimation/BrightnessEstimation.unity` | Estimate ambient image brightness and toggle dark/light banners. Camera manager plus estimation manager/debugger prefabs. |
| `CameraToWorld/CameraToWorld.unity` | Demonstrate camera intrinsics, poses, projection rays, and frozen image alignment. Camera manager/canvas, head and camera markers, ray markers, controller input. |
| `ShaderSample/ShaderSample.unity` | Camera-fed water/reflection visual effect. Camera manager, shader manager prefab/material, camera rig, EventSystem. |
| `MultiObjectDetection/MultiObjectDetection.unity` | Local YOLO inference, annotated boxes, and environment-depth markers. Camera, detection, inference, depth-raycast, and menu managers. |

`StartMenu` loads selected scenes by build index; `ReturnToStartScene` loads index 0 on controller Start. Those links only make a coherent demonstration menu after configuring the sample scenes for a sample build. No custom script in the assistant's camera/phone/navigation system loads these scenes.

## Meta XR Interaction SDK 77.0.0 examples

Paths start at `Assets/Samples/Meta XR Interaction ​SDK/77.0.0/Example Scenes/` (the imported folder name includes an invisible character before `SDK`). All are standalone ISDK examples with package-provided interaction content. `PointableCanvasModule` and Quest hand/controller rig content occur across these scenes.

| Scene file | Demonstration role / observed content |
| --- | --- |
| `BodyPoseDetectionExamples.unity` | Body pose recognition; `MiniPoses`, `PoseFromBody`, and tracked-hand interaction rig content. |
| `ComprehensiveRigExample.unity` | Combined rig capabilities: hand/controller grab, distance grab, poke/ray canvases, locomotion hotspots, and a usable spray bottle. |
| `ConcurrentHandsControllersExamples.unity` | Simultaneous hand/controller interaction, button panel, hand-grab poses, and slingshot content. |
| `DistanceGrabExamples.unity` | Remote grabbing with hand/controller targets and reticles. |
| `GestureExamples.unity` | Gesture recognition and response examples, gesture visuals/audio, and hand rig. |
| `HandGrabExamples.unity` | Nearby hand-grab interactions and pose-constrained object handling. |
| `HandGrabUseExamples.unity` | Use a grabbed object; spray bottle nozzle/trigger and particle spray. |
| `HandOnHandInteraction.unity` | Interactions on/near the other hand, palm/fist poke interactors, and scrollable canvas menu. |
| `LocomotionExamples.unity` | Gesture/microgesture locomotion tutorials and destinations. |
| `PanelWithManipulators.unity` | Interactive canvas with manipulation controls and poke feedback. |
| `PokeExamples.unity` | Direct-touch UI/object interactions including palm and fist poke variants. |
| `PoseExamples.unity` | Hand-pose recognition and recognized-pose visuals. |
| `RayExamples.unity` | Distance pointing/selection examples with hand/controller interaction content. |
| `SnapExamples.unity` | Snapping grabbed objects into configured placements with authored hand-grab poses. |
| `TouchGrabExamples.unity` | Touch-grab interaction demonstrations. |
| `TransformerExamples.unity` | Manipulation/transformer demonstrations with tracked hands and UI module. |
| `UISetExamples.unity` | UI component examples with `ISDK_PokeInteraction`, `ISDK_RayInteraction`, and canvas root. |

These source directories contain scene assets but no local C# implementation files; behavior comes from installed package scripts and prefabs. No custom app scene transition into these examples was found. Keep their imported version separate from the currently installed package version when evaluating compatibility.

## Meta Voice SDK 77.0.0 examples

Paths start at `Assets/Samples/Meta - Voice SDK - Immersive Voice Commands/77.0.0/`.

| Scene path | Role and important content |
| --- | --- |
| `TTS Voices/TTSVoices.unity` | Voice/SSML effect selection, stream and cache controls, `TTSWitService`, TTSSpeaker panels, canvas, camera, EventSystem. |
| `TTS Lip Sync/TTSLipSync.unity` | Spoken audio driving blendshape and texture-flip lip-sync sample characters; `TTSSpeaker`, `TTSWitService`, Melinda/SHUB model prefabs. |

These are separate from the custom assistant's dictation, live caption, and translation workflow; the shared SDK does not imply the sample scenes run.

## OpenAI 8.6.4 examples

Paths start at `Assets/Samples/OpenAI/8.6.4/`.

| Scene path | Role and important content |
| --- | --- |
| `Assistant/OpenAIAssistantSample.unity` | `AssistantBehaviour`: hosted assistant/thread chat, image generation, recorded transcription, and spoken replies in a canvas UI. |
| `Chat/OpenAIChatSample.unity` | `ChatBehaviour`: chat-completion conversation, image tool, recorded transcription, and streamed TTS in a canvas UI. |
| `Realtime/OpenAIRealtimeSample.unity` | `RealtimeBehaviour`: realtime audio/text conversation, transcripts, and image tool in a canvas UI. |

All three have their own main camera, EventSystem, canvas/panel, configuration reference, and audio utilities. No custom app transition into them was found, and they are not the evidence for how `AIManager` implements the main assistant.

See [script reference](../scripts/camera-phone-and-samples.md) for the 39 imported C# files, and [camera/phone/navigation](../systems/camera-phone-and-navigation.md) for custom runtime functionality.
