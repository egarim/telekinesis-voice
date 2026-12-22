using System.Text.Json;

namespace TelekinesisVoice.Core;

/// <summary>Where drafts and (synthetic) sent messages live. No SMTP, server or account behind it.</summary>
public interface IMailStore
{
    IReadOnlyList<Draft> Drafts { get; }
    IReadOnlyList<Draft> Sent { get; }
    void AddDraft(Draft draft);
    void AddSent(Draft message);
    /// <summary>Reads the store again from where it keeps its data, so "saved" is checked, not assumed.</summary>
    IMailStore Reload();
}

public sealed class MemoryMailStore : IMailStore
{
    private readonly List<Draft> _drafts = new(), _sent = new();
    public IReadOnlyList<Draft> Drafts => _drafts;
    public IReadOnlyList<Draft> Sent => _sent;
    public void AddDraft(Draft draft) => _drafts.Add(draft);
    public void AddSent(Draft message) => _sent.Add(message);
    public IMailStore Reload() => this;
}

/// <summary>
/// A local JSON file (mailbox.json): every change is written at once, and <see cref="Reload"/> reads the file back.
/// The demo's "zero sends" readback and the independent oracle both read this file, not the app's memory.
/// </summary>
public sealed class JsonMailStore : IMailStore
{
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
    private readonly string _path;
    private Mailbox _box;

    public JsonMailStore(string path)
    {
        _path = path;
        _box = Read(path);
    }

    public string Path => _path;
    public IReadOnlyList<Draft> Drafts => _box.Drafts;
    public IReadOnlyList<Draft> Sent => _box.Sent;

    public void AddDraft(Draft draft) { _box.Drafts.Add(draft); Write(); }
    public void AddSent(Draft message) { _box.Sent.Add(message); Write(); }
    public IMailStore Reload() { _box = Read(_path); return this; }

    /// <summary>The file's contents, read with no app state: what an independent check sees.</summary>
    public static Mailbox Read(string path) =>
        File.Exists(path) ? JsonSerializer.Deserialize<Mailbox>(File.ReadAllText(path), Json) ?? new Mailbox() : new Mailbox();

    private void Write()
    {
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(_path))!);
        var tmp = _path + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(_box, Json));
        File.Move(tmp, _path, overwrite: true);
    }

    public sealed class Mailbox
    {
        public List<Draft> Drafts { get; set; } = new();
        public List<Draft> Sent { get; set; } = new();
    }
}
