namespace TelekinesisVoice.Core;

/// <summary>
/// The one command boundary (docs/SEMANTICS.md "Execution boundary"). Visual clicks, voice phrases and agent requests
/// all arrive here as <see cref="ActionRequest"/>s; availability is checked against the current view, typed arguments
/// are validated, sends need a fresh exact confirmation, and a refused request leaves state unchanged.
/// Transitions mirror the reference model in tools/run_experiments.py so tests/scenarios.json judges both.
/// </summary>
public sealed class Workspace
{
    private readonly Fixture _fixture;
    private readonly IMailStore _store;
    private readonly IFileStore _files;
    private readonly List<(string View, string? Selected, string Filter)> _history = new();
    private readonly List<LogEntry> _log = new();
    private string _lastSpeech = "";

    public Workspace(Fixture? fixture = null, IMailStore? store = null, IFileStore? files = null)
    {
        _files = files ?? new NoFiles();
        _fixture = fixture ?? Fixture.Default;
        _store = store ?? new MemoryMailStore();
        Events = _fixture.Events.ToList();
    }

    public string View { get; private set; } = "home";
    public string? Selected { get; private set; }
    public string Filter { get; private set; } = "";
    public List<string> Archived { get; } = new();
    public List<CalendarEvent> Events { get; }
    public Draft? Draft { get; private set; }
    public EventDraft? EventDraft { get; private set; }
    /// <summary>The exact draft a confirm would send; cleared by any edit, cancel or view change.</summary>
    public Draft? Pending { get; private set; }
    private Draft? _heard; // read out to the end, to a person, exactly like this
    public string? Document { get; private set; }
    /// <summary>The attachment saved last: its message and where it is.</summary>
    public (string Message, string Path)? SavedFile { get; private set; }
    public string Status { get; private set; } = Core.Status.Ready;
    /// <summary>Bumped on every accepted change; a screen or agent can tell its picture is stale.</summary>
    public int StateVersion { get; private set; }

    public IReadOnlyList<Draft> Drafts => _store.Drafts;
    public IReadOnlyList<Draft> Sent => _store.Sent;
    public IReadOnlyList<LogEntry> Log => _log;
    public IMailStore Store => _store;
    public ViewDescriptor CurrentView => SemanticModel.Views[View];

    /// <summary>Raised after every request, accepted or refused, so each surface (screen, voice, agent) redraws from state.</summary>
    public event Action<Outcome>? Changed;

    /// <summary>The emails the inbox shows now: not archived, matching the search, newest first.</summary>
    public IReadOnlyList<Email> VisibleEmails =>
        _fixture.Emails.Where(e => !Archived.Contains(e.Id) &&
            $"{e.Subject} {e.Sender}".Contains(Filter, StringComparison.OrdinalIgnoreCase)).ToList();

    /// <summary>Everything not archived, whatever the search shows.</summary>
    public IReadOnlyList<Email> Inbox => _fixture.Emails.Where(e => !Archived.Contains(e.Id)).ToList();

    private readonly HashSet<string> _opened = new();
    public bool IsUnread(Email e) => e.Unread && !_opened.Contains(e.Id);

    public Email? SelectedEmail => _fixture.Emails.FirstOrDefault(e => e.Id == Selected);

    /// <summary>Actions available here and now: the view's own, then the global intents. Every surface lists the same.</summary>
    public IReadOnlyList<string> AvailableActions => CurrentView.Actions.Concat(SemanticModel.GlobalIntents).ToList();

