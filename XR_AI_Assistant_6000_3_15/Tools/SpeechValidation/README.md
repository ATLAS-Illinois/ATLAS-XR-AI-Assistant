# Assistant speech regression validation

Install the .NET 10 SDK and open the project in Unity once so Package Manager restores the pinned Meta Voice SDK. Run from the project root:

```powershell
dotnet run --project Tools/SpeechValidation/SpeechValidation.csproj
```

The harness discovers `com.meta.xr.sdk.voice@*` under this project's `Library/PackageCache`; it does not depend on a particular cache hash. If the cache is absent, or contains multiple Voice package versions, it stops with an actionable error. You can explicitly select an existing package directory without copying or modifying the SDK:

```powershell
dotnet run --project Tools/SpeechValidation/SpeechValidation.csproj -p:VoiceSdkDirectory="C:/Unity/OtherProject/Library/PackageCache/com.meta.xr.sdk.voice@<cache-suffix>"
```

Replace the example path with the actual package root and use the version pinned by `Packages/packages-lock.json` (85.0.1 for this snapshot). Generated `bin/` and `obj/` output is ignored by Git. The harness does not restore Unity packages or change their source.

This offline console harness links the **actual** `Assets/Scripts/BufferedAssistantSpeech.cs` and the installed Voice 85.0.1 `RawAudioClipStream`, `BaseAudioClipStream`, and `IAudioClipStream` sources. It substitutes small service, speaker, and Unity time fixtures so loading, cancellation, playback, and timeouts are deterministic. It makes no network calls and uses no API credentials, microphone, camera, or headset.

October 12, 2026: **23/23 scenarios passed**: full download before playback, multi-phrase preloading, transport failures, incomplete/empty streams, eviction that would otherwise re-stream, stalled download, stalled playback, an endless advancing playback clock, cancellation during download and playback, a cancelled session's late cleanup not stopping its replacement, SDK playback failure, empty speech, missing service, unrelated cache preservation, speaker disable, actual SDK fixed-buffer sample loss despite completion, saturated/exact-capacity rejection, safe short raw audio, playback of the exact shorter preloaded chunks, and preservation of long words/Unicode pairs.

## Evidence for the mitigation

The installed Voice package is **85.0.1**. `UnityAudioPlayer` creates a looped one-second streaming `AudioClip`. Its `OnReadRawSamples` only advances by the samples returned. `BufferPoolAudioClipStream.ReadSamples` returns zero when no samples are available without clearing the destination buffer. This is a source-level path capable of repeating stale samples during starvation. It does **not** prove that the outdoor device incident had this exact cause; there is no captured audio-thread trace.

The installed raw stream also has a fixed capacity: the scene configures 15 seconds, while the default SDK text splitter allows 250 characters. `RawAudioClipStream.AddSamples` silently discards samples beyond capacity, and `TTSWit` then sets expected samples to the retained sample count. Thus `IsComplete` alone cannot prove that a whole synthesized phrase was retained. The harness reproduces this using the installed raw-stream source and checks that the helper rejects it before playback.

The project first splits input into at most 96 characters / 12 words per chunk, then applies the existing speaker's `GetFinalText` processors. It loads every resulting phrase completely using `TTSService.LoadAsync`, confirms `IsComplete`, positive sample count, unused fixed raw-buffer capacity, and unchanged runtime-cache object identity, then calls `SpeakQueuedTask` with the **same chunk array**. The character/word bounds reduce duration but do not guarantee it, so exact-capacity raw clips also fail closed; a readable answer remains available. The current configuration uses the default text splitter, empty prepend/append strings, a runtime cache, MARIA voice, and no persistent speech-event callbacks. Synthesis has a 30-second deadline. Playback has a five-second progress timeout plus its buffered duration (pitch-adjusted) and five seconds, measured with unscaled real time. The first sound starts later than streamed speech; text appears before speech loading.

The harness executes the installed raw-buffer implementation and validates the coordinator's decisions against simulated transport/playback. It does not execute the actual network service, speaker, Unity audio callback, physical output, or `AIManager`'s Unity lifecycle. Unity compilation and the following physical tests remain separate:

- Normal short and long answers through Link and standalone Quest.
- Hotspot throttling/disconnection before synthesis finishes: text stays readable; partial speech does not start; request terminates.
- New microphone activation while answering, page close/reopen, and headset suspend/resume: old speech and late responses do not resume.
- Continuous conversation if enabled: recognition begins after speech completes.
- Returning service errors and retrying a fresh request after a timeout.

No SDK/cache files, scene objects, XR settings, or audio components were modified. The application-level mitigation cannot repair an OS/audio driver fault or guarantee absence of headset DSP glitches.
