using System.Diagnostics;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace TelekinesisVoice.Voice;

/// <summary>Speech in and out, behind one interface so the demo, tests and a future local model share the assistant.</summary>
public interface IVoiceProvider
{
    string Name { get; }
    /// <summary>True when this provider can turn microphone audio into text (else the typed command box is the way in).</summary>
    bool CanListen { get; }
    /// <summary>Starts recording. Nothing is recorded before this call: there is no always-listening mode.</summary>
    void StartListening();
    /// <summary>Stops recording and returns what was said, or null when nothing was recognised.</summary>
    Task<string?> StopListeningAsync(CancellationToken cancel);
    /// <summary>Drops the recording without recognising it.</summary>
    void CancelListening();
    Task SpeakAsync(string text, CancellationToken cancel);
}

/// <summary>
/// Microphone capture on Linux through ALSA's arecord (16 kHz mono WAV), started and stopped explicitly. The file is
/// deleted after recognition; raw audio never leaves the machine except to the configured speech service.
/// </summary>
internal sealed class Recorder
{
    private Process? _process;
    private string? _file;

    public bool Recording => _process is { HasExited: false };

    public void Start()
    {
        Cancel();
        _file = Path.Combine(Path.GetTempPath(), $"tkv-{Guid.NewGuid():N}.wav");
        _process = Process.Start(new ProcessStartInfo("arecord", $"-q -f S16_LE -r 16000 -c 1 -t wav \"{_file}\"") { UseShellExecute = false, RedirectStandardError = true })
            ?? throw new InvalidOperationException("arecord did not start");
    }

    public async Task<byte[]?> StopAsync()
    {
        if (_process is null || _file is null) return null;
        if (!_process.HasExited) { Process.Start("kill", $"-INT {_process.Id}")?.WaitForExit(2000); }
        await _process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(3)).ContinueWith(_ => { });
        _process = null;
        var file = _file; _file = null;
        if (!File.Exists(file)) return null;
        var bytes = await File.ReadAllBytesAsync(file);
        File.Delete(file);
        return bytes.Length > 1000 ? bytes : null;
    }

    public void Cancel()
    {
        if (_process is { HasExited: false }) { try { _process.Kill(); } catch { } }
        _process = null;
        if (_file is not null && File.Exists(_file)) File.Delete(_file);
        _file = null;
    }
}

/// <summary>Plays a WAV file or speaks with the local espeak-ng voice; both stop when cancelled.</summary>
internal static class Player
{
    public static async Task RunAsync(string exe, string args, CancellationToken cancel, byte[]? stdin = null)
    {
        using var p = Process.Start(new ProcessStartInfo(exe, args) { UseShellExecute = false, RedirectStandardInput = stdin is not null })!;
        if (stdin is not null) { await p.StandardInput.BaseStream.WriteAsync(stdin, cancel); p.StandardInput.Close(); }
        try { await p.WaitForExitAsync(cancel); }
        catch (OperationCanceledException) { try { p.Kill(); } catch { } }
    }
}

/// <summary>
/// No speech recognition, local espeak-ng speech. Used for tests and when no Azure key is configured: commands are
/// typed, answers are still spoken. The panel says which provider is active, so a typed run is never shown as voice.
/// </summary>
public sealed class LocalVoice : IVoiceProvider
{
    public string Name => "Local (typed commands, espeak-ng speech)";
    public bool CanListen => false;
    public void StartListening() { }
    public Task<string?> StopListeningAsync(CancellationToken cancel) => Task.FromResult<string?>(null);
    public void CancelListening() { }
    public Task SpeakAsync(string text, CancellationToken cancel) =>
        OperatingSystem.IsLinux() ? Player.RunAsync("espeak-ng", "-s 165 --stdin", cancel, Encoding.UTF8.GetBytes(text)) : Task.CompletedTask;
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

    private AzureVoice(string key, string region, string voice) { _key = key; _region = region; _voice = voice; }

    public string Name => $"Azure AI Speech ({_region}, {_voice})";
    public bool CanListen => true;

    public static AzureVoice? FromConfiguration()
    {
        var values = new Dictionary<string, string>();
        var file = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config", "telekinesis-voice", "azure-speech.env");
        if (File.Exists(file))
            foreach (var line in File.ReadAllLines(file))
                if (line.Split('=', 2) is [var k, var v] && !line.TrimStart().StartsWith('#')) values[k.Trim()] = v.Trim().Trim('"');
        string? Get(string name) => Environment.GetEnvironmentVariable(name) is { Length: > 0 } e ? e : values.GetValueOrDefault(name);
        var key = Get("AZURE_SPEECH_KEY"); var region = Get("AZURE_SPEECH_REGION");
        return key is { Length: > 0 } && region is { Length: > 0 } ? new AzureVoice(key, region, Get("AZURE_SPEECH_VOICE") ?? "en-US-AvaMultilingualNeural") : null;
    }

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
        req.Content.Headers.ContentType = MediaTypeHeaderValue.Parse("audio/wav; codecs=audio/pcm; samplerate=16000");
        using var res = await Http.SendAsync(req, cancel);
        if (!res.IsSuccessStatusCode) throw new InvalidOperationException($"Speech recognition failed: HTTP {(int)res.StatusCode}");
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(cancel));
        return doc.RootElement.TryGetProperty("RecognitionStatus", out var s) && s.GetString() == "Success"
            ? doc.RootElement.GetProperty("DisplayText").GetString() : null;
    }

    public async Task SpeakAsync(string text, CancellationToken cancel)
    {
        var ssml = $"<speak version='1.0' xml:lang='en-US'><voice name='{_voice}'>{System.Security.SecurityElement.Escape(text)}</voice></speak>";
        using var req = new HttpRequestMessage(HttpMethod.Post, $"https://{_region}.tts.speech.microsoft.com/cognitiveservices/v1");
        req.Headers.Add("Ocp-Apim-Subscription-Key", _key);
        req.Headers.Add("X-Microsoft-OutputFormat", "riff-24khz-16bit-mono-pcm");
        req.Headers.UserAgent.ParseAdd("telekinesis-voice");
        req.Content = new StringContent(ssml, Encoding.UTF8, "application/ssml+xml");
        using var res = await Http.SendAsync(req, cancel);
        if (!res.IsSuccessStatusCode) throw new InvalidOperationException($"Speech synthesis failed: HTTP {(int)res.StatusCode}");
        var wav = await res.Content.ReadAsByteArrayAsync(cancel);
        await Player.RunAsync("aplay", "-q -", cancel, wav);
    }
}
