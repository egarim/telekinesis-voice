using System.Text.RegularExpressions;

namespace TelekinesisVoice.Core;

/// <summary>
/// The way people really ask: "can you help me find some e-mail from Javier?". Tried after the short commands, still
/// deterministic, and with the same rule: it only proposes requests, the <see cref="Workspace"/> decides. It may be
/// generous about finding and reading. It is never generous about sending: only a whole phrase that says so asks to send,
/// and only a whole yes answers the question that follows.
/// </summary>
public static partial class EverydayPhrases
{
    private static readonly IReadOnlyList<ActionRequest> None = Array.Empty<ActionRequest>();

    /// <summary>Takes off the polite wrapping: "Hey, could you please … for me, thanks".</summary>
    public static string Unwrap(string phrase)
    {
        var s = phrase.Trim();
        for (string before; ;)
        {
            before = s;
            s = Opening().Replace(s, "").TrimStart(' ', ',', '.', '!');
            if (s == before) break;
        }
        return Closing().Replace(s, "").Trim();
    }

    public static Resolution Resolve(string raw, Workspace w)
    {
        var said = Unwrap(raw);
        var p = Mail().Replace(Regex.Replace(said.ToLowerInvariant().Trim(' ', '.', '!', '?', ','), @"\s+", " "), m => m.Value.EndsWith('s') ? "messages" : "message");
        if (p.Length == 0)
            return Hello().IsMatch(raw) ? Tell($"Hello! {TryThese(w)}") : Tell($"Yes? {TryThese(w)}");

        // The question on the table comes first: yes and no mean nothing else while it waits.
        if (w.Pending is not null)
        {
            if (Yes().IsMatch(p)) return Do(new ActionRequest("confirm"));
            if (No().IsMatch(p)) return Do(new ActionRequest("back")); // keeps the text; "cancel" is what throws it away
        }
        if (Thanks().IsMatch(p)) return Tell("You're welcome.");

        if (NewMessage().Match(p) is { Success: true } n)
        {
            // Cut the dictated text out of what was said, not out of the lower-case copy.
            var body = SayingWhat().Match(said) is { Success: true } b ? Sentence(b.Groups["text"].Value) : null;
            var who = n.Groups["who"].Value;
            var steps = ToInbox(w, keepSearch: true).Append(new("compose")).ToList();
            if (who.Length > 0) steps.Add(new("setRecipient", Title(who)));
            if (body is not null) steps.Add(new("setBody", body));
            return new(steps);
        }

        var sender = w.Inbox.Select(e => e.Sender).Distinct().FirstOrDefault(s => Regex.IsMatch(p, $@"\b{Regex.Escape(s.ToLowerInvariant())}\b"));

        if (Answer().Match(said) is { Success: true } a)
        {
            var text = Sentence(a.Groups["text"].Value);
            // "say that one more time" is not an answer to anybody; only the longer forms are certain.
            var guess = said.StartsWith("say", StringComparison.OrdinalIgnoreCase);
            var named = w.Inbox.FirstOrDefault(e => string.Equals(e.Sender, a.Groups["who"].Value, StringComparison.OrdinalIgnoreCase));
            if (w.View == "compose") return Do(new ActionRequest("setBody", text));
            if (w.View == "message" && (named is null || named.Sender == w.SelectedEmail?.Sender)) return Do(new("reply"), new("setBody", text)) with { Guess = guess };
            if (named is not null) return new(Open(w, named).Append(new("reply")).Append(new("setBody", text)).ToList());
            return Tell("Which message should I answer? Say, for example, open the latest message from " + (w.Inbox.FirstOrDefault()?.Sender ?? "someone") + ".") with { Lost = true };
        }
        if (JustReply().IsMatch(p))
        {
            if (w.View == "message" && (sender is null || sender == w.SelectedEmail?.Sender)) return Do(new ActionRequest("reply"));
            if (sender is not null) return new(Open(w, w.Inbox.First(e => e.Sender == sender)).Append(new("reply")).ToList());
        }

        // It asked "who is it for?" or "what should it say?", and this is the answer. Read back before anything happens to it.
        if (w.View == "compose" && w.Draft is { } draft && w.Pending is null)
        {
            if (Send().IsMatch(p)) return Do(new ActionRequest("requestSend"));
            if (Save().IsMatch(p)) return Do(new ActionRequest("saveDraft"));
            if (draft.Recipient.Length == 0 && Recipient().Match(p) is { Success: true } to) return Do(new ActionRequest("setRecipient", Title(to.Groups["who"].Value)));
            if (draft.Recipient.Length > 0 && draft.Body.Length == 0) return Do(new ActionRequest("setBody", Sentence(raw)));
        }

        // From here on a "don't" would be read as its opposite, so ask instead.
        if (Negated().IsMatch(p)) return Tell($"All right, I will not do anything. {TryThese(w)}");
        if (Delete().IsMatch(p)) return Tell("I cannot delete messages. When one is open, say archive it, and it leaves the inbox.");

        if (w.View == "message" && sender is null)
        {
            if (ReadThis().IsMatch(p)) return Do(new ActionRequest("read"));
            if (Archive().IsMatch(p)) return Do(new ActionRequest("archive"));
        }
        if (w.View != "compose" && SaveFile().IsMatch(p))
        {
            var with = w.Inbox.Where(e => e.File is not null && (sender is null || e.Sender == sender)).ToList();
            var file = with.FirstOrDefault(e => Words($"{e.File!.Name} {e.Subject}".ToLowerInvariant().Replace('.', ' ')).Any(t => Regex.IsMatch(p, $@"\b{Regex.Escape(t)}\b")));
            // With a message open it is the one here, unless another was named.
            if (w.View == "message" && w.SelectedEmail is { } here && (sender is null || here.Sender == sender) && (file is null || file.Id == here.Id)) return Do(new ActionRequest("saveAttachment"));
            file ??= sender is not null ? with.FirstOrDefault() : null;
            if (file is not null) return new(Open(w, file, read: false).Append(new("saveAttachment")).ToList());
            return Tell(sender is not null ? $"{sender} sent no file." : "Which message is it in? Say, for example, save the attachment from " + (w.Inbox.FirstOrDefault(e => e.File is not null)?.Sender ?? "someone") + ".");
        }
        if (GoBack().IsMatch(p)) return Do(new ActionRequest("back"));
        if (Lost().IsMatch(p)) return Do(new ActionRequest("help"));

        // One message, by its place in the list, by who sent it or by what it is about.
        var place = Ordinal().Match(p);
        if (place.Success && w.View is "inbox" or "message")
        {
            var at = place.Groups["n"].Value switch { "second" or "two" => 1, "third" or "three" => 2, _ => 0 };
            return at < w.VisibleEmails.Count ? new(Open(w, w.VisibleEmails[at], keepSearch: true)) : Tell($"There {(w.VisibleEmails.Count == 1 ? "is only one message" : $"are only {w.VisibleEmails.Count} messages")} here.");
        }
        var about = w.Inbox.FirstOrDefault(e => Words(e.Subject).Any(t => Regex.IsMatch(p, $@"\b{Regex.Escape(t)}\b")) && (sender is null || e.Sender == sender));
        var wantsOne = One().IsMatch(p);
        if (about is not null && (wantsOne || Look().IsMatch(p))) return new(Open(w, about), Guess: true);
        if (sender is not null && wantsOne) return new(Open(w, w.Inbox.First(e => e.Sender == sender)), Guess: true);
        if (sender is not null && (Look().IsMatch(p) || p.Contains("message")))
            return new(ToInbox(w, keepSearch: true).Append(new("search", sender)).ToList(), Guess: true);
        if (Someone().Match(p) is { Success: true } other && Look().IsMatch(p))
            return Tell($"I see no message from {Title(other.Groups["who"].Value)}. You have messages from {string.Join(" and ", w.Inbox.Select(e => e.Sender).Distinct().Take(4))}.") with { Lost = true };

        if (w.View == "inbox")
        {
            if (NextOne().IsMatch(p)) return Do(new ActionRequest("next")) with { Guess = true };
            if (PreviousOne().IsMatch(p)) return Do(new ActionRequest("previous")) with { Guess = true };
        }
        if (Everything().IsMatch(p))
        {
            var steps = ToInbox(w).ToList();
            if (steps.Count == 0) steps.Add(new("where"));
            return new(steps, Guess: true);
        }
        return NotSure(w);
    }

