# Source coverage

Last updated: 2026-09-04

The scan inventories 68 C# source files: 29 app/editor/root files and 39 imported sample files. Feature-specific readers inspect every C# source file in full; this table records static usage. Main-scene references include directly serialized component references, not all indirect class calls or nested prefab components.

| Script | Lines | Direct main-scene reference |
|---|---:|---|

| `Assets/Editor/AutoSetupXR.cs` | 19 | No |
| `Assets/PassthroughCameraApiSamples/BrightnessEstimation/Scripts/BrightnessEstimationDebugger.cs` | 51 | No |
| `Assets/PassthroughCameraApiSamples/BrightnessEstimation/Scripts/BrightnessEstimationManager.cs` | 105 | No |
| `Assets/PassthroughCameraApiSamples/CameraToWorld/Scripts/CameraToWorldCameraCanvas.cs` | 62 | No |
| `Assets/PassthroughCameraApiSamples/CameraToWorld/Scripts/CameraToWorldManager.cs` | 206 | No |
| `Assets/PassthroughCameraApiSamples/CameraToWorld/Scripts/CameraToWorldRayRenderer.cs` | 18 | No |
| `Assets/PassthroughCameraApiSamples/CameraViewer/Scripts/CameraViewerManager.cs` | 31 | No |
| `Assets/PassthroughCameraApiSamples/MultiObjectDetection/DetectionManager/Scripts/DetectionManager.cs` | 188 | No |
| `Assets/PassthroughCameraApiSamples/MultiObjectDetection/DetectionManager/Scripts/DetectionSpawnMarkerAnim.cs` | 63 | No |
| `Assets/PassthroughCameraApiSamples/MultiObjectDetection/DetectionManager/Scripts/DetectionUiBlinkText.cs` | 35 | No |
| `Assets/PassthroughCameraApiSamples/MultiObjectDetection/DetectionManager/Scripts/DetectionUiMenuManager.cs` | 148 | No |
| `Assets/PassthroughCameraApiSamples/MultiObjectDetection/DetectionManager/Scripts/DetectionUiTextWritter.cs` | 87 | No |
| `Assets/PassthroughCameraApiSamples/MultiObjectDetection/EnvironmentRaycast/Scripts/EnvironmentRayCastSampleManager.cs` | 57 | No |
| `Assets/PassthroughCameraApiSamples/MultiObjectDetection/SentisInference/Editor/SentisModelEditorConverter.cs` | 77 | No |
| `Assets/PassthroughCameraApiSamples/MultiObjectDetection/SentisInference/Scripts/SentisInferenceRunManager.cs` | 247 | No |
| `Assets/PassthroughCameraApiSamples/MultiObjectDetection/SentisInference/Scripts/SentisInferenceUiManager.cs` | 225 | No |
| `Assets/PassthroughCameraApiSamples/MultiObjectDetection/SentisInference/Scripts/SentisObjectDetectedUiManager.cs` | 75 | No |
| `Assets/PassthroughCameraApiSamples/PassthroughCamera/Editor/PassthroughCameraEditorUpdateManifest.cs` | 83 | No |
| `Assets/PassthroughCameraApiSamples/PassthroughCamera/Scripts/PassthroughCameraDebugger.cs` | 52 | No |
| `Assets/PassthroughCameraApiSamples/PassthroughCamera/Scripts/PassthroughCameraPermissions.cs` | 93 | Yes |
| `Assets/PassthroughCameraApiSamples/PassthroughCamera/Scripts/PassthroughCameraUtils.cs` | 365 | No |
| `Assets/PassthroughCameraApiSamples/PassthroughCamera/Scripts/WebCamTextureManager.cs` | 137 | Ambiguous GUID match |
| `Assets/PassthroughCameraApiSamples/ShaderSample/Scripts/ShaderSampleManager.cs` | 31 | No |
| `Assets/PassthroughCameraApiSamples/StartScene/Scripts/DebugUIBuilder.cs` | 423 | No |
| `Assets/PassthroughCameraApiSamples/StartScene/Scripts/HandedInputSelector.cs` | 40 | No |
| `Assets/PassthroughCameraApiSamples/StartScene/Scripts/LaserPointer.cs` | 150 | No |
| `Assets/PassthroughCameraApiSamples/StartScene/Scripts/ReturnToStartScene.cs` | 62 | No |
| `Assets/PassthroughCameraApiSamples/StartScene/Scripts/StartMenu.cs` | 85 | No |
| `Assets/Samples/Meta - Voice SDK - Immersive Voice Commands/77.0.0/TTS Voices/Scripts/SimpleDropdownList.cs` | 397 | No |
| `Assets/Samples/Meta - Voice SDK - Immersive Voice Commands/77.0.0/TTS Voices/Scripts/TTSCacheToggle.cs` | 90 | No |
| `Assets/Samples/Meta - Voice SDK - Immersive Voice Commands/77.0.0/TTS Voices/Scripts/TTSFileToggle.cs` | 81 | No |
| `Assets/Samples/Meta - Voice SDK - Immersive Voice Commands/77.0.0/TTS Voices/Scripts/TTSSpeakerEffectSelect.cs` | 151 | No |
| `Assets/Samples/Meta - Voice SDK - Immersive Voice Commands/77.0.0/TTS Voices/Scripts/TTSSpeakerVoiceSelect.cs` | 92 | No |
| `Assets/Samples/Meta - Voice SDK - Immersive Voice Commands/77.0.0/TTS Voices/Scripts/TTSStreamToggle.cs` | 84 | No |
| `Assets/Samples/OpenAI/8.6.4/Assistant/AssemblyInfo.cs` | 2 | No |
| `Assets/Samples/OpenAI/8.6.4/Assistant/AssistantBehaviour.cs` | 442 | No |
| `Assets/Samples/OpenAI/8.6.4/Chat/AssemblyInfo.cs` | 2 | No |
| `Assets/Samples/OpenAI/8.6.4/Chat/ChatBehaviour.cs` | 342 | No |
| `Assets/Samples/OpenAI/8.6.4/Realtime/AssemblyInfo.cs` | 2 | No |
| `Assets/Samples/OpenAI/8.6.4/Realtime/RealtimeBehaviour.cs` | 466 | No |
| `Assets/Scripts/AIManager.cs` | 490 | Yes |
| `Assets/Scripts/APIConfig.cs` | 17 | No |
| `Assets/Scripts/CanvasFollower.cs` | 22 | No |
| `Assets/Scripts/CarouselManager.cs` | 55 | Yes |
| `Assets/Scripts/Editor/APIConfigWindow.cs` | 67 | No |
| `Assets/Scripts/FollowAtDistance.cs` | 102 | Yes |
| `Assets/Scripts/LiveCaptionManager.cs` | 142 | No |
| `Assets/Scripts/LiveTranslationManager.cs` | 208 | Yes |
| `Assets/Scripts/MapSearch.cs` | 453 | Yes |
| `Assets/Scripts/MicroGestureCustomEvent.cs` | 82 | Yes |
| `Assets/Scripts/MicroGestureUINavigatorInput.cs` | 76 | Yes |
| `Assets/Scripts/OnEnableActivateAI.cs` | 16 | No |
| `Assets/Scripts/PassthroughCameraPictureTaker.cs` | 246 | Yes |
| `Assets/Scripts/PhoneTether.cs` | 158 | Yes |
| `Assets/Scripts/PinchAndTwistCustomEvent.cs` | 69 | Yes |
| `Assets/Scripts/PinchAndTwistEventSource.cs` | 228 | Yes |
| `Assets/Scripts/QuestDisplayUI.cs` | 167 | Yes |
| `Assets/Scripts/ResetVoiceUIOnEnable.cs` | 23 | Yes |
| `Assets/Scripts/SelectOnEnable.cs` | 17 | Yes |
| `Assets/Scripts/SimpleAudioPlayer.cs` | 270 | Yes |
| `Assets/Scripts/SmoothFollow.cs` | 117 | Yes |
| `Assets/Scripts/SpatialAirTag.cs` | 102 | Yes |
| `Assets/Scripts/ToggleVoiceActivation.cs` | 30 | Yes |
| `Assets/Scripts/UINavigator.cs` | 125 | Yes |
| `Assets/Scripts/UpdateScrollOnPinchAndTwist.cs` | 65 | Yes |
| `Assets/Scripts/UpdateSliderOnPinchAndTwist.cs` | 68 | Yes |
| `Assets/Scripts/WakeWordManager.cs` | 128 | Yes |
| `GlobalSuppressions.cs` | 10 | No |

## Script identity ambiguity

The imported WebCamTextureManager.cs and MRUK PassthroughCameraAccess.cs metadata share GUID ef9a7893e57c04c0db4114c70954b915. The live main-scene component was verified as Meta.XR.PassthroughCameraAccess. A direct GUID match to the old sample script does not establish that its code executes. Imported sample GUIDs can also match their package-source copies; candidate paths are retained in scene inventories rather than silently choosing one.


## Coverage boundaries

- Scenes and prefabs: all serialized source text scanned for component/asset relationships; main scene also inspected live with read-only Unity queries.
- All assembly definitions parsed. Project settings, package manifests/locks, custom materials and config assets inspected for their role.
- Credentials: configuration structure/presence only; values are excluded from these documents.
- Third-party package internals and imported binary libraries are inventoried as dependencies, not exhaustively source-reviewed or decompiled.
- Images/audio/fonts/models, the APK, generated Library/Temp/native-build caches, and debug symbol output are inventoried rather than claimed to have been manually read or validated.
- This is an architecture/intent scan, not a runtime test, fidelity certification, or full bug/security audit.
