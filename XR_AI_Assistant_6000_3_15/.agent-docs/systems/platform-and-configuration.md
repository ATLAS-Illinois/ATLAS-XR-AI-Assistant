# Platform, build, and configuration

Last updated: 2026-09-27 (approved Meta SDK 207 upgrade)

## Build identity

Source of truth: `ProjectSettings/ProjectSettings.asset`, `ProjectSettings/EditorBuildSettings.asset`, `ProjectSettings/ProjectVersion.txt`.

- Unity 6000.3.15f1; product XR AI ASSISTANT; company string Valem Studio.
- Android application identifier `com.ATLASVRMikeLee.XRAIASSISTANT`; version 0.1, bundle version code 1.
- Android ARM64 (`AndroidTargetArchitectures: 2`), IL2CPP (`scriptingBackend.Android: 1`), minimum Android API 32, automatic target Android API.
- Legacy Unity Input Manager selected (`activeInputHandler: 0`); custom keyboard test paths use UnityEngine.Input.
- One enabled scene: UI Quest Display. Existing root APK/debug artifacts are build outputs, not proof of a current successful build or test.
- Built-in rendering is configured at GraphicsSettings level (`m_CustomRenderPipeline: 0`); linear color space is selected. Preserve current configuration unless a task requires a rendering change.

## XR provider and capabilities

`Assets/XR/XRGeneralSettingsPerBuildTarget.asset` configures the Oculus loader for Android and Standalone. The manifest installs Oculus XR Plug-in 4.5.2. Presence of an OpenXR config-object key or ISDK_OPENXR_HAND define alone does not establish OpenXR as the active provider.

`Assets/Oculus/OculusProjectConfig.asset` sets HandsOnly/Low, scene support, boundaryless/passthrough, anchor support, and passthrough camera access. It disables body/face/eye tracking support and various optional features. This configuration enables capabilities but does not by itself mean the app implements all of them.

`Assets/Plugins/Android/AndroidManifest.xml` declares required hand tracking, passthrough, boundaryless/head tracking and permissions for hands, anchors, scene, headset camera, and boundary visibility. It declares Horizon OS minimum 68 and target 74; these are observed configuration values, not an external compatibility certification. Quest2/Pro/3/3S appear in the device list, while the app's camera-dependent behavior still needs capability-aware testing.

For changes to Meta-managed feature settings, use Meta's Project Setup/Android Manifest tools and inspect regenerated output. The checked-in manifest is not the full merged build manifest; dependencies/Unity can contribute additional declarations.

## Dependency roles

`Packages/manifest.json` and `packages-lock.json` install Meta Core/All-in-One/MRUK 207.0.0, Unity AI Assistant and Meta Unity MCP Extension, Sentis 2.2.0, uGUI, and the community OpenAI Unity package. The official All-in-One 207 dependency set resolves Interaction/OVR integration/Platform/Haptics 207.0.0, Audio 85.0.0, and Voice 85.0.1. The differing Audio/Voice versions are intentional upstream dependencies. The upgrade also resolves Unity Input System 1.19.0 and XR Hands 1.7.3; Player settings retain the legacy Input Manager and the Oculus 4.5.2 provider. Imported ISDK/Voice samples remain in 77.0.0 folders; imported OpenAI examples are under 8.6.4.

The September 27 upgrade was explicitly approved to enable public Passthrough Camera Access over Link. Core 207 retains the Oculus loader path but Meta marks it unsupported on Unity 6+ and recommends a separate OpenXR migration. That migration was not performed. Editor restart loaded OVRPlugin 1.207.0. Main-scene live inspection found one rig, two optical hands, one EventSystem, one PassthroughCameraAccess, no missing scripts, and both AIManager/PictureTaker camera references intact. See [SDK 207 validation](../validation/sdk207-link-camera.md) for runtime evidence and remaining limits.

`Assets/packages.config` and `Assets/NuGet.config` manage Azure Speech 1.48.2 and WebSocketSharp plus .NET support libraries. The published checkout restores these ignored binaries through `Tools/restore_packages.py`, which also applies the checked-in Android/Editor import settings; see the project README before opening Unity. ZXing is supplied separately as `Assets/Plugins/zxing.unity.dll`.

Four imported assembly definitions isolate three OpenAI example assemblies and the Voice TTS sample assembly. App scripts have no custom asmdef and use the default Unity assemblies; Editor scripts compile as editor-only code.

## Configuration assets

- APIConfig is loaded from `Resources/API_Secrets`, which is omitted from the published checkout and must be created locally. Its Gemini, PieSocket, and Azure settings are edited through ATLAS VR > API Setup. The asset/.meta are explicitly gitignored; do not copy values into documents or diagnostics.
- `Assets/xrassistant.asset` supplies a blank Wit recognition template. The main TTS service references a separately blank configuration under imported Voice samples. Configure your own app/token locally and keep these distinct from APIConfig.
- Private `Assets/Resources/OpenAIConfiguration.asset` is omitted. The published OpenAI sample configuration is a blank example and does not identify the main assistant backend.
- Meta resource assets hold runtime/audio/overlay/debugger/build settings. Their presence is not evidence of a custom feature.
- SDK 207 creates a disabled DevAgent settings asset. `Assets/Editor/DisabledMetaDevAgentCredentialGuard.cs` keeps its authentication field at a noncredential marker while disabled, including late pre/post-build callbacks; the app's existing API assets are outside this guard's scope.
- `Assets/UIThemeQuest Meta Display.asset`, its rounded gradient material, and ISDK sample UI assets contribute styling. See [asset overview](../assets/overview.md).
- Wit config export ZIP archives are private configuration snapshots and are excluded from this repository.

## Repository context

The project [README](../../README.md) and [handoff](../../HANDOFF.md) describe setup and maintenance. `.gitignore` excludes generated Unity/build files, private API settings, configuration exports, restored package binaries, and local reports. `AGENTS.md` records project constraints; agent tooling is not a runtime game component.

This scan changed only documentation and temporary analysis output. It did not regenerate manifests, install packages, compile the app, or contact its external services.
