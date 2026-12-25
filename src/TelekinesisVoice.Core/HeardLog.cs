using System.Text.Encodings.Web;
using System.Text.Json;

namespace TelekinesisVoice.Core;

/// <summary>One phrase and what became of it, so a misunderstanding can be looked at later instead of remembered.</summary>
/// <param name="Result">done, refused (understood, but not possible here), or lost (not understood).</param>
/// <param name="By">What understood it: rules, model, or nobody.</param>
/// <param name="Wrong">The person said, or did, something that shows this was not what they meant.</param>
public sealed record Heard(DateTimeOffset At, string Said, string Source, string Screen, string Result, string By, string Did, string Answer, long Ms, bool Wrong = false);

/// <summary>
/// What was said and what the assistant made of it, in a file on this computer that only its owner can read. It is never
/// sent anywhere. Keeps the last 1000 phrases; --no-log keeps none.
/// </summary>
public sealed class HeardLog(string? path)
{
    private const int Most = 1000;
    private static readonly JsonSerializerOptions Plain = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    private readonly List<string> _lines = path is not null && File.Exists(path) ? File.ReadLines(path).TakeLast(Most).ToList() : new();
    private Heard? _last;

    public void Add(Heard h)
    {
        _last = h;
        _lines.Add(JsonSerializer.Serialize(h, Plain));
        Write();
    }

    /// <summary>"No, that is not what I meant": marks the phrase before it.</summary>
    public bool LastWasWrong()
    {
        if (_last is null || _lines.Count == 0) return false;
        _last = _last with { Wrong = true };
        _lines[^1] = JsonSerializer.Serialize(_last, Plain);
        Write();
        return true;
    }

    private void Write()
    {
        if (path is null) return;
        if (_lines.Count > Most) _lines.RemoveRange(0, _lines.Count - Most);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var next = path + ".new";
            var how = new FileStreamOptions { Mode = FileMode.Create, Access = FileAccess.Write };
            if (!OperatingSystem.IsWindows()) how.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
            using (var w = new StreamWriter(next, how)) foreach (var line in _lines) w.WriteLine(line);
            File.Move(next, path, overwrite: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } // a log must never stop the assistant
    }
}

public static partial class HeardPhrases
{
    /// <summary>The person says the last answer was not what they meant.</summary>
    public static bool IsComplaint(string phrase) => Complaint().IsMatch(phrase.Trim().TrimEnd('.', '!', '?').ToLowerInvariant().Replace('’', '\''));

    [System.Text.RegularExpressions.GeneratedRegex(@"^(?:no,? )?(?:(?:that|this)(?:'s| is| was) (?:wrong|not (?:right|it|what i (?:meant|said|wanted|asked(?: for)?)))|wrong|you got (?:it|that) wrong|you (?:did not|didn't) understand(?: me)?|(?:that|this) isn't (?:right|it|what i (?:meant|said|wanted|asked(?: for)?))|i (?:did not|didn't) (?:say|mean|ask for|want) that)$")]
    private static partial System.Text.RegularExpressions.Regex Complaint();
}