    private static Resolution Do(params ActionRequest[] requests) => new(requests);
    private static Resolution Tell(string words) => new(None, words);

    /// <summary>The phrase itself is shown beside this, so it is not read back.</summary>
    internal static Resolution NotSure(Workspace w) => new(None, $"I am not sure what you want me to do. {TryThese(w)}", Lost: true);

    internal static string TryThese(Workspace w)
    {
        var some = Assistant.Suggestions(w);
        return $"You can say: {some[0]}{(some.Count > 1 ? $", or {char.ToLowerInvariant(some[1][0])}{some[1][1..]}" : "")}.";
    }

    /// <summary>The way back to the list. An unsaved draft refuses the first step, and says so.</summary>
    internal static IEnumerable<ActionRequest> ToInbox(Workspace w, bool keepSearch = false)
    {
        if (w.View == "home") return new ActionRequest[] { new("openInbox") };
        var steps = new List<ActionRequest>();
        if (w.View != "inbox") steps.Add(new("back"));
        if (w.Filter.Length > 0 && !keepSearch) { steps.Add(new("back")); steps.Add(new("openInbox")); }
        return steps;
    }

    internal static List<ActionRequest> Open(Workspace w, Email e, bool keepSearch = false, bool read = true)
    {
        if (w.View == "message" && w.Selected == e.Id) return read ? new() { new("read") } : new();
        var hidden = !w.VisibleEmails.Any(v => v.Id == e.Id);
        return ToInbox(w, keepSearch || !hidden).Concat(new ActionRequest[] { new("select", e.Id), new("open"), new("read") }).SkipLast(read ? 0 : 1).ToList();
    }

