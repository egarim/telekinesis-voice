using System.Text.RegularExpressions;

namespace TelekinesisVoice.Core;

/// <summary>Who the assistant looks like. Only the drawing changes: every one of them hears, says and does the same.</summary>
public enum MascotKind { Caret, Cat, Ghost, Folder, Toast, Own }

/// <param name="Folder">Of a look somebody made: the folder with its pictures.</param>
public sealed record MascotLook(string Name, MascotKind Kind, string? Folder = null)
{
    public static readonly IReadOnlyList<MascotLook> BuiltIn = Enum.GetValues<MascotKind>().Where(k => k != MascotKind.Own).Select(k => new MascotLook(k.ToString(), k)).ToArray();

    /// <summary>One picture of a body; the assistant's own face, headset and moods are drawn on it.</summary>
    public string? Body => Picture("body");

    /// <summary>A complete drawing for a mood: happy.png, listening.png and so on, or idle.png for the ones that are not there.</summary>
    public string? Whole(string mood) => Picture(mood) ?? Picture("idle");

    private string? Picture(string name) => Folder is null ? null : Path.Combine(Folder, name + ".png") is var file && File.Exists(file) ? file : null;
}

/// <summary>The looks people made themselves: one folder for each, named as it is called.</summary>
public sealed partial class MascotShelf(string folder)
{
    public string Folder => folder;

    public IReadOnlyList<MascotLook> All()
    {
        if (!Directory.Exists(folder)) return MascotLook.BuiltIn;
        var own = Directory.EnumerateDirectories(folder).Order(StringComparer.OrdinalIgnoreCase)
            .Select(d => new MascotLook(Path.GetFileName(d), MascotKind.Own, d))
            .Where(m => Speakable().IsMatch(m.Name) && (m.Body ?? m.Whole("idle")) is not null && Find(MascotLook.BuiltIn, m.Name) is null);
        return [.. MascotLook.BuiltIn, .. own];
    }

    public MascotLook? Find(string name) => Find(All(), name);

    internal static MascotLook? Find(IEnumerable<MascotLook> all, string name) => all.FirstOrDefault(m => string.Equals(m.Name.Replace('-', ' ').Replace('_', ' '), name.Trim().Replace('-', ' ').Replace('_', ' '), StringComparison.OrdinalIgnoreCase));

    /// <summary>A picture becomes a look: copied into a folder with that name. Says what is wrong, or null.</summary>
    public string? Add(string name, string picture)
    {
        if (!Speakable().IsMatch(name)) return "The name must be something you can say: letters, digits and spaces.";
        if (Find(MascotLook.BuiltIn, name) is not null) return $"There is a {name} already.";
        if (!File.Exists(picture)) return $"There is no file {picture}.";
        var start = new byte[8];
        using (var file = File.OpenRead(picture)) file.ReadAtLeast(start, 8, throwOnEndOfStream: false);
        if (!start.AsSpan().SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A })) return "The picture must be a PNG, best with a transparent background.";
        var to = Path.Combine(folder, name.Trim().ToLowerInvariant());
        if (File.Exists(Path.Combine(to, "body.png"))) return $"You have a {name} already, in {to}.";
        Directory.CreateDirectory(to);
        File.Copy(picture, Path.Combine(to, "body.png"));
        return null;
    }

    [GeneratedRegex(@"^\p{L}[\p{L}\d _-]{0,29}$")]
    private static partial Regex Speakable();
}

/// <summary>"Be the cat", "change your look". Whole phrases only, so a dictated text about a cat stays a text.</summary>
public static partial class MascotPhrases
{
    /// <summary>Null when the phrase is about something else.</summary>
    public static MascotLook? Resolve(string phrase, MascotLook now, IReadOnlyList<MascotLook> all)
    {
        var said = phrase.Trim().TrimEnd('.', '!', '?').ToLowerInvariant();
        if (Another().IsMatch(said)) return all[(Math.Max(0, all.ToList().FindIndex(m => m.Name == now.Name)) + 1) % all.Count];
        if (Be().Match(said) is not { Success: true } m) return null;
        var who = m.Groups["who"].Value;
        return MascotShelf.Find(all, who switch { "kitty" or "kitten" => "cat", "chef" or "cook" => "toast", "robot" or "cursor" => "caret", _ => who });
    }

    /// <summary>What the new one says first. One you made says the first line of its hello.txt.</summary>
    public static string Greeting(MascotLook who) => who.Kind switch
    {
        MascotKind.Cat => "Meow. I mean, how can I help?",
        MascotKind.Ghost => "Boo! Only me. How can I help?",
        MascotKind.Folder => "Everything in its place. How can I help?",
        MascotKind.Toast => "Fresh and warm. How can I help?",
        MascotKind.Own => Hello(who) ?? $"I am the {who.Name} now. How can I help?",
        _ => "It is me again. How can I help?",
    };

    private static string? Hello(MascotLook who)
    {
        try { return File.ReadLines(Path.Combine(who.Folder!, "hello.txt")).FirstOrDefault(l => l.Trim().Length > 0)?.Trim() is { } line ? line[..Math.Min(line.Length, 120)] : null; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return null; }
    }

    [GeneratedRegex(@"^(?:please\s+)?(?:(?:can|could)\s+you\s+)?(?:be|become|turn into|change (?:in)?to|bring(?: me)?|i want|give me|call)\s+(?:the|an?|my)\s+(?<who>.{1,30}?)(?:\s+please)?$")]
    private static partial Regex Be();

    [GeneratedRegex(@"^(?:please\s+)?(?:(?:can|could)\s+you\s+)?(?:change|switch)\s+(?:your|the)\s+(?:look|looks|mascot|character|costume|body)$|^(?:show me\s+|i want\s+|give me\s+)?another\s+(?:mascot|character|assistant|friend)$|^(?:next|new)\s+mascot$")]
    private static partial Regex Another();
}

/// <summary>"Open the setup", "show me the keys".</summary>
public static partial class SetupPhrases
{
    /// <summary>The page of the setup that is meant, or null.</summary>
    public static int? Resolve(string phrase)
    {
        var said = phrase.Trim().TrimEnd('.', '!', '?').ToLowerInvariant();
        if (Setup().IsMatch(said)) return 0;
        return Keys().IsMatch(said) ? 1 : null;
    }

    [GeneratedRegex(@"^(?:please\s+)?(?:open|start|show(?: me)?|go to)?\s*(?:the\s+)?(?:set ?up|settings)$")]
    private static partial Regex Setup();

    [GeneratedRegex(@"^(?:please\s+)?(?:show me|teach me|explain|what are|practi[cs]e)\s+(?:the\s+|your\s+)?(?:three\s+|3\s+)?keys(?: again)?$|^which keys(?: do i use| are there)?$")]
    private static partial Regex Keys();
}
