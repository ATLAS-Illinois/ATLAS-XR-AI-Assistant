# Imported prefab groups

Last updated: 2026-09-04

All 30 prefab files under Assets were read for serialized script, asset and source-prefab relationships. Three are app UI assets; the remaining 27 belong to imported examples.

| Group | Purpose |
|---|---|
| PassthroughCameraApiSamples/StartScene/Prefabs | Sample launcher/debug canvas helpers, buttons/sliders/toggles/text, return-to-start controls |
| PassthroughCameraApiSamples/PassthroughCamera/Prefabs | Legacy sample WebCamTextureManager wrapper |
| CameraViewer / CameraToWorld / BrightnessEstimation / ShaderSample prefabs | Example managers, camera image canvases, ray/camera projection visuals and shader/brightness demonstrations |
| MultiObjectDetection prefabs | Example inference manager, environment raycasting, detection menus and spawned markers; local model demo, separate from the app's Gemini vision path |
| Meta Voice TTS Voices prefabs | Voice/speaker configuration demonstration panels |
| Meta Voice TTS Lip Sync prefabs | Sample animated faces/material swapping and model assets; not evidence of custom app avatar support |

Source prefab dependencies and direct component references are recorded in the relevant [scene pages](../scenes/_catalog.md). Package-supplied prefabs under Library/PackageCache were resolved as dependencies; their entire internals were not exhaustively reviewed.

The main scene reuses sample-derived UI components and a sample TTS configuration. Sample-folder cleanup requires reference checks. [App UI prefabs](app-ui.md), [sample explanations](../scenes/imported-samples.md).
