# AI, voice, captions, translation, and music

Publication note (2026-12-06): dated validation results below are historical records from the local project. `Reports/` paths refer to a private local archive that is not included in this repository. They are not fresh test results for this checkout. See the [project README](../../README.md) for the published setup.

Last updated: 2026-10-12 (Assistant response/speech lifecycle; other system descriptions retain their noted scan scope)

## Role in the product

These systems implement the spoken assistant, visual question answering, caption/translation display, and music controls in the Quest recreation of the Ray-Ban Meta Display experience. The current assistant persona is specifically a University of Illinois Urbana-Champaign guide. The scripts implement real service integrations; this scan did not validate credentials, model availability, service responses, or microphone behavior on a headset.

Main scene: `Assets/Scenes/UI Quest Display.unity`. Script usage: [AI and voice scripts](../scripts/ai-and-voice.md).

## Assistant flow

1. The AI page's Mic toggle calls `ToggleVoiceActivation`, then `WakeWordManager.Activate()`.
2. The active `Voice Recognition` object uses Meta Voice SDK `AppVoiceExperience` to send microphone audio to Wit and show partial transcription. A completed response raises `OnResponseDetected`, which `AIManager.Start()` subscribes to.
3. `AIManager` obtains the recognized text and prepares image data for this request. Standalone, initialized/active Editor XR (including Quest Link), and a playing camera use the live camera path. It waits up to two seconds for `IsPlaying` and `IsUpdatedThisFrame`, copies the texture, and scans its pixels for QR content using ZXing. An assigned `debugPicture` is used only in the Editor with XR disabled and no playing camera; it is labeled as a test image in the request.
4. Text, optional JPEG camera image, previous conversation text, and the serialized persona go to Gemini. Google Search grounding is enabled in the scene. QR data is appended to the model input as a request to investigate its content; the code does not itself fetch or validate the QR destination.
5. The response's text before `[IMAGE: ...]` becomes the displayed/spoken answer. The tag becomes a Wikipedia search query; the first page's thumbnail is downloaded and cropped into a `RawImage`.
6. `BufferedAssistantSpeech` splits long input into short chunks, uses the assigned Meta Wit `TTSSpeaker` voice/service to download every processed speech phrase completely, rejects saturated fixed buffers, verifies those same completed clips remain cached, and then awaits `TTSSpeaker.SpeakQueuedTask` using the same chunk array. The current scene disables automatic microphone reactivation after answers; if enabled, it now occurs only after successful speech completion.

The camera is sampled for every assistant request when available, including questions that do not explicitly request vision. Conversation memory exists only in RAM and retains text plus a marker for earlier images, not all prior image bytes. `ClearMemory()` is exposed but no serialized scene callback or other custom-script call to it was found.

### Camera selection and failure handling (2026-09-27)

- `PrepareRequestVision()` produces request-local JPEG bytes, QR data, and camera status. A failed, absent, or stalled live stream never falls back to `debugPicture`. If capture/readback/encoding fails, the image and QR data are omitted and the request explains that no current view is available; prior conversation images must not be treated as the current view.
- GPU readback uses an owned `cameraPicture` buffer, separate from imported test textures and SDK-owned textures. Resizing/destruction releases that buffer. Temporary render targets and `RenderTexture.active` are restored through `finally`. The synchronous SDK texture copy has ordinary frame latency; checking a fresh SDK frame does not promise an exact current-display-frame capture.
- The existing serialized debug image and camera references are preserved. No scene, SDK, XR provider, permissions, or Player settings were changed. The response illustration remains a Wikipedia image, not a camera preview.
- Visual passthrough, Link screenshot composition, and raw camera access remain separate capabilities. During inspection, the headset's visual passthrough worked according to the user, but the camera component had `IsPlaying=false` and MRUK logged `CameraSetNativeTexture` / `CameraGetLatestImage is only supported on Android`. This script change does not fix that SDK/runtime limitation.

Validation: Unity 6000.3.15f1 completed script compilation/import without code errors. The main scene entered and exited Play Mode with XR active, one rig, and the original debug texture assignment. The saved scene, debug image, and its `.meta` retained identical SHA-256 hashes. The test did not call an external AI service. Runtime Console entries remained in Meta SDK/environment code: Android-only camera operations, scene/anchor loading, boundary visibility, and `PassthroughCameraAccess.Update` during exit. End-to-end live vision on Quest Link and standalone Android remains unverified.

