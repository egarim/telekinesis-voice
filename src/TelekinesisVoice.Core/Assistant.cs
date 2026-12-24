namespace TelekinesisVoice.Core;

/// <summary>What the assistant's face shows. Speaking is separate: the mouth moves in any mood.</summary>
public enum AssistantMood { Idle, Checking, Listening, Thinking, Asking, Happy, Sorry }

/// <summary>
/// The assistant's face and suggestions, derived from real outcomes and the current view only. It decides nothing:
/// a suggestion is a phrase that goes through <see cref="PhraseResolver"/> and <see cref="Workspace.Execute"/>.
/// </summary>
public static class Assistant
{
    /// <summary>The face for an outcome. Happy only after something was verified, never for a request alone.</summary>
    public static AssistantMood MoodFor(Outcome outcome) => outcome.Status switch
    {
        Status.Verified or Status.VerifiedSynthetic => AssistantMood.Happy,
        Status.ConfirmationRequired or Status.Unsaved or Status.Ambiguous => AssistantMood.Asking,
        Status.Boundary => AssistantMood.Sorry,
        _ => outcome.Refused ? AssistantMood.Sorry : AssistantMood.Idle,
    };

    /// <summary>The face to go back to when a reaction ends: still asking while an exact send waits for its answer.</summary>
    public static AssistantMood Resting(Workspace workspace) => workspace.Pending is null ? AssistantMood.Idle : AssistantMood.Asking;

    /// <summary>Phrases that work in the current view, shown as buttons for people who do not know what to say yet.</summary>
    public static IReadOnlyList<string> Suggestions(Workspace workspace) => workspace.View switch
    {
        "home" or "inbox" => new[] { "Open the latest message from Javier", "New message", "Where am I" },
        "message" when workspace.SelectedEmail is { File: not null } m => new[] { workspace.SavedFile?.Message == m.Id ? "Show it in the explorer" : "Save the attachment", "Read it", "Archive it" },
        "message" => new[] { "Read it", "Reply that I got it, thanks", "Archive it" },
        "compose" when workspace.Pending is not null => new[] { "Confirm", "Cancel" },
        "compose" => new[] { "Save as draft", "Send it", "Cancel" },
        _ => new[] { "Go back", "Help" },
    };
}
