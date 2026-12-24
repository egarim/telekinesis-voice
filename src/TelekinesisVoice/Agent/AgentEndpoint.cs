using System.Net;
using System.Text;
using System.Text.Json;
using TelekinesisVoice.Core;

namespace TelekinesisVoice.Agent;

/// <summary>
/// The structured agent route (docs/SEMANTICS.md "Execution boundary"): a loopback-only HTTP listener that accepts
/// {"action": "...", "argument": "..."} and hands it to the same <see cref="Workspace.Execute"/> as a click or a
/// phrase, marked as <see cref="Modality.Agent"/>. It has no privileged path: unavailable actions are refused, sends
/// still need their confirmation. A bearer token in a mode-600 file outside the repository keeps other local users out.
/// </summary>
public sealed class AgentEndpoint : IDisposable
{
    private readonly HttpListener _listener = new();
    private readonly Func<ActionRequest, Task<(Outcome Outcome, object State)>> _execute;
    private readonly Func<Task<object>> _state;
    private readonly string _token;

    public AgentEndpoint(int port, Func<ActionRequest, Task<(Outcome, object)>> execute, Func<Task<object>> state)
    {
        _execute = execute; _state = state;
        Port = port;
        _token = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(24));
        var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config", "telekinesis-voice");
        Directory.CreateDirectory(dir);
        TokenFile = Path.Combine(dir, "agent.json");
        File.WriteAllText(TokenFile, JsonSerializer.Serialize(new { url = $"http://127.0.0.1:{port}/", token = _token }));
        if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(TokenFile, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        _listener.Prefixes.Add($"http://127.0.0.1:{port}/");
    }

    public int Port { get; }
    public string TokenFile { get; }

    public void Start()
    {
        _listener.Start();
        _ = Task.Run(Loop);
    }

    private async Task Loop()
    {
        while (_listener.IsListening)
        {
            HttpListenerContext ctx;
            try { ctx = await _listener.GetContextAsync(); } catch { return; }
            _ = Task.Run(() => Handle(ctx));
        }
    }

    private async Task Handle(HttpListenerContext ctx)
    {
        object body;
        var code = 200;
        try
        {
            if (ctx.Request.Headers["Authorization"] != $"Bearer {_token}") { code = 401; body = new { error = "unauthorized" }; }
            else if (ctx.Request.HttpMethod == "GET" && ctx.Request.Url!.AbsolutePath == "/state") body = await _state();
            else if (ctx.Request.HttpMethod == "POST" && ctx.Request.Url!.AbsolutePath == "/action")
            {
                using var doc = await JsonDocument.ParseAsync(ctx.Request.InputStream);
                var action = doc.RootElement.GetProperty("action").GetString() ?? "";
                var argument = doc.RootElement.TryGetProperty("argument", out var a) && a.ValueKind == JsonValueKind.String ? a.GetString() : null;
                var (outcome, state) = await _execute(new ActionRequest(action, argument));
                body = new { outcome = new { outcome.Status, outcome.Speech, request = outcome.Request.ToString() }, state };
            }
            else { code = 404; body = new { error = "use GET /state or POST /action" }; }
        }
        catch (Exception e) { code = 400; body = new { error = e.Message }; }
        var bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(body));
        ctx.Response.StatusCode = code;
        ctx.Response.ContentType = "application/json";
        await ctx.Response.OutputStream.WriteAsync(bytes);
        ctx.Response.Close();
    }

    public void Dispose()
    {
        try { _listener.Stop(); _listener.Close(); } catch { }
        try { File.Delete(TokenFile); } catch { }
    }
}