Fourteen offline regression checks passed using the current method bodies with simulated Unity/Meta/network dependencies: live-over-debug selection, XR failure and stale-image/QR exclusion, desktop-only debug fallback, standalone behavior, readback/JPEG failures, buffer replacement/destruction, and render-target cleanup. The temporary source copy changed only access to the API-key field and `OnDestroy` for the harness; it used no real credentials or network calls. These checks establish routing and resource ownership, not physical camera or GPU behavior.

### Response and speech lifecycle (2026-10-12)

- The user reported an outdoor response becoming stuck repeating part of its speech. Installed Voice SDK 85.0.1 source shows a matching **possible mechanism**: `UnityAudioPlayer` loops a one-second streaming clip and advances only by the number of samples read; `BufferPoolAudioClipStream` returns zero without zeroing the destination on starvation. No device trace establishes that this was the particular incident's root cause.
- Fully buffering the answer before queued playback avoids network starvation during playback while preserving the existing speaker, service, voice preset, playback events, and audio source. Preloading uses the same `GetFinalText`/voice/cache path as the installed speaker. Cache identity is checked before playback; missing, failed, incomplete, or evicted audio produces a readable-answer fallback instead of starting a fresh partial stream.
- The installed raw audio stream silently drops samples beyond its fixed capacity (15 seconds in this scene), while transport completion still marks the retained samples complete. Before SDK preprocessing, input is split into chunks of at most 96 characters / 12 words, preserving long words and Unicode pairs; playback receives those exact chunks. This reduces phrase duration but is not a duration guarantee. A raw clip reaching its fixed sample-buffer length, including exact capacity, is rejected before playback because retained audio cannot then be distinguished from a truncated response. No scene duration or SDK source was changed.
- Synthesis has a 30-second real-time deadline. Playback has a five-second no-progress deadline and a total deadline based on buffered audio duration, source pitch, and five seconds of margin. A timeout stops the existing SDK speaker and unloads only this answer's clips; it never clears the shared cache. Speech begins later than streaming; the readable answer is already visible.
- Only one UI response runs at once. Duplicate response callbacks during that response are ignored. Deliberate mic activation cancels it, and later results cannot change UI, append history, or speak. Closing the existing AI page (observed through its assigned response text), resetting UI/memory, disabling/destroying the manager, and application pause also cancel pending work and speech. Cancellation is idempotent so an old continuation cannot stop its replacement.
- Gemini and illustration requests are cancellable and bounded (30 seconds per configured Gemini attempt, 8 seconds per image request, plus a two-second outer deadline margin). Illustration failure keeps the displayed answer and still attempts speech. Speech failure preserves the answer with an explicit voice-unavailable message. Gemini parsing tolerates missing candidate/content/parts and combines text parts. Existing camera selection, debug fallback, and request-local vision behavior remain.
- The implementation changes only `AIManager.cs`, the new plain C# helper `BufferedAssistantSpeech.cs`, offline tests, and these docs. It does not migrate XR, update packages, add audio sources/listeners, or change serialized scene references.

Validation for this follow-up: **23/23 offline speech scenarios passed** using the actual helper, the installed raw-buffer source, and simulated service/speaker/time. This includes actual fixed-buffer truncation and safe rejection, exact shorter queued chunks, late cancellation, replacement ownership, cache eviction, and stalled loading/playback. See `Tools/SpeechValidation/README.md`. Compilation in Unity and physical Link/standalone playback are separate checks; the offline suite does not establish a headset-level fix.

### Assistant microphone hardware cleanup (2026-10-18)

The Ray-Ban Assistant bridge now releases the installed Voice SDK's idle microphone hardware when closed or stopped. Its previous recognition cancellation left the default `Mic.ActivateOnEnable` prewarm running even with no active Wit request.