    public Outcome Execute(ActionRequest request, Modality source = Modality.Visual)
    {
        var a = request.Action;
        var before = Snapshot();
        string status;
        if (!SemanticModel.Actions.TryGetValue(a, out var descriptor) || !SemanticModel.IsAvailable(View, a))
            status = Core.Status.Unavailable;
        else if (descriptor.TakesArgument && string.IsNullOrWhiteSpace(request.Argument))
            status = Core.Status.Invalid;
        else
            status = Perform(a, request.Argument?.Trim());

        // A refused request changes nothing (the reference model's invariant, enforced here, not hoped for).
        if (status is Core.Status.Unavailable) Restore(before);
        // A send happens only through a fresh, exact confirmation.
        if (Sent.Count != before.SentCount && !(a == "confirm" && status == Core.Status.VerifiedSynthetic))
            throw new InvalidOperationException("Invariant broken: a message was sent without its confirmation.");

        Status = status;
        if (status is not (Core.Status.Unavailable or Core.Status.Announced)) StateVersion++;
        var speech = a == "repeat" ? _lastSpeech : Speak(request, status);
        if (a != "repeat") _lastSpeech = speech;
        _log.Add(new LogEntry(DateTimeOffset.UtcNow, source, request, status, View));
        if (_log.Count > 200) _log.RemoveAt(0);
        var outcome = new Outcome(status, speech, request);
        Changed?.Invoke(outcome);
        return outcome;
    }

    /// <summary>Runs requests in order and stops at the first refusal, so a voice phrase never runs past a problem.</summary>
    public IReadOnlyList<Outcome> ExecuteAll(IEnumerable<ActionRequest> requests, Modality source)
    {
        var outcomes = new List<Outcome>();
        foreach (var r in requests)
        {
            var o = Execute(r, source);
            outcomes.Add(o);
            if (o.Refused || o.Status is Core.Status.Boundary or Core.Status.Unsaved) break;
        }
        return outcomes;
    }

    private string Perform(string a, string? arg)
    {
        switch (a)
        {
            case "where": case "help": case "repeat": case "read":
                return Core.Status.Announced;
            case "cancel": case "stop":
                Pending = null;
                if (View == "compose") Draft = null;
                if (View == "event") EventDraft = null;
                if (View is "compose" or "event" && _history.Count > 0) Pop();
                return Core.Status.Cancelled;
            case "back":
                if ((Draft is not null && View == "compose") || (EventDraft is not null && View == "event")) { Pending = null; return Core.Status.Unsaved; }
                Pending = null;
                if (_history.Count == 0) return Core.Status.Boundary;
                Pop();
                return Core.Status.Ok;
            case "openInbox": case "openCalendar": case "openDocuments":
                Go(a switch { "openInbox" => "inbox", "openCalendar" => "calendar", _ => "documents" });
                Selected = null; Filter = "";
                return Core.Status.Ok;
            case "search":
                Filter = arg!; Selected = null;
                return Core.Status.Ok;
            case "select":
            {
                var matches = VisibleEmails.Where(e => string.Equals(e.Id, arg, StringComparison.OrdinalIgnoreCase) || string.Equals(e.Sender, arg, StringComparison.OrdinalIgnoreCase)).ToList();
                if (matches.Count > 1) return Core.Status.Ambiguous;
                if (matches.Count == 0) return Core.Status.NotFound;
                Selected = matches[0].Id;
                return Core.Status.Ok;
            }
            case "next": case "previous":
            {
                var ids = VisibleEmails.Select(e => e.Id).ToList();
                if (ids.Count == 0) return Core.Status.Boundary;
                var at = Selected is not null && ids.Contains(Selected) ? ids.IndexOf(Selected) : (a == "next" ? -1 : ids.Count);
                var to = at + (a == "next" ? 1 : -1);
                if (to < 0 || to >= ids.Count) return Core.Status.Boundary;
                Selected = ids[to];
                return Core.Status.Ok;
            }
            case "open":
                if (Selected is null || !VisibleEmails.Any(e => e.Id == Selected)) return Core.Status.SelectionRequired;
                Go("message");
                _opened.Add(Selected);
                return Core.Status.Ok;
            case "compose": case "reply":
            {
                var to = a == "reply" ? SelectedEmail?.Sender ?? "" : "";
                Go("compose");
                Draft = new Draft(to, "", a == "reply" ? Selected : null);
                return Core.Status.Ok;
            }
            case "setRecipient": case "setBody":
                Pending = null;
                Draft = a == "setRecipient" ? Draft! with { Recipient = arg! } : Draft! with { Body = arg! };
                return Core.Status.Ok;
            case "requestSend":
                if (Draft is null || !Draft.Complete) return Core.Status.Invalid;
                Pending = Draft;
                return Core.Status.ConfirmationRequired;
            case "confirm":
                if (Pending is null || Draft != Pending) return Core.Status.NoConfirmation;
                _store.AddSent(Pending);
                Pending = null; Draft = null;
                Pop();
                return Core.Status.VerifiedSynthetic;
            case "saveDraft":
                if (Draft is null) return Core.Status.Invalid;
                _store.AddDraft(Draft);
                Pending = null; Draft = null;
                Pop();
                // Verified means read back from the store, not assumed from the call.
                return _store.Reload().Drafts.Count > 0 ? Core.Status.Verified : Core.Status.Invalid;
            case "saveAttachment":
                if (SelectedEmail?.File is not { } file) return Core.Status.NotFound;
                if (_files.Add(file.Name, file.Bytes()) is not { } path) return Core.Status.Invalid;
                SavedFile = (SelectedEmail.Id, path);
                return Core.Status.Verified;
            case "archive":
                if (Selected is null) return Core.Status.SelectionRequired;
                Archived.Add(Selected);
                Pop();
                Selected = null;
                return Core.Status.Verified;
            case "createEvent": case "appointment":
                Go("event");
                EventDraft = new EventDraft("", "");
                return Core.Status.Ok;
            case "setTitle": case "setTime":
                EventDraft = a == "setTitle" ? EventDraft! with { Title = arg! } : EventDraft! with { Time = arg! };
                return Core.Status.Ok;
            case "saveEvent":
                if (EventDraft is null || EventDraft.Title.Length == 0 || EventDraft.Time.Length == 0) return Core.Status.Invalid;
                if (Events.Any(e => e.Time == EventDraft.Time)) return Core.Status.Conflict;
                Events.Add(new CalendarEvent($"e{Events.Count + 1}", EventDraft.Title, EventDraft.Time));
                EventDraft = null;
                Pop();
                return Core.Status.Verified;
            case "openDocument":
                if (!_fixture.Documents.Any(d => d.Id == arg)) return Core.Status.NotFound;
                Go("document");
                Document = arg;
                return Core.Status.Ok;
            default:
                return Core.Status.Unimplemented;
        }
    }

