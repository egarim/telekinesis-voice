using System.Diagnostics;
using System.Text.Json;
using TelekinesisVoice.Core;

namespace TelekinesisVoice;

/// <summary>
/// Reads applications through Telekinesis, a separate program that stays open: starting it takes half a second, a look
/// takes a tenth of one. It runs read-only, so the X-ray can look and never touch.
/// </summary>
internal sealed class TelekinesisEyes : IDisposable
{
    private readonly SemaphoreSlim _one = new(1, 1);
    private Process? _process;
    private int _id;

    /// <summary>What this app calls itself on the accessibility bus.</summary>
    public const string Self = "Telekinesis Voice";

    /// <summary>In a browser: reads what Uno tells the browser. Null everywhere else, where Telekinesis looks from outside.</summary>
    public static Func<string?>? InPage { get; set; }

    public async Task<XRayPicture?> LookAsync(string app, CancellationToken stop = default) =>
        await TreeAsync(app, stop) is { } tree ? await Task.Run(() => XRayPicture.Read(tree), stop) : null;

    /// <summary>The tree as Telekinesis gives it, or null when the application is not there.</summary>
    public async Task<string?> TreeAsync(string app, CancellationToken stop = default)
    {
        if (InPage is { } read)
        {
            if (app != Self) return null;
            // The first question makes Uno build it.
            for (var i = 0; i < 60; i++) { if (read() is { } tree) return tree; await Task.Delay(100, stop); }
            return null;
        }
        await _one.WaitAsync(stop);
        try
        {
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(stop);
            limit.CancelAfter(TimeSpan.FromSeconds(8));
            await OpenAsync(limit.Token);
            var result = await AskAsync("tools/call", new { name = "get_tree", arguments = new { applicationId = app, maxDepth = 120 } }, limit.Token);
            if (result.TryGetProperty("isError", out var bad) && bad.ValueKind == JsonValueKind.True) return null;
            return result.GetProperty("content")[0].GetProperty("text").GetString() ?? "{}";
        }
        catch (Exception e) when (e is not OperationCanceledException || !stop.IsCancellationRequested)
        {
            Close(); // out of step with its answers, or gone: the next look starts a new one
            return null;
        }
        finally { _one.Release(); }
    }

    /// <summary>TELEKINESIS is the command that runs it, when it is not simply installed.</summary>
    public static ProcessStartInfo Command(params string[] args)
    {
        var command = (Environment.GetEnvironmentVariable("TELEKINESIS") is { Length: > 0 } set ? set : "telekinesis").Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var start = new ProcessStartInfo(command[0]) { UseShellExecute = false, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var part in command.Skip(1).Concat(args)) start.ArgumentList.Add(part);
        return start;
    }

    private async Task OpenAsync(CancellationToken stop)
    {
        if (_process is { HasExited: false }) return;
        Close();
        _process = Process.Start(Command("--read-only")) ?? throw new InvalidOperationException("Telekinesis did not start.");
        _process.ErrorDataReceived += (_, _) => { };
        _process.BeginErrorReadLine();
        await AskAsync("initialize", new { protocolVersion = "2025-03-26", capabilities = new { }, clientInfo = new { name = "telekinesis-voice", version = "0.1" } }, stop);
        await SendAsync(new { jsonrpc = "2.0", method = "notifications/initialized" }, stop);
    }

    private async Task<JsonElement> AskAsync(string method, object parameters, CancellationToken stop)
    {
        var id = ++_id;
        await SendAsync(new { jsonrpc = "2.0", id, method, @params = parameters }, stop);
        while (await _process!.StandardOutput.ReadLineAsync(stop) is { } line)
        {
            using var doc = JsonDocument.Parse(line);
            if (!doc.RootElement.TryGetProperty("id", out var answered) || answered.ValueKind != JsonValueKind.Number || answered.GetInt32() != id) continue;
            return doc.RootElement.TryGetProperty("result", out var result) ? result.Clone() : throw new InvalidOperationException("Telekinesis refused.");
        }
        throw new EndOfStreamException();
    }

    private async Task SendAsync(object message, CancellationToken stop)
    {
        await _process!.StandardInput.WriteLineAsync(JsonSerializer.Serialize(message).AsMemory(), stop);
        await _process.StandardInput.FlushAsync(stop);
    }

    private void Close()
    {
        try { _process?.Kill(); } catch (InvalidOperationException) { }
        _process?.Dispose();
        _process = null;
    }

    public void Dispose() => Close();
}
