using System.Diagnostics;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using TelekinesisVoice.Core;

namespace TelekinesisVoice.Voice;

/// <summary>Speech in and out, behind one interface so the demo, tests and a future local model share the assistant.</summary>
public interface IVoiceProvider
{
    string Name { get; }
    /// <summary>True when this provider can turn microphone audio into text (else the typed command box is the way in).</summary>
    bool CanListen { get; }
    /// <summary>True when this provider has a natural voice to answer with.</summary>
    bool CanSpeak { get; }
    /// <summary>Starts recording. Nothing is recorded before this call: there is no always-listening mode.</summary>
    void StartListening();
    /// <summary>Loudness of each 50 ms while the microphone is open (1 is full scale) and how long it has been open. Any thread.</summary>
    event Action<double, TimeSpan>? Heard;
    /// <summary>Stops recording and returns what was said, or null when nothing was recognised.</summary>
    Task<string?> StopListeningAsync(CancellationToken cancel);
    /// <summary>Drops the recording without recognising it.</summary>
    void CancelListening();
    Task SpeakAsync(string text, CancellationToken cancel);
}

/// <summary>
/// Microphone capture on Linux through ALSA's arecord (16 kHz), started and stopped explicitly. The sound is read
/// through a pipe and kept in memory: no file is written, and if this app dies the recorder's pipe breaks and it stops
/// too. It leaves the machine only to the configured speech service.
/// </summary>
internal sealed class Recorder
{
    private const int Rate = 16000, Frame = 4 /* two 16-bit channels */, Chunk = Rate / 20 * Frame;
    private Process? _process;
    private MemoryStream _sound = new();
    private Task _reading = Task.CompletedTask;

    public event Action<double, TimeSpan>? Heard;

    public void Start()
    {
        Cancel();
        // Two channels: some laptops wire the built-in pair in opposite phase, and mixing those to one gives silence.
        var process = _process = Process.Start(new ProcessStartInfo("arecord", $"-q -D {Device.Value} -f S16_LE -r {Rate} -c 2 -t raw -") { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, Environment = { ["LC_ALL"] = "C" } })
            ?? throw new InvalidOperationException("arecord did not start");
        var sound = _sound = new MemoryStream();
        _reading = Task.Run(() => Read(process, sound));
    }

    private void Read(Process process, MemoryStream sound)
    {
        var chunk = new byte[Chunk];
        var from = process.StandardOutput.BaseStream;
        var low = new double[2]; // the slow part of each channel, taken away: constant offset and rumble
        var settling = true; var waited = 0;
        for (var filled = from.ReadAtLeast(chunk, Chunk, false); filled == Chunk; filled = from.ReadAtLeast(chunk, Chunk, false))
        {
            // Many laptop microphones open with a loud electrical thump (0.6 s on the demo machine). It is not sound:
            // skip it, so "speak now" is said only once speech would really be recorded.
            waited++;
            if (settling && waited < 30 && (waited < 4 || Thump(chunk))) continue;
            if (settling) { settling = false; low[0] = Average(chunk, 0); low[1] = Average(chunk, 2); }
            Steady(chunk, low);
            sound.Write(chunk);
            Heard?.Invoke(Math.Max(Loudness(chunk, 0), Loudness(chunk, 2)), TimeSpan.FromSeconds((double)sound.Length / Frame / Rate));
        }
    }

    private static double Average(ReadOnlySpan<byte> sound, int channel)
    {
        double sum = 0; var n = sound.Length / Frame;
        for (var i = 0; i < n; i++) sum += BitConverter.ToInt16(sound[(i * Frame + channel)..]);
        return sum / n;
    }

    private static bool Thump(ReadOnlySpan<byte> chunk) => Math.Abs(Average(chunk, 0)) > 600 || Math.Abs(Average(chunk, 2)) > 600;

    /// <summary>A gentle high-pass near 100 Hz, below speech.</summary>
    private static void Steady(Span<byte> chunk, double[] low)
    {
        const double follow = 2 * Math.PI * 100 / Rate;
        for (var i = 0; i < chunk.Length; i += 2)
        {
            var at = chunk.Slice(i, 2); var channel = i / 2 % 2; double v = BitConverter.ToInt16(at);
            low[channel] += follow * (v - low[channel]);
            BitConverter.TryWriteBytes(at, (short)Math.Clamp(v - low[channel], short.MinValue, short.MaxValue));
        }
    }

