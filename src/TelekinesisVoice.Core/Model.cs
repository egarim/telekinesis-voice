namespace TelekinesisVoice.Core;

/// <summary>Who asked for an action. All three go through the same <see cref="Workspace.Execute"/>; none is privileged.</summary>
public enum Modality { Visual, Voice, Typed, Agent, Test }

/// <summary>One structured request at the command boundary: a stable action id and at most one typed argument.</summary>
public sealed record ActionRequest(string Action, string? Argument = null)
{
    public override string ToString() => Argument is null ? Action : $"{Action}({Argument})";
}

/// <summary>
/// Outcome statuses, the same words as the reference model (tools/run_experiments.py) so the
/// shared scenarios (tests/scenarios.json) can judge both.
/// </summary>
public static class Status
{
    public const string Ready = "ready", Ok = "ok", Announced = "announced", Cancelled = "cancelled", Unsaved = "unsaved",
        Boundary = "boundary", Ambiguous = "ambiguous", NotFound = "notFound", SelectionRequired = "selectionRequired",
        Invalid = "invalid", ConfirmationRequired = "confirmationRequired", NoConfirmation = "noConfirmation",
        Verified = "verified", VerifiedSynthetic = "verifiedSynthetic", Conflict = "conflict", Unavailable = "unavailable",
        Unimplemented = "unimplemented";
}

public sealed record Email(string Id, string Sender, string Subject, string Body);
public sealed record CalendarEvent(string Id, string Title, string Time);
public sealed record Document(string Id, string Title, string Body);

/// <summary>A reply or new message being written. Mutable only through the boundary's setRecipient/setBody.</summary>
public sealed record Draft(string Recipient, string Body, string? InReplyTo = null)
{
    public bool Complete => Recipient.Length > 0 && Body.Length > 0;
}

public sealed record EventDraft(string Title, string Time);

/// <summary>One line of the bounded action log the assistant panel shows.</summary>
public sealed record LogEntry(DateTimeOffset At, Modality Source, ActionRequest Request, string Status, string View);

/// <summary>What happened, and the words to say. Speech is built from local state, never from model output.</summary>
public sealed record Outcome(string Status, string Speech, ActionRequest Request)
{
    public bool Refused => Status is "unavailable" or "invalid" or "noConfirmation" or "selectionRequired" or "notFound" or "ambiguous" or "conflict" or "unimplemented";
}

/// <summary>The synthetic world the demo runs on: no account, server or network (docs/UNO-TANK-SUBMISSION.md).</summary>
public sealed record Fixture(IReadOnlyList<Email> Emails, IReadOnlyList<CalendarEvent> Events, IReadOnlyList<Document> Documents)
{
    /// <summary>The spec's fixture (spec/application.json). Emails are newest first: m1 is Javier's latest.</summary>
    public static Fixture Default { get; } = new(
        new[]
        {
            new Email("m1", "Javier", "Friday meeting", "Can you attend Friday at ten?"),
            new Email("m2", "Julia", "Shipment documents", "The documents are available."),
            new Email("m3", "Javier", "Older report", "Please see the report."),
        },
        new[] { new CalendarEvent("e1", "Existing appointment", "2027-01-08T10:00") },
        new[] { new Document("d1", "Meeting notes", "Synthetic meeting notes.") });
}