    private static IEnumerable<string> Words(string subject) =>
        subject.ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(t => t.Length > 3 && t is not ("your" or "from" or "here" or "with" or "wanted" or "ready" or "last" or "older"));

    private static string Title(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..];

    private static string Sentence(string s)
    {
        s = Title(s.Trim());
        return s.Length == 0 || s[^1] is '.' or '!' or '?' ? s : s + ".";
    }

    private const RegexOptions I = RegexOptions.IgnoreCase;
    [GeneratedRegex(@"^(?:hey|hi|hello|ok|okay|so|well|um+|uh+|and|please|now|then|computer|assistant|just|(?:can|could|would|will) you(?: please)?|help me(?: to)?(?= \w)|i(?:'d| would) like(?: you)? to|i (?:want|need)(?: you)? to|i(?:'m| am) (?:trying|looking) (?:to|for)|let(?:'s| us)|go ahead and)\b", I)] private static partial Regex Opening();
    [GeneratedRegex(@"[,\s]*\b(?:please|for me|thanks|thank you|right now)[\s.!?]*$", I)] private static partial Regex Closing();
    [GeneratedRegex(@"\be-?mails?\b|\bmails?\b")] private static partial Regex Mail();
    [GeneratedRegex(@"\b(?:hey|hi|hello)\b", I)] private static partial Regex Hello();
    [GeneratedRegex(@"^(?:thank you|thanks)\b.{0,12}$")] private static partial Regex Thanks();
    [GeneratedRegex(@"^(?:yes|yeah|yep|yes,? please|sure|correct|that's right|go ahead|do it|yes,? (?:send|do) it|yes,? go ahead)$")] private static partial Regex Yes();
    [GeneratedRegex(@"^(?:no|nope|wait|no,? wait|not yet|no,? thank(?:s| you)|(?:no,? )?(?:don't|do not)(?: send)?(?: (?:it|that|this))?)$")] private static partial Regex No();
    [GeneratedRegex(@"^(?:send|send (?:it|this|that|(?:the|my|this) (?:message|reply|answer)))(?: now)?$")] private static partial Regex Send();
    [GeneratedRegex(@"^(?:save|keep) (?:it|this|that|(?:the|my|this) (?:message|reply|answer|draft))(?: (?:for later|as (?:a )?draft))?$")] private static partial Regex Save();
    [GeneratedRegex(@"^(?:write|send|compose|start|create|make)(?: me)? (?:an? )?(?:new )?message(?: to (?:my )?(?<who>[\p{L}'-]+))?(?:$|,? (?:saying|that says|and say|to say|telling)\b)")] private static partial Regex NewMessage();
    [GeneratedRegex(@"\b(?:saying|that says|and say|to say|telling (?:him|her|them))(?: that)?[,:]?\s+(?<text>.+)$", I | RegexOptions.Singleline)] private static partial Regex SayingWhat();
    [GeneratedRegex(@"^(?:(?:tell|let) (?:my )?(?<who>[\p{L}'-]+)(?: know)?(?: that)?|(?:reply|answer|respond|write back|send (?:an? )?(?:reply|answer))(?: (?:to )?(?<who>(?!that\b|saying\b|with\b|and\b|to\b)[\p{L}'-]+))?(?: that| saying| with| and say(?: that)?| to say(?: that)?|:)|say(?: that)?)[,:]?\s+(?!(?:about|something|a joke)\b)(?<text>.+)$", I | RegexOptions.Singleline)] private static partial Regex Answer();
    [GeneratedRegex(@"^(?:reply|answer|respond|write back)(?: (?:to )?(?:it|this|that|him|her|them|(?:the |this )?message|[\p{L}'-]+))?$")] private static partial Regex JustReply();
    [GeneratedRegex(@"^(?:to |it's for |it is for |for )?(?<who>[\p{L}'-]+)$")] private static partial Regex Recipient();
    [GeneratedRegex(@"\b(?:don't|do not|never|not)\b")] private static partial Regex Negated();
    [GeneratedRegex(@"\b(?:delete|erase|trash|throw)\b")] private static partial Regex Delete();
    [GeneratedRegex(@"^(?:read|repeat)(?: (?:it|this|that|the message|this message))?(?: (?:to me|aloud|out loud|again))*$|^what (?:does|did) (?:it|this|he|she|they|the message|this message) (?:say|want|write)$|^what is it about$")] private static partial Regex ReadThis();
    [GeneratedRegex(@"^(?:save|download|keep|store|get)\b.*\b(?:attachments?|files?|photos?|pictures?|images?|documents?|invoice|recipe)\b")] private static partial Regex SaveFile();
    [GeneratedRegex(@"^(?:archive|put away|file)(?: (?:it|this|that|(?:the|this) message|this one))?$")] private static partial Regex Archive();
    [GeneratedRegex(@"^(?:go |take me |get )?back(?: (?:to )?(?:the |my )?(?:inbox|list|messages))?$|^close (?:it|this|the message)$")] private static partial Regex GoBack();
    [GeneratedRegex(@"^(?:i(?:'m| am) lost|help(?: me)?|what (?:can|should) (?:i|you) (?:do|say)(?: here| now)?|what now|what are my options)$")] private static partial Regex Lost();
    [GeneratedRegex(@"^(?:open|read|show|give|play)(?: me)?(?: the)? (?:(?:message|number) )?(?<n>first|second|third|one|two|three)(?: one| message)?$")] private static partial Regex Ordinal();
    [GeneratedRegex(@"\b(?:open|read|latest|last|newest|recent)\b|^what (?:did|does|is|was)\b")] private static partial Regex One();
    [GeneratedRegex(@"\b(?:find|search|look|looking|show|list|see|check|any|some|get|got|have|has|where|is there|did|write|wrote|written|sent|about)\b")] private static partial Regex Look();
    [GeneratedRegex(@"\bfrom (?:my )?(?<who>[\p{L}'-]+)$")] private static partial Regex Someone();
    [GeneratedRegex(@"\bnext\b")] private static partial Regex NextOne();
    [GeneratedRegex(@"\bprevious\b|\bone before\b")] private static partial Regex PreviousOne();
    [GeneratedRegex(@"\bmessages?\b|\binbox\b|^what(?:'s| is) new$|\banything new\b")] private static partial Regex Everything();
}
