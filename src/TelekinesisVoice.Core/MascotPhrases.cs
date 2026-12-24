using System.Text.RegularExpressions;

namespace TelekinesisVoice.Core;

/// <summary>Who the assistant looks like. Only the drawing changes: every one of them hears, says and does the same.</summary>
public enum MascotKind { Caret, Cat, Ghost, Folder, Toast }

/// <summary>"Be the cat", "change your look". Whole phrases only, so a dictated text about a cat stays a text.</summary>
public static partial class MascotPhrases
{
    /// <summary>Null when the phrase is about something else.</summary>
    public static MascotKind? Resolve(string phrase, MascotKind now)
    {
        var said = phrase.Trim().TrimEnd('.', '!', '?').ToLowerInvariant();
        if (Another().IsMatch(said)) return (MascotKind)(((int)now + 1) % Enum.GetValues<MascotKind>().Length);
        if (Be().Match(said) is not { Success: true } m) return null;
        return m.Groups["who"].Value switch
        {
            "cat" or "kitty" or "kitten" => MascotKind.Cat, "ghost" => MascotKind.Ghost, "folder" => MascotKind.Folder,
            "toast" or "chef" or "cook" => MascotKind.Toast, _ => MascotKind.Caret,
        };
    }

    /// <summary>What the new one says first.</summary>
    public static string Greeting(MascotKind who) => who switch
    {
        MascotKind.Cat => "Meow. I mean, how can I help?",
        MascotKind.Ghost => "Boo! Only me. How can I help?",
        MascotKind.Folder => "Everything in its place. How can I help?",
        MascotKind.Toast => "Fresh and warm. How can I help?",
        _ => "It is me again. How can I help?",
    };

    [GeneratedRegex(@"^(?:please\s+)?(?:(?:can|could)\s+you\s+)?(?:be|become|turn into|change (?:in)?to|bring(?: me)?|i want|give me|call)\s+(?:the|a)\s+(?<who>cat|kitty|kitten|ghost|folder|toast|chef|cook|robot|cursor)(?:\s+please)?$")]
    private static partial Regex Be();

    [GeneratedRegex(@"^(?:please\s+)?(?:(?:can|could)\s+you\s+)?(?:change|switch)\s+(?:your|the)\s+(?:look|looks|mascot|character|costume|body)$|^(?:show me\s+|i want\s+|give me\s+)?another\s+(?:mascot|character|assistant|friend)$|^(?:next|new)\s+mascot$")]
    private static partial Regex Another();
}
