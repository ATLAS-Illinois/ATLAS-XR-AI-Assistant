# Ray-Ban Meta Display replication on Quest — project knowledge

Last updated: 2026-09-04

Publication review: 2026-12-06. Start with the [project README](../README.md) and [intern handoff](../HANDOFF.md) for the published setup and current limitations. This knowledge base preserves a September inventory and dated October follow-ups; older sections are historical when a later update supersedes them. Counts and recorded test passes are snapshots, not a new validation of this checkout. Private `Reports/` evidence is omitted from the repository. Published API/Wit configuration is blank or omitted, and demo media/licensed fonts replace the original local assets.

Current UI update (2026-10-18): the saved scene uses a Ray-Ban-style twelve-app launcher with live app settings and adapters for Camera, Photos, Music, Assistant, Captions and Maps. Social app screens remain labeled samples. See [display/input](systems/display-and-input.md#ui-first-preview-mode) for the active preview behavior, preserved legacy features, controls and validation boundary. The older inventory below describes the underlying application.

## Quick context

The user's stated goal is a replication attempt of the Ray-Ban Meta Display experience, prototyped as a Unity application on Meta Quest. The app presents a compact, normally hidden, head-following launcher with Music, Assistant, Camera, Gallery, Captions, and Map pages. Right-hand optical microgestures and custom pinch-and-twist controls are intentional parts of that experience.

Treat this as a smart-glasses UX prototype. Preserve its focused selection and subtle gesture interaction model when suggesting changes; a large world-space ray/poke UI is an optional new mode, not an assumed missing requirement. The source does not establish reproduction of physical glasses optics or a neural wristband.

## Document map

- [Project overview and replication boundaries](project-overview.md)
- [Main scene and current wiring](scenes/ui-quest-display.md)
- [Runtime/page flow](scenes/_flow.md)
- [All 29 scenes](scenes/_catalog.md)
- [Imported example scene roles](scenes/imported-samples.md)
- Systems: [display/input](systems/display-and-input.md), [AI/voice/translation/music](systems/ai-and-voice.md), [camera/phone/navigation](systems/camera-phone-and-navigation.md), [platform/configuration](systems/platform-and-configuration.md)
- Prefabs: [app UI](prefabs/app-ui.md), [imported groups](prefabs/imported-groups.md)
- [Assets and dependency roles](assets/overview.md)
- Scripts: [complete coverage](scripts/_coverage.md), [display/input](scripts/display-and-input.md), [AI/voice](scripts/ai-and-voice.md), [camera/phone/examples](scripts/camera-phone-and-samples.md)
- [Scan configuration](<./_config.md>)

## Runtime flow

One scene is enabled: `Assets/Scenes/UI Quest Display.unity`. Camera, passthrough, optical hands, the gesture router, and service managers live in that scene. At startup, `QuestDisplayUI` hides the launcher and feature pages; a right-hand thumb tap can reveal the launcher, directional microgestures move focus, and selection opens a page. Feature activity is split between page-local components and persistent scene managers.

The assistant path is Wit speech recognition → Gemini with optional camera/QR context → visual response/Wikipedia thumbnail → Wit TTS. Captions/translation use Azure Speech. Navigation consumes relayed phone coordinates and heading; music uses local clips; the gallery uses in-memory camera images.

## Evidence and limitations

This scan read all 68 project C# files (29 app/editor/root and 39 imported sample files), inspected serialized relationships in 29 scenes and 30 prefabs, and examined the open main scene through read-only Unity queries. Package configuration, assembly definitions, build settings, and asset roles were reviewed. Binary dependencies, media, the existing APK, and generated caches were inventoried rather than source-reviewed or decompiled. No Play Mode session, headset test, network-provider test, or runtime modification was performed. Credential values are excluded.
