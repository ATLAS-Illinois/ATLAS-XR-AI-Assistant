using Meta.WitAi.TTS;
using Meta.WitAi.TTS.Data;
using Meta.WitAi.TTS.Utilities;
using Meta.Voice.Audio;
using UnityEngine;

// Deterministic offline integration fixtures for the actual project speech
// coordinator. SDK transport/audio is simulated; no credentials or network.
internal static class Program
{
    private static int passed;
    private static void Assert(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    internal static async Task Frames(int count)
    {
        for (int i = 0; i < count; i++) await Task.Yield();
    }

    private static async Task Expect<T>(Task task) where T : Exception
    {
        try { await task; }
        catch (T) { return; }
        throw new Exception("Expected " + typeof(T).Name);
    }

    private static TTSSpeaker Speaker() => new TTSSpeaker { TTSService = new TTSService() };

    private static void Run(string name, Func<Task> test)
    {
        var pump = new Pump();
        SynchronizationContext.SetSynchronizationContext(pump);
        Time.realtimeSinceStartup = 0f;
        Task task = test();
        int steps = 0;
        while (!task.IsCompleted && pump.callbacks.Count > 0 && steps++ < 5000)
        {
            Time.realtimeSinceStartup += 0.1f;
            var callback = pump.callbacks.Dequeue();
            callback.Item1(callback.Item2);
        }
        Assert(task.IsCompleted, name + ": test deadlock");
        task.GetAwaiter().GetResult();
        passed++;
        Console.WriteLine("PASS " + name);
    }

    private static void Main()
    {
        Run("download finishes before any playback", async () =>
        {
            var speaker = Speaker();
            speaker.TTSService.Loader = async clip =>
            {
                await Frames(12);
                Assert(speaker.SpeakCount == 0, "Partial audio must not start");
                clip.Complete();
                return "";
            };
            await new BufferedAssistantSpeech(speaker).SpeakAsync("hello", () => { });
            Assert(speaker.SpeakCount == 1 && speaker.TTSService.Cache.Count == 0, "Playback and cleanup");
        });

        Run("all phrases buffered and events remain on SDK path", async () =>
        {
            var speaker = Speaker();
            speaker.Phrases = new List<string> { "first", "second" };
            await new BufferedAssistantSpeech(speaker).SpeakAsync("answer", () => { });
            Assert(speaker.PlayedClips == 2 && speaker.TTSService.Unloads == 2, "All clips used and released");
        });

        Run("transport error does not speak partial audio", async () =>
        {
            var speaker = Speaker();
            speaker.TTSService.Loader = clip => Task.FromResult("offline");
            await Expect<InvalidOperationException>(new BufferedAssistantSpeech(speaker).SpeakAsync("hello", () => { }));
            Assert(speaker.SpeakCount == 0 && speaker.TTSService.Cache.Count == 0, "Failed load cleanup");
        });

        Run("incomplete stream rejected even after load completes", async () =>
        {
            var speaker = Speaker();
            speaker.TTSService.Loader = clip =>
            {
                clip.loadState = TTSClipLoadState.Loaded;
                clip.clipStream.AddSamples(new float[100], 0, 100);
                return Task.FromResult("");
            };
            await Expect<InvalidOperationException>(new BufferedAssistantSpeech(speaker).SpeakAsync("hello", () => { }));
            Assert(speaker.SpeakCount == 0, "No partial streaming fallback");
        });

        Run("zero sample response rejected", async () =>
        {
            var speaker = Speaker();
            speaker.TTSService.Loader = clip =>
            {
                clip.loadState = TTSClipLoadState.Loaded;
                return Task.FromResult("");
            };
            await Expect<InvalidOperationException>(new BufferedAssistantSpeech(speaker).SpeakAsync("hello", () => { }));
            Assert(speaker.SpeakCount == 0, "Empty clip must not play");
        });

        Run("cache eviction fails closed instead of re-streaming", async () =>
        {
            var speaker = Speaker();
            speaker.Phrases = new List<string> { "first", "second" };
            speaker.TTSService.Loader = clip =>
            {
                clip.Complete();
                if (clip.clipID == "second") speaker.TTSService.Cache.Remove("first");
                return Task.FromResult("");
            };
            await Expect<InvalidOperationException>(new BufferedAssistantSpeech(speaker).SpeakAsync("hello", () => { }));
            Assert(speaker.SpeakCount == 0, "Never re-download on playback");
        });

        Run("download watchdog uses real time", async () =>
        {
            var speaker = Speaker();
            speaker.TTSService.Loader = clip => new TaskCompletionSource<string>().Task;
            await Expect<TimeoutException>(new BufferedAssistantSpeech(speaker).SpeakAsync("hello", () => { }));
            Assert(Time.realtimeSinceStartup >= 30f && speaker.SpeakCount == 0 && speaker.TTSService.Unloads == 1, "Bounded stalled load");
        });

        Run("frozen playback stops within progress watchdog", async () =>
        {
            var speaker = Speaker();
            speaker.Play = () => new TaskCompletionSource<bool>().Task;
            await Expect<TimeoutException>(new BufferedAssistantSpeech(speaker).SpeakAsync("hello", () => { }));
            Assert(Time.realtimeSinceStartup < 6f && speaker.SpeakingClip == null, "Stalled playback stopped");
        });

        Run("advancing but endless playback has absolute deadline", async () =>
        {
            var speaker = Speaker();
            speaker.AdvanceSamplesOnRead = true;
            speaker.Play = () => new TaskCompletionSource<bool>().Task;
            await Expect<TimeoutException>(new BufferedAssistantSpeech(speaker).SpeakAsync("hello", () => { }));
            Assert(Time.realtimeSinceStartup < 8f && speaker.SpeakingClip == null, "Total duration bound");
        });

        Run("cancel download prevents late completion from speaking", async () =>
        {
            var speaker = Speaker();
            bool cancelled = false;
            var completion = new TaskCompletionSource<string>();
            speaker.TTSService.Loader = clip => completion.Task;
            var speech = new BufferedAssistantSpeech(speaker);
            Task task = speech.SpeakAsync("hello", () => { if (cancelled) throw new OperationCanceledException(); });
            await Frames(2);
            cancelled = true;
            speech.Stop();
            await Expect<OperationCanceledException>(task);
            completion.SetResult("");
            await Frames(2);
            Assert(speaker.SpeakCount == 0, "Late callback ignored");
        });

        Run("cancel active speech releases clips", async () =>
        {
            var speaker = Speaker();
            bool cancelled = false;
            speaker.Play = () => new TaskCompletionSource<bool>().Task;
            Task task = new BufferedAssistantSpeech(speaker).SpeakAsync("hello", () => { if (cancelled) throw new OperationCanceledException(); });
            await Frames(2);
            cancelled = true;
            await Expect<OperationCanceledException>(task);
            Assert(speaker.SpeakingClip == null && speaker.TTSService.Cache.Count == 0, "Cancelled audio stopped");
        });

        Run("old finally cannot stop replacement response", async () =>
        {
            var speaker = Speaker();
            speaker.TTSService.Loader = clip => clip.clipID == "old"
                ? new TaskCompletionSource<string>().Task : TTSService.LoadComplete(clip);
            var old = new BufferedAssistantSpeech(speaker);
            Task oldTask = old.SpeakAsync("old", () => { });
            await Frames(1);
            old.Stop();
            speaker.Play = async () => { await Frames(10); };
            Task replacement = new BufferedAssistantSpeech(speaker).SpeakAsync("new", () => { });
            int stops = speaker.StopCount;
            await Expect<OperationCanceledException>(oldTask);
            Assert(speaker.StopCount == stops && speaker.SpeakingClip != null, "Old cleanup must be idempotent");
            await replacement;
        });

        Run("SDK playback failure is surfaced and cleaned up", async () =>
        {
            var speaker = Speaker();
            speaker.Play = () => Task.FromException(new InvalidOperationException("audio failed"));
            await Expect<InvalidOperationException>(new BufferedAssistantSpeech(speaker).SpeakAsync("hello", () => { }));
            Assert(speaker.SpeakingClip == null && speaker.TTSService.Cache.Count == 0, "Failure cleanup");
        });

        Run("empty text does not request synthesis", async () =>
        {
            var speaker = Speaker();
            await new BufferedAssistantSpeech(speaker).SpeakAsync("   ", () => { });
            Assert(speaker.TTSService.Loads == 0 && speaker.SpeakCount == 0, "No empty request");
        });

        Run("missing service fails without adding audio components", async () =>
        {
            var speaker = Speaker();
            speaker.TTSService = null;
            await Expect<InvalidOperationException>(new BufferedAssistantSpeech(speaker).SpeakAsync("hello", () => { }));
            Assert(speaker.SpeakCount == 0, "No playback without service");
        });

        Run("cleanup retains unrelated SDK cached audio", async () =>
        {
            var speaker = Speaker();
            speaker.TTSService.Cache["unrelated"] = new TTSClipData { clipID = "unrelated" };
            await new BufferedAssistantSpeech(speaker).SpeakAsync("hello", () => { });
            Assert(speaker.TTSService.Cache.ContainsKey("unrelated"), "Shared cache must not be cleared");
        });

        Run("speaker disable cancels stalled playback", async () =>
        {
            var speaker = Speaker();
            speaker.Play = () => new TaskCompletionSource<bool>().Task;
            Task task = new BufferedAssistantSpeech(speaker).SpeakAsync("hello", () => { });
            await Frames(2);
            speaker.isActiveAndEnabled = false;
            await Expect<OperationCanceledException>(task);
            Assert(speaker.SpeakingClip == null, "Disabled speaker is stopped");
        });

        Run("installed SDK can falsely mark truncated 15-second raw audio complete", () =>
        {
            // This is the installed, unmodified SDK class, not a fixture model.
            var raw = new RawAudioClipStream(1, 10, 1.5f, 15f);
            raw.AddSamples(new float[200], 0, 200); // 20 seconds into a 15-second stream.
            raw.SetExpectedSamples(raw.AddedSamples); // TTSWit's actual completion behavior.
            Assert(raw.AddedSamples == 150 && raw.ExpectedSamples == 150 && raw.IsComplete,
                "Regression fixture must expose SDK's dropped samples and false completeness");
            return Task.CompletedTask;
        });

        Run("saturated installed raw stream never plays or reports success", async () =>
        {
            var speaker = Speaker();
            speaker.TTSService.Loader = clip =>
            {
                var raw = new RawAudioClipStream(1, 10, 1.5f, 15f);
                raw.AddSamples(new float[200], 0, 200);
                raw.SetExpectedSamples(raw.AddedSamples);
                clip.clipStream = raw;
                clip.loadState = TTSClipLoadState.Loaded;
                return Task.FromResult("");
            };
            await Expect<InvalidOperationException>(new BufferedAssistantSpeech(speaker).SpeakAsync("slow speech", () => { }));
            Assert(speaker.SpeakCount == 0 && speaker.TTSService.Cache.Count == 0, "Truncation fails before any spoken answer");
        });

        Run("exact raw capacity fails closed because loss cannot be distinguished", async () =>
        {
            var speaker = Speaker();
            speaker.TTSService.Loader = clip =>
            {
                var raw = new RawAudioClipStream(1, 10, 1.5f, 15f);
                raw.AddSamples(new float[150], 0, 150);
                raw.SetExpectedSamples(raw.AddedSamples);
                clip.clipStream = raw;
                clip.loadState = TTSClipLoadState.Loaded;
                return Task.FromResult("");
            };
            await Expect<InvalidOperationException>(new BufferedAssistantSpeech(speaker).SpeakAsync("slow speech", () => { }));
            Assert(speaker.SpeakCount == 0, "Exact capacity cannot claim a complete answer");
        });

        Run("short installed raw stream can play", async () =>
        {
            var speaker = Speaker();
            speaker.TTSService.Loader = clip =>
            {
                var raw = new RawAudioClipStream(1, 10, 1.5f, 15f);
                raw.AddSamples(new float[50], 0, 50);
                raw.SetExpectedSamples(raw.AddedSamples);
                clip.clipStream = raw;
                clip.loadState = TTSClipLoadState.Loaded;
                return Task.FromResult("");
            };
            await new BufferedAssistantSpeech(speaker).SpeakAsync("short speech", () => { });
            Assert(speaker.SpeakCount == 1, "Safe raw stream remains playable");
        });

        Run("long answers play the exact shorter preloaded chunks", async () =>
        {
            var speaker = Speaker();
            string text = string.Join(" ", Enumerable.Repeat("navigation words", 28));
            string[] chunks = BufferedAssistantSpeech.SplitSpeechInput(text);
            Assert(chunks.Length > 1 && chunks.All(c => c.Length <= 96 && c.Split(' ').Length <= 12), "Bounded text chunks");
            Assert(string.Join(" ", chunks) == text, "Words are preserved");
            await new BufferedAssistantSpeech(speaker).SpeakAsync(text, () => { });
            Assert(speaker.LastQueuedTexts.SequenceEqual(chunks) && speaker.PlayedClips == chunks.Length,
                "Playback must not recreate original long SDK phrases");
        });

        Run("unbroken text and surrogate pairs are preserved across chunks", () =>
        {
            string text = new string('x', 95) + "\ud83d\ude80" + new string('y', 130);
            string[] chunks = BufferedAssistantSpeech.SplitSpeechInput(text);
            Assert(string.Concat(chunks) == text && chunks.All(c => c.Length <= 96), "Long word content is not truncated");
            Assert(chunks.All(c => !char.IsLowSurrogate(c[0]) && !char.IsHighSurrogate(c[c.Length - 1])), "Unicode pairs stay together");
            return Task.CompletedTask;
        });
        Console.WriteLine($"{passed}/{passed} offline speech scenarios passed.");
    }

    private sealed class Pump : SynchronizationContext
    {
        internal readonly Queue<(SendOrPostCallback, object)> callbacks = new();
        public override void Post(SendOrPostCallback callback, object state) => callbacks.Enqueue((callback, state));
    }
}

namespace UnityEngine
{
    public static class Time { public static float realtimeSinceStartup; }
    public class AudioSource { public float pitch = 1f; }
    public static class Mathf
    {
        public static float Abs(float value) => Math.Abs(value);
        public static float Max(float left, float right) => Math.Max(left, right);
        public static int Max(int left, int right) => Math.Max(left, right);
        public static int Min(int left, int right) => Math.Min(left, right);
        public static float Min(float left, float right) => Math.Min(left, right);
        public static int CeilToInt(float value) => (int)Math.Ceiling(value);
    }
}

namespace Meta.WitAi
{
    public static class WitConstants
    {
        public const float ENDPOINT_TTS_DEFAULT_READY_LENGTH = 1.5f;
        public const float ENDPOINT_TTS_DEFAULT_MAX_LENGTH = 15f;
        public const int ENDPOINT_TTS_CHANNELS = 1;
        public const int ENDPOINT_TTS_SAMPLE_RATE = 24000;
    }
    public static class ThreadUtility
    {
        public static void CallOnMainThread(Action action) => action();
    }
}

namespace Meta.WitAi.TTS.Data
{
    public enum TTSClipLoadState { Unloaded, Preparing, Loaded, Error }
    public sealed class FakeStream : BaseAudioClipStream
    {
        public FakeStream() : base(1, 24000) { }
        public override void AddSamples(float[] samples, int offset, int length) { AddedSamples += length; UpdateState(); }
        public override int ReadSamples(int readOffset, float[] destinationSamples, int destinationOffset = 0) => 0;
        public override int ReadSamples(int readOffset, AudioClipStreamSampleDelegate callback) => 0;
    }
    public sealed class TTSClipData
    {
        public string clipID;
        public TTSClipLoadState loadState;
        public IAudioClipStream clipStream = new FakeStream();
        public void Complete()
        {
            loadState = TTSClipLoadState.Loaded;
            clipStream.AddSamples(new float[48000], 0, 48000);
            clipStream.SetExpectedSamples(48000);
        }
    }
}

namespace Meta.WitAi.TTS
{
    public sealed class TTSService
    {
        public readonly Dictionary<string, TTSClipData> Cache = new();
        public Func<TTSClipData, Task<string>> Loader = LoadComplete;
        public int Loads, Unloads;
        public static Task<string> LoadComplete(TTSClipData clip)
        {
            if (clip.loadState != TTSClipLoadState.Loaded) clip.Complete();
            return Task.FromResult("");
        }
        public TTSClipData GetClipData(string phrase, object voice, object disk) =>
            Cache.TryGetValue(phrase, out var clip) ? clip : new TTSClipData { clipID = phrase };
        public Task<string> LoadAsync(TTSClipData clip)
        {
            Loads++;
            Cache[clip.clipID] = clip;
            return Loader(clip);
        }
        public TTSClipData GetRuntimeCachedClip(string id) => Cache.GetValueOrDefault(id);
        public void Unload(TTSClipData clip) { Unloads++; Cache.Remove(clip.clipID); }
    }
}

namespace Meta.WitAi.TTS.Utilities
{
    public sealed class TTSSpeaker
    {
        public TTSService TTSService;
        public object VoiceSettings = new();
        public bool isActiveAndEnabled = true;
        public int SpeakCount, StopCount, PlayedClips;
        public bool AdvanceSamplesOnRead;
        private int sample;
        public int ElapsedSamples => AdvanceSamplesOnRead ? ++sample : sample;
        public AudioSource AudioSource = new();
        public TTSClipData SpeakingClip;
        public List<string> Phrases;
        public string[] LastQueuedTexts;
        public Func<Task> Play;
        public List<string> GetFinalText(string text) => Phrases ?? new List<string> { text };
        public void Stop() { StopCount++; SpeakingClip = null; }
        public void Resume() { }
        public async Task SpeakQueuedTask(string[] texts)
        {
            LastQueuedTexts = texts;
            SpeakCount++;
            foreach (string phrase in texts.SelectMany(GetFinalText))
            {
                var clip = TTSService.GetRuntimeCachedClip(phrase);
                if (clip == null || !clip.clipStream.IsComplete) throw new Exception("Unexpected partial playback");
                PlayedClips++;
                SpeakingClip = clip;
                if (Play != null) await Play();
                else
                {
                    for (int i = 0; i < 4; i++) { sample += 100; await Task.Yield(); }
                }
            }
            SpeakingClip = null;
        }
    }
}
