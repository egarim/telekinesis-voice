using System.Text.RegularExpressions;

namespace TelekinesisVoice.Core;

/// <summary>A spoken or typed phrase turned into structured requests, or a reason it could not be.</summary>
/// <param name="Guess">Understood from a word or two, not from the whole phrase. A model may know better; without one, this is it.</param>
/// <param name="Lost">The rules have no idea, as opposed to a question back. A model may try.</param>
public sealed record Resolution(IReadOnlyList<ActionRequest> Requests, string? Clarification = null, bool Lost = false, bool Guess = false)
{
    public bool Understood => Requests.Count > 0;
}

/// <summary>
/// Deterministic English phrases for the Mail demo (docs/SEMANTICS.md: routine commands stay deterministic, no LLM).
/// It only proposes requests; the <see cref="Workspace"/> boundary still decides. Dictated text after "reply that …"
/// is data: words such as "send" inside it never become commands (scenario S23).
/// </summary>
public static partial class PhraseResolver
{
    /// <summary>The short commands as said, then without the polite wrapping, then the everyday ways of asking.</summary>
    public static Resolution Resolve(string phrase, Workspace context)
    {
        if (Command(phrase, context) is { } exact) return exact;
        var unwrapped = EverydayPhrases.Unwrap(phrase);
        return unwrapped.Length > 0 && unwrapped != phrase.Trim() && Command(unwrapped, context) is { } polite ? polite : EverydayPhrases.Resolve(phrase, context);
    }

    private static Resolution? Command(string phrase, Workspace context)
    {
        var raw = phrase.Trim();
        var p = Normalize(raw);
        if (p.Length == 0) return new(Array.Empty<ActionRequest>(), "I did not hear anything.");

        // Dictation first, so its text is never read as a command.
        var reply = ReplyPattern().Match(raw);
        if (reply.Success)
        {
            var text = Sentence(reply.Groups["text"].Value);
            var steps = new List<ActionRequest>();
            if (context.View != "compose") steps.Add(new("reply"));
            steps.Add(new("setBody", text));
            return new(steps);
        }
        var latest = LatestFromPattern().Match(p);
        if (latest.Success)
        {
            var sender = Title(latest.Groups["who"].Value);
            var steps = new List<ActionRequest>();
            if (context.View != "inbox") steps.Add(new("openInbox"));
            // "Latest" names one message: the newest from that sender, so no guess between Javier's two (S11 stays ambiguous).
            steps.AddRange(new ActionRequest[] { new("search", sender), new("next"), new("open"), new("read") });
            return context.View is "home" or "inbox" && context.Filter.Length == 0 && context.Inbox.Any(e => e.Sender == sender) ? new(steps) : null;
        }
        var search = SearchPattern().Match(p);
        // "find some e-mail from Javier" is a sentence about mail, not the text to look for.
        if (search.Success && !AboutMail().IsMatch(p)) return One("search", Title(search.Groups["what"].Value));
        var select = SelectPattern().Match(p);
        if (select.Success) return One("select", Title(select.Groups["what"].Value));

        return p switch
        {
            "inbox" or "open inbox" or "open the inbox" or "go to inbox" or "go to the inbox" => One("openInbox"),
            "read" or "read it" or "read the message" or "read message" or "read it again" => One("read"),
            "open" or "open it" or "open message" or "open the message" => One("open"),
            "save as draft" or "save as a draft" or "save draft" or "save the draft" or "save it as a draft" or "save it as draft" or "save" => One("saveDraft"),
            "send" or "send it" or "send the message" => One("requestSend"),
            "confirm" or "confirm send" or "yes send it" => One("confirm"),
            "cancel" or "stop" or "never mind" => One(p == "stop" ? "stop" : "cancel"),
            "back" or "go back" => One("back"),
            "where am i" or "where" => One("where"),
            "help" or "what can i do" or "what can i say" => One("help"),
            "repeat" or "say that again" or "again" => One("repeat"),
            "next" or "next message" => One("next"),
            "previous" or "previous message" => One("previous"),
            "reply" => One("reply"),
            "new message" or "compose" or "write a message" => One("compose"),
            "archive" or "archive it" => One("archive"),
            _ => null,
        };
    }

    private static Resolution One(string action, string? arg = null) => new(new[] { new ActionRequest(action, arg) });

    private static string Normalize(string s) => Regex.Replace(s.ToLowerInvariant().Trim().TrimEnd('.', '!', '?'), @"\s+", " ");

    private static string Title(string s) { s = s.Trim().TrimEnd('.', '!', '?'); return s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..]; }

    private static string Sentence(string s)
    {
        s = s.Trim();
        if (s.Length == 0) return s;
        s = char.ToUpperInvariant(s[0]) + s[1..];
        return s.EndsWith('.') || s.EndsWith('!') || s.EndsWith('?') ? s : s + ".";
    }

    [GeneratedRegex(@"^(?:please\s+)?reply\s+(?:that|saying|with)\s+(?<text>.+)$", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex ReplyPattern();

    [GeneratedRegex(@"^(?:please\s+)?(?:open|read|show)(?:\s+me)?\s+(?:the\s+)?(?:latest|last|newest|most recent)\s+(?:message|email|mail)\s+from\s+(?<who>[\p{L}' -]+)$")]
    private static partial Regex LatestFromPattern();

    [GeneratedRegex(@"^(?:search|find)(?:\s+for)?\s+(?<what>.+)$")]
    private static partial Regex SearchPattern();

    [GeneratedRegex(@"\b(?:e-?mails?|mails|messages?|from|about)\b")]
    private static partial Regex AboutMail();

    [GeneratedRegex(@"^select\s+(?<what>.+)$")]
    private static partial Regex SelectPattern();
}
