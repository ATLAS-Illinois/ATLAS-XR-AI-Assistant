# Runtime and scene flow

Last updated: 2026-09-04

The current build has one entry scene. Most navigation is GameObject page activation within that scene, not SceneManager transitions.

```mermaid
flowchart TD
    Boot[UI Quest Display scene] --> Hidden[Display hidden; rig and input available]
    Hidden -->|Right thumb tap| Menu[Launcher]
    Menu -->|Focus plus submit| Music[Music]
    Menu --> AI[Assistant]
    Menu --> Camera[Camera]
    Menu --> Gallery[Gallery]
    Menu --> Captions[Captions / Translation]
    Menu --> Map[Map / Destination arrow]
    Camera -->|Gallery button| Gallery
    Gallery -->|Camera button| Camera
    Music -->|Close| Menu
    AI -->|Close| Menu
    Camera -->|Close| Menu
    Gallery -->|Close| Menu
    Captions -->|Close| Menu
    Map -->|Close| Menu
    Menu -->|Dismiss| Hidden
```

Gallery reads the camera's CapturedPictures list in memory when opened; taking a picture does not itself navigate to Gallery. AI/voice managers are outside the page group; page activation does not govern every service lifetime. See [AI lifecycle notes](../systems/ai-and-voice.md).

The imported Passthrough Camera API `StartScene` contains its own sample-selection/return flow. Those samples and imported ISDK/OpenAI/Voice scenes are excluded from the enabled build list. They are separate demonstrations, not hidden app screens. [All scenes](_catalog.md), [sample roles](imported-samples.md).