    /// <summary>Of one channel, around its own average: cheap microphones have a constant offset that is not sound.</summary>
    private static double Loudness(ReadOnlySpan<byte> sound, int channel)
    {
        double sum = 0, squares = 0; var n = sound.Length / Frame;
        for (var i = 0; i < n; i++) { double v = BitConverter.ToInt16(sound[(i * Frame + channel)..]); sum += v; squares += v * v; }
        return Math.Sqrt(Math.Max(0, squares / n - sum / n * (sum / n))) / short.MaxValue;
    }

    /// <summary>Closes the microphone and gives a one-channel WAV, or null when it is too short to hold a word.</summary>
    public async Task<byte[]?> StopAsync()
    {
        if (_process is not { } process) return null;
        _process = null;
        var early = process.HasExited;
        if (!early) process.Kill();
        await _reading;
        var problem = early ? process.StandardError.ReadToEnd().Trim() : "";
        process.Dispose();
        var sound = _sound.ToArray();
        _sound = new();
        if (problem.Contains("busy")) throw new InvalidOperationException("another program is using the microphone.");
        if (early) throw new InvalidOperationException($"the microphone stopped by itself. {problem}");
        return Wav(sound);
    }

    public void Cancel()
    {
        if (_process is { } p) { try { p.Kill(); } catch (InvalidOperationException) { } p.Dispose(); }
        _process = null;
        _sound = new();
    }

    /// <summary>
    /// The microphone: TKV_MIC (an ALSA name) if set, else the desktop's default input. With only an HDMI output
    /// active, that "default" is a monitor of the speakers and records no voice, so then the first real capture device.
    /// </summary>
    private static readonly Lazy<string> Device = new(() =>
    {
        if (Environment.GetEnvironmentVariable("TKV_MIC") is { Length: > 0 } chosen && !chosen.Contains('"') && !chosen.Contains(' ')) return chosen;
        if (!Output("pactl", "get-default-source").Trim().EndsWith(".monitor")) return "default";
        var card = System.Text.RegularExpressions.Regex.Match(Output("arecord", "-l"), @"^card (\d+):.*device (\d+):", System.Text.RegularExpressions.RegexOptions.Multiline);
        return card.Success ? $"plughw:{card.Groups[1].Value},{card.Groups[2].Value}" : "default";
    });

    private static string Output(string exe, string args)
    {
        try
        {
            using var p = Process.Start(new ProcessStartInfo(exe, args) { UseShellExecute = false, RedirectStandardOutput = true, Environment = { ["LC_ALL"] = "C" } })!;
            var text = p.StandardOutput.ReadToEnd();
            p.WaitForExit(2000);
            return text;
        }
        catch (Exception) { return ""; }
    }

    /// <summary>One-channel WAV from the louder of the two channels.</summary>
    private static byte[]? Wav(byte[] sound)
    {
        var frames = sound.Length / Frame;
        if (frames < Rate / 4) return null;
        var channel = Loudness(sound, 0) >= Loudness(sound, 2) ? 0 : 2;
        var data = frames * 2;
        using var mono = new MemoryStream(44 + data);
        using var w = new BinaryWriter(mono);
        w.Write("RIFF"u8); w.Write(36 + data); w.Write("WAVEfmt "u8); w.Write(16); w.Write((short)1); w.Write((short)1);
        w.Write(Rate); w.Write(Rate * 2); w.Write((short)2); w.Write((short)16); w.Write("data"u8); w.Write(data);
        for (var i = 0; i < frames; i++) w.Write(BitConverter.ToInt16(sound, i * Frame + channel));
        return mono.ToArray();
    }
}

/// <summary>Plays audio through a local program and returns only when it has really stopped, also when cancelled.</summary>
internal static class Player
{
    public static async Task RunAsync(string exe, string args, CancellationToken cancel, byte[]? stdin = null)
    {
        using var p = Process.Start(new ProcessStartInfo(exe, args) { UseShellExecute = false, RedirectStandardInput = stdin is not null })!;
        if (stdin is not null) { await p.StandardInput.BaseStream.WriteAsync(stdin, cancel); p.StandardInput.Close(); }
        try { await p.WaitForExitAsync(cancel); }
        catch (OperationCanceledException) { try { p.Kill(); p.WaitForExit(1000); } catch { } return; }
        if (p.ExitCode != 0) throw new InvalidOperationException($"{exe} stopped with {p.ExitCode}");
    }
}

/// <summary>
/// No speech at all: used for tests and when no speech service is configured. Commands are typed and answers are
/// written. There is deliberately no robotic fallback voice (owner's decision, docs/DESIGN.md).
/// </summary>
public sealed class LocalVoice : IVoiceProvider
{
    public string Name => "Typed commands only (no speech service)";
    public bool CanListen => false;
    public bool CanSpeak => false;
    public event Action<double, TimeSpan>? Heard { add { } remove { } }
    public void StartListening() { }
    public Task<string?> StopListeningAsync(CancellationToken cancel) => Task.FromResult<string?>(null);
    public void CancelListening() { }
    public Task SpeakAsync(string text, CancellationToken cancel) => Task.CompletedTask;
}

