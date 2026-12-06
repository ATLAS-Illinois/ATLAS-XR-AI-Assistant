# AI and voice script usage

Last updated: 2026-10-12 (Assistant response/speech lifecycle; other entries retain their noted scan scope)

The original scan read all 10 scripts below in full, totaling 1,391 source lines at that time. All paths are relative to the project root. Scene/prefab/asset references were checked by script GUID across `Assets`. This reference documents intended usage and serialized wiring; see [system behavior and limitations](../systems/ai-and-voice.md).

| Script | Purpose and usage | Current scene placement |
|---|---|---|
| `Assets/Scripts/AIManager.cs` | Connect a `WakeWordManager`, passthrough camera, mic toggle, answer text, answer image, and optional Wit `TTSSpeaker`. Owns Gemini visual/text questions, temporary conversational memory, answer illustration, and response display. `AskGemini`/`DescribeGemini` are callable entry points; `ResetUI` and `ClearMemory` are separate operations. Live camera capture wins during XR; `debugPicture` is only a desktop Editor fallback with XR disabled. Missing/stalled/failed capture omits image/QR context instead of reusing a prior picture. Configure persona and models in the Inspector. | `AI Manager`, enabled in `UI Quest Display.unity`; original camera and debug-image assignments preserved. |
| `Assets/Scripts/BufferedAssistantSpeech.cs` | Plain C# per-answer helper created by `AIManager`. Chunks long input, fully loads speech through the existing service/voice/cache, rejects saturated fixed raw buffers, then awaits the SDK speaker with those exact chunks. Bounds download and playback using real time; stops/unloads only owned audio on cancellation or failure. Does not add a component or replace the SDK speaker. | No new scene component or serialized reference. |
| `Assets/Scripts/WakeWordManager.cs` | Connect `AppVoiceExperience`, mic-volume indicator, and transcription text. Call `Activate`/`DeActivate`; subscribe to `OnResponseDetected` for completed commands. `OnWakeWordDetected` is an activation event. Optional Wit-intent wake mode and keyboard L activation are available. | `Voice Recognition`, enabled; action-only mode, keyboard off. |
| `Assets/Scripts/ToggleVoiceActivation.cs` | Place on the assistant's mic UI; assign its Toggle and `WakeWordManager`. Bridges toggle changes to speech activation/deactivation while the component is enabled. | `Mic` in the AI interface. |
| `Assets/Scripts/ResetVoiceUIOnEnable.cs` | Assign the shared `AIManager`; enabling the page clears its visible answer/image/transcription. Does not clear chat memory. | `AI` page object. |
| `Assets/Scripts/OnEnableActivateAI.cs` | Optional panel helper: activate speech on enable, deactivate on disable. Requires `WakeWordManager`. | No serialized scene/prefab/asset reference found. |
| `Assets/Scripts/LiveTranslationManager.cs` | Assign a mic toggle, partial/history text, scroll view, source/target dropdowns, and original/translation view toggle. Uses Azure credentials from `APIConfig`; dropdowns must match the five language slots in the code. | `Captions Page`, initially inactive; references assigned. |
| `Assets/Scripts/LiveCaptionManager.cs` | Alternate caption-only flow using `AppDictationExperience`. Assign mic toggle, partial/history text, and optional scroll view; `ClearCaptions` clears accumulated text. | No serialized scene/prefab/asset reference found; the current page uses Azure translation. |
| `Assets/Scripts/SimpleAudioPlayer.cs` | Configure local `MusicTrack` entries with clips/artwork, playback buttons, sliders, and time labels. Uses an assigned/created `AudioSource`. Supports optional `OnScrubBegin`/`OnScrubEnd` event hooks. Enabling starts the current clip; disabling stops it. | `Audio Player`, initially inactive; three local tracks and UI references assigned. |
| `Assets/Scripts/APIConfig.cs` | Shared ScriptableObject schema for Gemini, PieSocket, and Azure configuration. Runtime clients load `Resources/API_Secrets`; source defaults are empty. | Locally created `Assets/Resources/API_Secrets.asset` (excluded from Git); loaded by code rather than attached to a GameObject. |
| `Assets/Scripts/Editor/APIConfigWindow.cs` | Use **ATLAS VR > API Setup** to create/edit/save the local configuration asset. Editor-only configuration tool, not a runtime component. | Unity menu; creates `Assets/Resources/API_Secrets.asset`. |

## Related assets and package dependencies

- `Assets/Scenes/UI Quest Display.unity`: all referenced custom components above are serialized directly into this scene; no custom prefab references were found for these script GUIDs.
- `Assets/xrassistant.asset`: Wit recognition configuration assigned to `AppVoiceExperience`. Credential values intentionally omitted.
- `Assets/Samples/Meta - Voice SDK - Immersive Voice Commands/77.0.0/TTS Voices/TTS Voices - WitConfiguration.asset`: configured for the scene's TTS service despite its location under imported sample content.
- `Assets/Plugins/zxing.unity.dll`: QR decoding dependency used by `AIManager`.
- `Assets/Packages/Microsoft.CognitiveServices.Speech.1.48.2/`: Azure speech managed/native dependency used by `LiveTranslationManager`, including Android ARM64 native files.
- Installed `com.meta.xr.sdk.voice` package manifest verified on 2026-10-12: **85.0.1**. Imported 77.0.0 sample asset paths do not imply the installed runtime is version 77.

The 2026-10-12 `AIManager` change gives each response one cancellation owner, rejects duplicate concurrent callbacks, aborts pending web requests on cancellation, and ignores stale UI/history updates. Mic activation, hidden AI response UI, manager disable/destruction, reset, or application pause ends that response. Optional automatic mic reactivation now waits for speech completion. Visible text survives speech and illustration failures. Public `AskGemini`/`DescribeGemini` signatures and serialized component assignments remain intact.

The speech helper has 23 passing offline scenarios in `Tools/SpeechValidation`. These execute the actual helper and installed raw audio-buffer source while simulating transport and speaker playback. Coverage includes rejection of fixed-buffer truncation despite the SDK reporting completion. They do not replace Unity compilation or physical headset tests. See the system page for the source-level starvation mechanism and device validation checklist.

The original documentation scan made no live API calls or Play Mode tests. The 2026-09-27 camera-selection follow-up compiled in Unity and completed a Play Mode smoke test with Quest Link active; the camera stream remained unavailable in MRUK. No external AI request was made during that test. See the system page for validation and remaining limitations.