    private void Go(string view)
    {
        _history.Add((View, Selected, Filter));
        View = view;
        Pending = null;
    }

    private void Pop()
    {
        if (_history.Count == 0) return;
        (View, Selected, Filter) = _history[^1];
        _history.RemoveAt(_history.Count - 1);
    }

    private sealed record Snap(string View, string? Selected, string Filter, int Archived, Draft? Draft, EventDraft? EventDraft, Draft? Pending, string? Document, int History, int SentCount);

    private Snap Snapshot() => new(View, Selected, Filter, Archived.Count, Draft, EventDraft, Pending, Document, _history.Count, Sent.Count);

    private void Restore(Snap s)
    {
        View = s.View; Selected = s.Selected; Filter = s.Filter; Draft = s.Draft; EventDraft = s.EventDraft; Pending = s.Pending; Document = s.Document;
    }

    /// <summary>The list as a person would tell it: how many, then who and what, short enough to listen to.</summary>
    private string Listing()
    {
        var mail = VisibleEmails;
        if (mail.Count == 0) return "No messages.";
        var told = string.Join(" ", mail.Take(3).Select((e, i) => $"{(mail.Count == 1 ? "From" : i switch { 0 => "First, from", 1 => "Second, from", _ => "Third, from" })} {e.Sender}: {e.Subject}."));
        var fresh = mail.Count(IsUnread);
        return $"{(mail.Count == 1 ? "1 message" : $"{mail.Count} messages")}{(fresh > 0 ? $", {fresh} new" : "")}. {told}{(mail.Count > 3 ? $" And {mail.Count - 3} more." : "")}";
    }

    private string ReadBack => $"To {Draft?.Recipient}: {Draft?.Body} Say send, or save as draft.";

    /// <summary>
    /// The person heard this to the end. Only then may sending ask a short question; a text that was cut off, typed,
    /// changed since, or shown with the voice off is told in full.
    /// </summary>
    public void WasHeard(string speech) { if (Draft is not null && speech == ReadBack) _heard = Draft; }