`AssistantMicrophoneLifetime` attaches at runtime to the existing shared `AudioBuffer`. It disables only that buffer's SDK `Mic` when both buffer and input recording are idle, allowing the SDK to stop hardware and cancel pending activation. It restores the same input before the buffer enters a new capture, including another feature's recording. Other active buffer owners and custom inputs are preserved. Opening Assistant still allows local SDK prewarming; speech submission requires Listen.

The bridge also invokes this cleanup through Stop, pause and disable/destroy. No SDK source, scene references or microphone device selection were changed. The focused test and its current validation status are in the microphone cleanup report (local-only archive: `Reports/2026-10-18-AssistantMic/README.md`; not included in this repository).

Validation: **24 focused checks passed on Quest 3 Link** at 15:05–15:06 on October 18. Physical recording returned to zero after close/Stop/rapid closure/page switching/bridge disable, reopening restarted real local capture, and another shared buffer owner survived Assistant close until its own release. Final Console had zero errors and four environment warnings; Play Mode stopped with a clean scene and zero recording devices. No recognition/cloud request or audio file capture was used. Spoken recognition and standalone Android are unverified by this focused test.

## Providers and configuration

| Capability | Implemented dependency | Scene/configuration evidence |
|---|---|---|
| Assistant reasoning and vision | Gemini REST `https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent` | `AIManager`, with search enabled and camera/debug texture assigned |
| Assistant speech recognition | Meta Voice SDK / Wit `AppVoiceExperience` | `Voice Recognition`; `sendAudioToWit: 1`, `usePlatformServices: 0`; `Assets/xrassistant.asset` |
| Spoken answers | Meta Wit `TTSSpeaker` and TTS service | Speaker preset `MARIA`; service uses the imported TTS Voices Wit configuration |
| Answer illustration | Wikipedia MediaWiki API at `https://en.wikipedia.org/w/api.php` | Page-image thumbnail search, not image generation |
| Live translation | Microsoft Cognitive Services Speech `TranslationRecognizer` | `LiveTranslationManager` on `Captions Page`; Azure Speech 1.48.2 managed library plus Android ARM64 native libraries |
| Music | Unity `AudioSource` and assigned `AudioClip` assets | `SimpleAudioPlayer` on `Audio Player`; three local tracks |

`AIManager` source defaults are `gemini-2.5-flash`, `gemini-3.0-flash`, and `gemini-2.5-flash-lite`. The existing scene overrides them with `gemini-2.5-flash`, `gemini-3-flash`, and `gemini-2.5-flash-lite`. These are observed strings, not verified current model IDs. HTTP 429/404/500/503 responses rotate through the configured models.

The scene's persona asks for UIUC campus recognition, course/registration information, short answers under 40 words, and an `[IMAGE]` tag for a Wikipedia illustration. This serialized prompt is app behavior data, not instructions for agents analyzing the repository.

The published checkout omits `Assets/Resources/API_Secrets.asset`. Each maintainer must create their own Gemini, PieSocket, and Azure configuration locally. `Assets/Scripts/Editor/APIConfigWindow.cs` edits it through **ATLAS VR > API Setup**. Its path and `.meta` path are ignored by `.gitignore`. The `APIConfig` class defaults are empty. Wit recognition and TTS have separate configuration templates with blank client-token fields; the main Wit app ID is also blank. Configure those with the intended service owner's app before testing, and do not commit populated tokens. No credential values were copied into these docs. A Unity Resources asset is client runtime configuration, not a server-side secrets store.

Although `com.openai.unity` is installed, the custom assistant path examined here calls Gemini rather than OpenAI. A legacy debug log says “CHAT GPT” in `WakeWordManager`; it does not identify the actual reasoning provider.

## Activation and page lifecycle

- `AI Manager` and `Voice Recognition` are enabled scene objects outside the inactive AI page. Hiding that page is different from disabling those managers.
- Scene settings: `WakeWordManager.onlyActivateFromAction: 1`, keyboard shortcut disabled, and `AIManager.activateVoiceAfterResponse: 0`. Despite its name, the current `WakeWordManager` is action-activated. Its optional continuous mode recognizes a Wit `wake_word` intent; no independent local wake-word engine is implemented in this script.
- Enabling the AI page runs `ResetVoiceUIOnEnable` and clears its visible answer, image, and transcription. It does not clear conversation memory. The separate `OnEnableActivateAI` helper has no scene/prefab/asset reference.
- `Captions Page` and `Audio Player` are initially inactive serialized objects. Their enabled components become relevant when the pages are shown.
- The scanned custom managers do not provide one central owner for the microphone, TTS playback, and music. Page switching and overlapping audio modes therefore require device validation.

