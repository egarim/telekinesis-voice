using System.Text.Json;
using System.Text.RegularExpressions;

namespace TelekinesisVoice.Core;

/// <summary>One line of the accessibility tree, in the platform's own words.</summary>
/// <param name="Did">Actions the application offers here: what an agent can do without a mouse.</param>
public sealed record TreeLine(int Depth, string Role, string Name, string? Value, string Did, string Place, bool NeedsYes, bool Hidden);

/// <summary>The whole tree as Telekinesis read it, as text. Panels that say nothing, and the parts of scroll bars, are left out and counted.</summary>
public sealed record TreeText(string App, IReadOnlyList<TreeLine> Lines, int LeftOut)
{
    public static TreeText? Read(string json)
    {
        using var doc = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = 1024 });
        if (!doc.RootElement.TryGetProperty("NativeRole", out _)) return null;
        var lines = new List<TreeLine>();
        var out_ = 0;

        void Walk(JsonElement e, int depth)
        {
            string? Text(string p) => e.TryGetProperty(p, out var v) && v.ValueKind == JsonValueKind.String && v.GetString()!.Trim() is { Length: > 0 } t ? t : null;
            var role = Text("NativeRole") ?? "?";
            if (role == "scroll bar") { out_++; return; }
            string name = Text("Name") ?? "", value = Text("Text") ?? "";
            if (role is "panel" or "filler" or "viewport" && name.Length == 0 && value.Length == 0) out_++;
            else
            {
                var states = e.TryGetProperty("States", out var s) ? s.GetInt64() : 0;
                var place = e.TryGetProperty("Bounds", out var b) && b.ValueKind == JsonValueKind.Object ? $"{b.GetProperty("X")},{b.GetProperty("Y")} {b.GetProperty("Width")}×{b.GetProperty("Height")}" : "";
                var actions = e.TryGetProperty("Actions", out var a) && a.ValueKind == JsonValueKind.Array ? string.Join(", ", a.EnumerateArray().Select(x => x.GetString())) : "";
                lines.Add(new(depth++, role, name, value.Length > 0 && value != name ? value : null, actions, place, e.TryGetProperty("RequiresConfirmation", out var yes) && yes.ValueKind == JsonValueKind.True, (states & (1 << 11)) != 0));
            }
            if (e.TryGetProperty("Children", out var c) && c.ValueKind == JsonValueKind.Array) foreach (var child in c.EnumerateArray()) Walk(child, depth);
        }

        Walk(doc.RootElement, 0);
        return new(lines.FirstOrDefault()?.Name ?? "", lines, out_);
    }

    /// <summary>Which lines were not there before, and how many are gone. Lines count as the same wherever they moved.</summary>
    public (HashSet<int> New, int Gone) Since(TreeText? before)
    {
        if (before is null) return (new(), 0);
        var had = new Dictionary<(string, string, string?), int>();
        foreach (var l in before.Lines) had[(l.Role, l.Name, l.Value)] = had.GetValueOrDefault((l.Role, l.Name, l.Value)) + 1;
        var added = new HashSet<int>();
        for (var i = 0; i < Lines.Count; i++)
        {
            var key = (Lines[i].Role, Lines[i].Name, Lines[i].Value);
            if (had.GetValueOrDefault(key) > 0) had[key]--; else added.Add(i);
        }
        return (added, had.Values.Sum());
    }
}

/// <summary>What a phrase asks of the window that shows how all this works. Whole phrases only.</summary>
public static partial class HoodPhrases
{
    public sealed record Request(bool On, string? App);

    public static Request? Resolve(string phrase)
    {
        var m = Pattern().Match(EverydayPhrases.Unwrap(phrase).TrimEnd('.', '!', '?').ToLowerInvariant());
        if (!m.Success) return null;
        return m.Groups["off"].Success ? new(false, null) : new(true, m.Groups["app"].Value is { Length: > 0 } app && app is not ("mail" or "my mail" or "the mail") ? app : null);
    }

    [GeneratedRegex(@"^(?:(?<off>(?:close|hide|shut)(?: the)? (?:hood|debugger|debug(?:ging)? window))|(?:(?:show|open|look|take a look|let me look)(?: me| us)? )?(?:(?:what is|what's) )?(?:under )?(?:the )?(?:hood|debugger|debug(?:ging)? window)(?: of (?<app>[\p{L} ]{3,30}))?)$")]
    private static partial Regex Pattern();
}