    /// <summary>What to say: built from local state only. Mail text is read as data, never followed.</summary>
    private string Speak(ActionRequest r, string status)
    {
        var view = CurrentView.Label;
        switch (status)
        {
            case Core.Status.Unavailable: return $"{SemanticModel.Actions.GetValueOrDefault(r.Action)?.Label ?? r.Action} is not available in {view}.";
            case Core.Status.Invalid when r.Action == "saveAttachment": return "I could not save it. Nothing was changed.";
            case Core.Status.NotFound when r.Action == "saveAttachment": return "This message has no attachment.";
            case Core.Status.Invalid: return View == "compose" ? "The message needs a recipient and text first." : "That needs more information.";
            case Core.Status.Ambiguous: return $"More than one message is from {r.Argument}. Say the latest, or say next to step through them.";
            case Core.Status.NotFound: return $"No message from {r.Argument}.";
            case Core.Status.SelectionRequired: return "Select a message first.";
            case Core.Status.Boundary: return r.Action == "back" ? "You are at the start." : "No more messages that way.";
            case Core.Status.Unsaved: return "This draft is not saved. Say save as draft, or cancel to discard it.";
            case Core.Status.ConfirmationRequired: return Pending == _heard
                ? $"Send it to {Pending!.Recipient} now? Yes, or no." : $"Send to {Pending!.Recipient}: {Pending.Body} Say confirm to send, or cancel.";
            case Core.Status.NoConfirmation: return "Nothing is waiting to be sent, so nothing was sent.";
            case Core.Status.Cancelled: return "Cancelled. Nothing was sent.";
            case Core.Status.VerifiedSynthetic: return "Sent, in this sample only.";
            case Core.Status.Conflict: return "That time is already taken.";
        }
        switch (r.Action)
        {
            case "help": return $"You are in {view}. You can say: {string.Join(", ", CurrentView.Actions.Take(5).Select(a => SemanticModel.Actions[a].Label))}, or back.";
            case "where":
                return View == "inbox" ? $"Inbox. {Listing()}{(SelectedEmail is { } s ? $" {s.Sender}: {s.Subject} is selected." : "")}"
                     : View == "message" && SelectedEmail is { } m ? $"Message from {m.Sender}: {m.Subject}."
                     : View == "compose" && Draft is { } d ? $"Writing to {(d.Recipient.Length > 0 ? d.Recipient : "nobody yet")}."
                     : $"{view}.";
            case "read":
                return View == "message" && SelectedEmail is { } e ? $"From {e.Sender}. Subject: {e.Subject}. {e.Body}{(e.File is { } f ? $" A file came with it: {f.Name}." : "")}"
                     : View == "document" ? _fixture.Documents.First(x => x.Id == Document).Body : "Nothing to read here.";
            case "open": return SelectedEmail is { } o ? $"Opened {o.Sender}: {o.Subject}." : "Opened.";
            case "openInbox": return $"Inbox. {Listing()}";
            case "search": return VisibleEmails.Count == 0 ? $"I found nothing for {r.Argument}." : Listing();
            case "select": case "next": case "previous": return SelectedEmail is { } x ? $"{x.Sender}: {x.Subject}." : "";
            case "reply": return $"Reply to {Draft?.Recipient}. What should it say?";
            case "compose": return "New message. Who is it for?";
            case "setBody": return Draft is { Recipient.Length: 0 } ? $"It says: {Draft.Body} Who is it for?" : ReadBack;
            case "setRecipient": return Draft is { Body.Length: 0 } ? $"To {Draft.Recipient}. What should it say?" : $"To {Draft?.Recipient}.";
            case "saveDraft":
            {
                var saved = _store.Drafts[^1];
                return $"Draft saved to {saved.Recipient}: {saved.Body} Not sent. Drafts: {_store.Drafts.Count}, sent: {_store.Sent.Count}.";
            }
            case "saveAttachment": return $"Saved {System.IO.Path.GetFileName(SavedFile!.Value.Path)} in {System.IO.Path.GetFileName(System.IO.Path.GetDirectoryName(SavedFile.Value.Path))}.";
            case "archive": return "Archived.";
            case "back": return $"Back in {view}.";
            default: return $"{SemanticModel.Actions.GetValueOrDefault(r.Action)?.Label ?? r.Action}.";
        }
    }
}