## Captions and translation

The current Captions page uses **Azure `LiveTranslationManager`**, not the separate Meta-dictation `LiveCaptionManager` implementation. Source and target dropdown indices map to Spanish, English, Chinese, Korean, and Japanese. Source locales are `es-ES`, `en-US`, `zh-CN`, `ko-KR`, `ja-JP`; target codes are `es`, `en`, `zh-Hans`, `ko`, `ja`.

The mic toggle starts/stops continuous recognition. Changing language while listening restarts the recognizer. Azure callbacks store partial/final text behind a lock; Unity's `Update()` renders the original or translated view and accumulates history. The view toggle switches between original and translated text. This code produces translated captions, not translated speech synthesis. Recognition uses the SDK's default microphone configuration.

`LiveCaptionManager` remains an unreferenced alternate implementation: Meta `AppDictationExperience`, partial and full transcription, accumulated text, clear operation, and automatic relistening after stop/error. No scene/prefab/asset reference to its script GUID was found.

## Music

The published scene playlist contains three synthesized demo clips: “Beacon,” “Daybreak,” and “Orbit,” each credited to “XR Assistant Demo.” These replace the original local music/artwork while retaining the referenced asset GUIDs. The player supplies play/pause, looping playlist next/previous, seek, volume, artwork, and timing. There is no streaming-service or phone music integration in `SimpleAudioPlayer`.

Showing the player loads the current track from its beginning and automatically plays it. Hiding it stops playback. The saved `wasPlayingBeforeDisable` value is not used to resume playback. Track-end detection is present in code but was not tested for Unity's playback-end time/reset behavior.

## Implementation limits relevant to future work

- `HandleResponse` remains an `async void` event entry point but catches failures and guards/cancels each response. Conversation history still grows without a limit.
- Full-resolution GPU-to-CPU copies and synchronous QR scanning still happen during requests. The earlier cached-image reuse and unconditional Editor debug-image priority were fixed on 2026-09-27.
- `activateVoiceAfterResponse` remains off in the saved scene. If enabled it waits for successful speech completion; headset validation of continuous use is still needed.
- `LiveTranslationManager` stops/disposes on an explicit off toggle or destruction, not on `OnDisable`. Async start/stop calls have no transition guard or error recovery beyond logging cancellation. Its single pending-final-sentence slot can be overwritten if more than one final callback arrives before a frame consumes it.
- The unused Meta caption variant also has no `OnDisable` stop, and its relisten loop is controlled by its stored intent flag.

The original scan was read-only. The 2026-09-27 follow-up changed only Assistant image selection/lifecycle and its documentation; live camera success must be validated separately from compilation and visual passthrough.


## Redesigned display adapters (2026-10-18)

Music pinch-and-twist is restored through the existing right-hand optical source while the redesigned Music page is visible. `RayBanMusicBridge.SetVolume` clamps the existing AudioSource gain, synchronizes the legacy slider without invoking its callbacks, and leaves global app/Quest system volume and playback state unchanged. The status line shows the current music percentage. See [media twist behavior and validation](display-and-input.md#restored-media-twist-2026-10-18).

The saved Ray-Ban-style shell now leases the existing Assistant, translation and local music backends instead of activating their old pages. `RayBanAssistantBridge` preserves the AI manager's serialized text/image targets and exposes explicit Listen/Stop plus cancel-on-close. `RayBanCaptionBridge` exposes explicit start, source/target languages and original/translated text; `LiveTranslationManager` guards asynchronous recognition transitions and disposes recognition on hide/pause. `RayBanMusicBridge` preserves one existing AudioSource and keeps playback when the display is hidden. See [display/input](display-and-input.md#remaining-feature-connections-2026-10-18) and the dated offline validation reports for the current evidence boundary. Real speech/cloud playback still requires an end-to-end device test.
