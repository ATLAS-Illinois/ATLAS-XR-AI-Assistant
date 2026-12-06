# Project overview

Last updated: 2026-09-04

## Product intent

User-confirmed intent: recreate the Ray-Ban Meta Display experience using a Quest headset as the development/prototyping platform. The project is named `XR AI ASSISTANT`; it is not best understood as a general VR interaction demo. Its core is a small display with a launcher, focused controls, voice assistance, a viewfinder, captions, and lightweight navigation.

The existing source and scene support that intent. They do not establish feature-complete parity with the commercial product or native execution on Ray-Ban hardware. No neural wristband/EMG integration or deliberately monocular display implementation was found.

Publication note (2026-12-06): this page preserves the September 4 inventory. The redesigned launcher, walking routes, phone companion, and lifecycle fixes were added later. Use the [project README](../README.md), [handoff](../HANDOFF.md), and dated system updates for the current published behavior.

## September 4 feature map (historical)

| Feature | Actual implementation | Boundary |
|---|---|---|
| Display and launcher | Head-following world-space UI, six pages, fade transitions, hidden on startup | Quest stereo scene; no custom one-eye optical simulation |
| Input | Right OVRHand microgestures → focus navigation/submit; pinch-and-twist → contextual sliders/scrolling | Optical hand tracking, not wristband input; ISDK CarouselView reused |
| Assistant | Wit speech → Gemini text/image/QR context → answer and Wikipedia illustration → Wit TTS | Configured as a UIUC campus guide; service behavior not tested in this scan |
| Camera | Meta PassthroughCameraAccess preview, crop/zoom, capture, gallery | Captures kept in memory; no established persistent photo library or sharing |
| Captions/translation | Azure Speech continuous recognition/translation; five language selections | Translated text rather than speech translation; page-disable lifecycle needs attention |
| Music | Three bundled tracks with playback/seek/volume/artwork | Local player, no phone/streaming service connection |
| Phone location | TLS WebSocket relay receiving latitude/longitude/heading | Companion sender is external; no phone application or Bluetooth implementation in this project |
| Navigation | Gemini-grounded place lookup with UIUC context; GPS direction arrow and distance | Straight-line destination guidance, not a routing or map-tile engine |
| MR scene context | Active MRUK manager with scene loading/world locking configured | Presence does not prove custom room-aware app behavior |
| Object detection | Sentis/YOLO imported sample implementation | Not connected to the custom assistant's main runtime path |

## September 4 technical base (historical)

- Unity `6000.3.15f1`.
- Meta Core, Interaction SDK, Interaction SDK OVR, Voice, and MRUK resolve to `85.0.0`.
- Android Quest app, ARM64, IL2CPP, Oculus XR loader; one enabled scene.
- Unity uGUI/TextMeshPro; custom controllers compile through the default project assemblies.
- Gemini REST is called directly from custom code. The installed third-party OpenAI Unity package supports imported examples and is not the custom assistant's reasoning provider.
- Azure Speech `1.48.2`, WebSocketSharp, and ZXing are additional runtime dependencies.

See [platform configuration](systems/platform-and-configuration.md) and [asset roles](assets/overview.md).

## Important architectural distinctions

1. Hand rendering and hand-data consumers are already configured and implemented. Absence of ISDK RayInteractor/PokeInteractor/HandGrabInteractor is not evidence that the designed gesture UI lacks an input implementation. Successful device operation was not validated here.
2. Saved scene values override source defaults. The scene sets the UIUC persona, action-only assistant activation, hidden launcher startup, and head-follow placement.
3. Hiding a page is not equivalent to stopping every associated service. AI and voice managers sit outside the AI page, and Azure recognition lacks an OnDisable stop path.
4. Imported sample folders include assets actually reused by the app (carousel/UI components, TTS configuration, camera permission helper). Treating all sample content as disposable would be incorrect.
5. Source-present, scene-wired, and device-validated are distinct states. These documents establish the first two where evidence supports them; successful headset operation was not tested.

## Guidance for subsequent work

Prioritize the smart-glasses experience: fast reveal/dismiss, stable readable display placement, reliable focus and subtle gestures, bounded voice interactions, and predictable page/audio lifecycle. Maintain the existing right-hand/skeleton references when experimenting with other input rigs. Consider ray, poke, or grab only when explicitly useful to the product goal.

The main source entry points are `QuestDisplayUI`, `UINavigator`, `MicroGestureUINavigatorInput`, `PinchAndTwistEventSource`, `AIManager`, `WakeWordManager`, `LiveTranslationManager`, `PassthroughCameraPictureTaker`, `PhoneTether`, `MapSearch`, and `SpatialAirTag`. [Complete source map](scripts/_coverage.md).

The published project now includes a setup README and an intern handoff. This knowledge base preserves the older source inventory and implementation history; it does not replace those current entry points.
