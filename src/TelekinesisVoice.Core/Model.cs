namespace TelekinesisVoice.Core;

/// <summary>Who asked for an action. All go through the same <see cref="Workspace.Execute"/>; none is privileged.</summary>
public enum Modality { Visual, Voice, Typed, Agent, Test, Keys }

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

public sealed record Email(string Id, string Sender, string Subject, string Body, string When = "", bool Unread = false, Attachment? File = null);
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
            new Email("m2", "Anna", "Shipment documents", "The documents are available."),
            new Email("m3", "Javier", "Older report", "Please see the report."),
        },
        new[] { new CalendarEvent("e1", "Existing appointment", "2027-01-08T10:00") },
        new[] { new Document("d1", "Meeting notes", "Synthetic meeting notes.") });

    /// <summary>The mailbox the demo opens: invented people and messages, newest first. The spec's checks keep the small one above.</summary>
    public static Fixture Demo { get; } = Default with
    {
        Emails = new[]
        {
            new Email("m1", "Javier", "Friday meeting", "Can you attend Friday at ten?", "10:24", true),
            new Email("m4", "Mom", "Lunch on Sunday", "I am making your favourite soup. Will you come at one?", "9:51", true),
            new Email("m5", "Clinic", "Appointment reminder", "Your check-up is on Tuesday at half past nine. Please bring your card.", "9:05", true),
            new Email("m2", "Anna", "Shipment documents", "The documents are available.", "8:40"),
            new Email("m6", "Carlos", "Photos from the trip", "I put all the photos in one album. This one from the beach is the best.", "Yesterday", true, new("Beach.png", Packed: "Beach.png")),
            new Email("m7", "Library", "Your book is here", "The audiobook you asked for is ready. We keep it for you until Saturday.", "Yesterday"),
            new Email("m8", "Sofia", "Birthday party", "It starts at six. Can you bring the music?", "Yesterday"),
            new Email("m9", "Anna", "Invoice for December", "The invoice is attached. Payment is due at the end of the month.", "Tuesday", File: new("Invoice December.txt", "INVOICE 2026-12 (sample)\n\nShipment of 12 boxes      120.00\nInsurance                   8.50\n\nTotal                     128.50\nDue 31 December\n")),
            new Email("m10", "Mom", "The new phone", "I managed to call your aunt with it, all by myself!", "Tuesday"),
            new Email("m11", "Pharmacy", "Prescription ready", "Your prescription is ready to pick up. We are open until eight.", "Monday"),
            new Email("m12", "Javier", "Travel plan", "The train leaves at seven fifteen from platform four.", "Monday"),
            new Email("m13", "Carlos", "Football on Thursday", "We are one player short. Are you in?", "Sunday"),
            new Email("m3", "Javier", "Older report", "Please see the report.", "Last week"),
            new Email("m14", "Sofia", "Recipe you wanted", "Two cups of rice, one onion, and patience.", "Last week", File: new("Rice for four.txt", "Rice for four\n\n2 cups of rice\n1 onion\n4 cups of broth\nPatience\n\nFry the onion slowly. Add the rice, then the broth.\nDo not stir. Really.\n")),
        },
    };
}