/// <summary>
/// Azure AI Speech over its REST endpoints (no SDK): short-audio recognition and neural text to speech.
/// The key and region come from the environment or a file outside the repository (never logged):
/// AZURE_SPEECH_KEY / AZURE_SPEECH_REGION, or ~/.config/telekinesis-voice/azure-speech.env (mode 600).
/// </summary>
public sealed class AzureVoice : IVoiceProvider
{
    private readonly string _key, _region, _voice;
    private readonly Recorder _recorder = new();
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(20) };

    public AzureVoice(SpeechSettings s) { _key = s.Key; _region = s.Region; _voice = s.Voice is { Length: > 0 } v ? v : "en-US-AvaMultilingualNeural"; }

    public string Name => $"Azure AI Speech ({_region}, {_voice})";
    public bool CanListen => true;
    public bool CanSpeak => true;

    public static AzureVoice? FromConfiguration() => SpeechSettings.Load(SpeechSettings.DefaultFile, Environment.GetEnvironmentVariable) is { } s ? new(s) : null;

    public event Action<double, TimeSpan>? Heard { add => _recorder.Heard += value; remove => _recorder.Heard -= value; }
    public void StartListening() => _recorder.Start();
    public void CancelListening() => _recorder.Cancel();

    public async Task<string?> StopListeningAsync(CancellationToken cancel)
    {
        var audio = await _recorder.StopAsync();
        if (audio is null) return null;
        using var req = new HttpRequestMessage(HttpMethod.Post,
            $"https://{_region}.stt.speech.microsoft.com/speech/recognition/conversation/cognitiveservices/v1?language=en-US&format=simple");
        req.Headers.Add("Ocp-Apim-Subscription-Key", _key);
        req.Content = new ByteArrayContent(audio);
        // The service documents this exact value; .NET's strict parser rejects the unquoted slash in it.
        req.Content.Headers.TryAddWithoutValidation("Content-Type", "audio/wav; codecs=audio/pcm; samplerate=16000");
        using var res = await Http.SendAsync(req, cancel);
        if (!res.IsSuccessStatusCode) throw new InvalidOperationException($"Speech recognition failed: HTTP {(int)res.StatusCode}");
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(cancel));
        return doc.RootElement.TryGetProperty("RecognitionStatus", out var s) && s.GetString() == "Success"
            ? doc.RootElement.GetProperty("DisplayText").GetString() : null;
    }

    public async Task SpeakAsync(string text, CancellationToken cancel)
    {
        var ssml = $"<speak version='1.0' xml:lang='en-US'><voice name='{_voice}'>{System.Security.SecurityElement.Escape(text)}</voice></speak>";
        // A connection that stops in the middle is common behind a VPN, and silence is the worst answer: ask again beside
        // it. If nothing complete comes, the answer stays written and a screen reader can say it.
        byte[] wav;
        try { wav = await AskAgain.FirstAsync(c => SoundAsync(ssml, c), TimeSpan.FromSeconds(1.5), 5, TimeSpan.FromSeconds(10), cancel); }
        catch (TimeoutException) { throw new TimeoutException("the speech service did not answer in time."); }
        // For subtitles: what is heard from here on, one line each.
        if (Environment.GetEnvironmentVariable("TELEKINESIS_VOICE_CAPTIONS") is { Length: > 0 } captions) File.AppendAllText(captions, text.ReplaceLineEndings(" ") + "\n");
        await Player.RunAsync("aplay", "-q -", cancel, wav);
    }

    private async Task<byte[]> SoundAsync(string ssml, CancellationToken cancel)
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, $"https://{_region}.tts.speech.microsoft.com/cognitiveservices/v1");
        req.Headers.Add("Ocp-Apim-Subscription-Key", _key);
        req.Headers.Add("X-Microsoft-OutputFormat", "riff-24khz-16bit-mono-pcm");
        req.Headers.UserAgent.ParseAdd("telekinesis-voice");
        req.Content = new StringContent(ssml, Encoding.UTF8, "application/ssml+xml");
        using var res = await Http.SendAsync(req, cancel);
        if (!res.IsSuccessStatusCode) throw new InvalidOperationException($"Speech synthesis failed: HTTP {(int)res.StatusCode}");
        return await res.Content.ReadAsByteArrayAsync(cancel);
    }
}
