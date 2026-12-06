# Meta SDK 207 / Link camera validation

Date: 2026-09-27

## Change and rollback

- User approved upgrading the Meta SDK to resolve raw-camera unavailability over Link.
- Direct Core, All-in-One and MRUK dependencies changed from 85.0.0 to 207.0.0. Transitive packages follow the official All-in-One dependency set.
- A temporary local rollback backup was made before the upgrade, including a 1,091-file SHA256 inventory. It contained private configuration and is not published or a durable recovery source. Use Git history for repository recovery.
- No provider, input backend, render pipeline, manifest, build identity, scene or gesture migration was requested.
- SDK initialization added UI/sample tags to `ProjectSettings/TagManager.asset`; only the tag list changed. No existing tags or layers were removed. Existing Assets files, including the main scene and runtime scripts, match the backup.
- SDK 207 automatically created disabled `Assets/Resources/DevAgentSettings.asset`. A focused Editor-only `DisabledMetaDevAgentCredentialGuard` replaces its authentication field with the noncredential marker `disabled` while the feature is off, including after Meta's pre/post-build injection callbacks. Existing app API configuration and the actual Editor authentication token are untouched. Explicitly enabling DevAgent later requires completing its normal authentication setup. The guard and its .meta are published; the local DevAgent settings asset and its .meta are excluded.

## Diagnosis and source evidence

- SDK 85's observed Link test logged `CameraSetNativeTexture is only supported on Android` and `CameraGetLatestImage is only supported on Android`.
- MRUK 201 release notes introduce public PCA over Link: https://developers.meta.com/horizon/downloads/package/meta-xr-mr-utility-kit-upm/201.0/
- Installed MRUK 207 uses `CameraAcquireLatestCpuImage` / RGBA32 Texture2D / release in the public Editor branch. Existing `IsPlaying`, `IsUpdatedThisFrame`, and `GetTexture()` consumers remain compatible.
- Unity Package Manager reported 207.0.0 as compatible with Unity 6000.3.15f1. Editor was restarted for native plugin replacement.

## Checks

- Resolved installed versions: Core/MRUK/All/Interaction/Interaction.OVR/Platform/Haptics 207.0.0; Voice 85.0.1; Audio 85.0.0.
- C# compilation/import settled successfully, including the temporary camera diagnostic helper.
- Main scene clean; no missing scripts; one OVRCameraRig, two OVRHands, one EventSystem, one PassthroughCameraAccess.
- AIManager and PassthroughCameraPictureTaker both resolve the same modern camera component. The pre-existing sample/SDK script GUID collision was not altered.
- OVRPlugin reported 1.207.0 after restart.
- Connected physical Quest 3: Horizon OS display 2.7.0, Android 14, v207 branch, incremental build 52433670048800520. Link app 208.0.0.57.535 was shown by the user.
- Physical Quest Link scenario: 20-second metadata-only sample of the existing main-scene camera, without saving or sending images. Result: `Meta_Link_Quest_3`, camera playing, **1408 fresh-frame samples**, **1280x960** texture, **2054 valid tracked-hand samples** (combined hands). Sample counts are observations, not a camera-frame-rate measurement.
- User reported that passthrough is now visible. During the user's spoken Assistant test, the app logged a description of two monitors, sunglasses, headphones, and a laptop instead of the earlier camera-unavailable response. This corroborates live use; exact visual accuracy was not independently checked.
- No runtime errors were present in the sampled Link Console. Warnings included audio-output fallback, unsupported local dimming, boundary visibility, unavailable MRUK room data over Link, and an Account API timeout.
- Play Mode stopped; scene remained clean. The temporary Editor diagnostic script and its .meta were removed; subsequent import/compilation settled.
- The disabled DevAgent guard compiled and registered one prebuild callback with order 2147483647. Invoking only that callback without building verified the disabled asset contains the noncredential marker on disk. No full Android build was run.

## Remaining limitations

- MRUK 207 import emitted four shader errors across three unused URP shader assets (HighlightsAndShadows, InvisibleOccluder, SceneMeshDefault) because URP includes are absent. These are package shader issues, not C# compilation errors. Final `ShaderUtil.ShaderHasError` still returns true for all three. No referenced main-scene material uses the affected shader GUIDs; no URP package/pipeline change or PackageCache edit was made. Android build impact is untested. The fresh Console after subsequent script compilation contained only an Account API timeout warning; that does not resolve the cached shader errors.
- Meta warns that the retained Oculus provider is unsupported on Unity 6+. Actual test results do not establish official support.
- Android standalone build, Android camera permission flow, camera/gallery interaction, and full microgesture/twist acceptance need separate physical-device validation. The live hand-state samples do not prove every gesture interaction. Link results do not establish standalone outcomes.
