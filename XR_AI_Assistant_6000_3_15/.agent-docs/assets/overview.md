# Asset and dependency inventory

Inventory date: 2026-09-04; publication notes updated 2026-12-06. Counts below describe the historical scan, not this checkout.

At scan time Assets contains 1,043 files including 611 .meta files, 67 C# files, 29 scenes, 30 prefabs, 29 .asset files, 18 materials, 15 shaders, 4 shader graphs, 4 assembly definitions, and media/native dependencies. Root GlobalSuppressions.cs brings C# coverage to 68. Counts include third-party examples and libraries.

## App-facing assets

- `Assets/Textures`: launcher/card images, assistant/microphone icons, camera loading/error/default images, album art, navigation arrows, and debugging/reference imagery. Main-scene serialized references connect these to the corresponding pages. Images were inventoried by role/reference, not all visually inspected.
- `Assets/Audio`: the published `Beacon.wav`, `Daybreak.wav`, and `Orbit.wav` are synthesized demo replacements used by SimpleAudioPlayer; their matching artwork and GUIDs preserve the playlist wiring. Two other MP3s and two WAVs under sample directories are sample assets. Audio was not played as part of the scan.
- `Assets/Materials/RoundedBoxGradientUIDark.mat`: a translucent rounded UI gradient with an external shader reference. Main-scene styling references it.
- `Assets/UIThemeQuest Meta Display.asset`: ISDK UI theme values, fonts, animation-controller and gradient-material references. This is a theme asset, not a custom hand-input implementation.
- Published multilingual fonts use Noto Sans CJK Japanese/Simplified Chinese (`Assets/NotoSansCJKjp-Regular*`, `Assets/NotoSansCJKsc-Regular*`) and licensed Nanum Gothic (`Assets/NANUMGOTHIC.TTF` and SDF). They replace Windows-system-font sources while retaining the original GUIDs. Licenses are in `ThirdPartyNotices`. TextMeshPro/Liberation Sans and the display Noto Sans assets remain; source presence alone does not prove every language's glyph fallback.
- `Assets/Prefabs`: picture item, text tile button, and gallery UI described in [prefab documentation](../prefabs/app-ui.md).

## Configuration and binary dependencies

- The published Resources assets retain required Meta/runtime settings but omit private APIConfig, OpenAI credentials, DevAgent settings, and build information. Configure services locally; see [configuration](../systems/platform-and-configuration.md).
- `Assets/xrassistant.asset` and sample Wit configuration templates connect speech services after local configuration. Published token fields are blank; private Wit export ZIPs are excluded.
- `Assets/NuGet` contains the Unity NuGet editor integration. Ignored `Assets/Packages` binaries must be restored using `Tools/restore_packages.py`; the checked-in import templates preserve Android ARM64 and Editor/analyzer settings.
- ZXing supplies QR detection, WebSocketSharp supplies the location relay, and Azure Speech supplies translation. Camera access comes from MRUK's Meta.XR.PassthroughCameraAccess.
- The historical scan found no StreamingAssets payload. The repository now includes a browser phone companion under `Tools/PhoneTracker`; source publication does not deploy the separately hosted tracker or provide native background GPS.

## Imported visual/inference content

- PassthroughCameraApiSamples includes the local YOLO ONNX/Sentis model, class labels, camera/projection/debug prefabs, water shader demonstration, textures, and sample audio. These are separate examples; only established app references should be treated as main-app dependencies.
- Imported Voice lip-sync content includes model/face textures, lighting data, prefabs, and audio. No custom avatar/face-tracking feature was established.
- TextMeshPro shader/include files and sample shader graphs are imported rendering support, not a custom glasses optical model.

## Non-source project output

The root APK, Burst debug output folders, generated solution/project files, and Library/Temp/.utmp/Logs directories are generated/build/tooling artifacts. They were inventoried and excluded from claims of full source understanding. An existing build file does not prove that the current scene configuration or external-service credentials work.

See [source coverage](../scripts/_coverage.md) for exact scope and [project overview](../project-overview.md) for feature boundaries.
