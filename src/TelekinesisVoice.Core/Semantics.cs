namespace TelekinesisVoice.Core;

public enum ViewKind { Navigation, Collection, Detail, Form }

/// <summary>A view of the semantic model: its kind, the object it shows, its default action and what can be done in it.</summary>
public sealed record ViewDescriptor(string Id, ViewKind Kind, string? Object, string? DefaultAction, IReadOnlyList<string> Actions, string Label);

/// <summary>An action's contract: whether it needs a typed argument, whether it must be confirmed, its risk and postcondition.</summary>
public sealed record ActionDescriptor(string Id, string Label, bool TakesArgument = false, bool Confirmation = false, string? Risk = null, string? Postcondition = null);

/// <summary>
/// The Mail workspace's semantic model, written once in C# and checked against spec/application.json by the
/// conformance runner. Visual controls, the voice menu and the agent route all read it; none adds actions to it.
/// </summary>
public static class SemanticModel
{
    public const string Version = "0.1-proposal";

    public static readonly IReadOnlyList<string> GlobalIntents = new[] { "where", "help", "repeat", "back", "cancel", "stop" };

    public static readonly IReadOnlyDictionary<string, ViewDescriptor> Views = new[]
    {
        new ViewDescriptor("home", ViewKind.Navigation, null, null, new[] { "openInbox", "openCalendar", "openDocuments" }, "Home"),
        new ViewDescriptor("inbox", ViewKind.Collection, "email", "open", new[] { "select", "next", "previous", "search", "open", "compose" }, "Inbox"),
        new ViewDescriptor("message", ViewKind.Detail, "email", null, new[] { "read", "reply", "saveAttachment", "archive", "appointment" }, "Message"),
        new ViewDescriptor("compose", ViewKind.Form, "draft", null, new[] { "setRecipient", "setBody", "saveDraft", "requestSend", "confirm" }, "Compose"),
        new ViewDescriptor("calendar", ViewKind.Collection, "event", null, new[] { "createEvent" }, "Calendar"),
        new ViewDescriptor("event", ViewKind.Form, "event", null, new[] { "setTitle", "setTime", "saveEvent" }, "Event"),
        new ViewDescriptor("documents", ViewKind.Collection, "document", null, new[] { "openDocument" }, "Documents"),
        new ViewDescriptor("document", ViewKind.Detail, "document", null, new[] { "read" }, "Document"),
    }.ToDictionary(v => v.Id);

    public static readonly IReadOnlyDictionary<string, ActionDescriptor> Actions = new[]
    {
        new ActionDescriptor("openInbox", "Open inbox"), new ActionDescriptor("openCalendar", "Open calendar"), new ActionDescriptor("openDocuments", "Open documents"),
        new ActionDescriptor("select", "Select a message", TakesArgument: true), new ActionDescriptor("next", "Next message"), new ActionDescriptor("previous", "Previous message"),
        new ActionDescriptor("search", "Search", TakesArgument: true), new ActionDescriptor("open", "Open message"), new ActionDescriptor("compose", "New message"),
        new ActionDescriptor("read", "Read aloud"), new ActionDescriptor("reply", "Reply"),
        new ActionDescriptor("saveAttachment", "Save attachment", Postcondition: "one new file, read back; no file replaced"),
        new ActionDescriptor("archive", "Archive", Postcondition: "selected message marked archived"), new ActionDescriptor("appointment", "Make an appointment"),
        new ActionDescriptor("setRecipient", "Set recipient", TakesArgument: true), new ActionDescriptor("setBody", "Set message text", TakesArgument: true),
        new ActionDescriptor("saveDraft", "Save as draft", Postcondition: "persist draft; no send"),
        new ActionDescriptor("requestSend", "Send", Confirmation: true, Risk: "externalCommunication", Postcondition: "pending exact draft"),
        new ActionDescriptor("confirm", "Confirm send", Postcondition: "one synthetic sent message"),
        new ActionDescriptor("createEvent", "New event"), new ActionDescriptor("setTitle", "Set title", TakesArgument: true), new ActionDescriptor("setTime", "Set time", TakesArgument: true),
        new ActionDescriptor("saveEvent", "Save event", Postcondition: "event persisted exactly once; no conflicting time"),
        new ActionDescriptor("openDocument", "Open document", TakesArgument: true),
        new ActionDescriptor("where", "Where am I"), new ActionDescriptor("help", "Help"), new ActionDescriptor("repeat", "Repeat"),
        new ActionDescriptor("back", "Back"), new ActionDescriptor("cancel", "Cancel"), new ActionDescriptor("stop", "Stop"),
    }.ToDictionary(a => a.Id);

    /// <summary>Whether <paramref name="action"/> may run in <paramref name="view"/>: a global intent, or one the view declares.</summary>
    public static bool IsAvailable(string view, string action) =>
        GlobalIntents.Contains(action) || (Views.TryGetValue(view, out var v) && v.Actions.Contains(action));
}
