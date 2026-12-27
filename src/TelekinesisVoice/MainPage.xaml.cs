using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using TelekinesisVoice.Agent;
using TelekinesisVoice.Core;
using TelekinesisVoice.Voice;
using Windows.System;

namespace TelekinesisVoice;

/// <summary>
/// The Mail demo's one screen. It draws from <see cref="Workspace"/> state and sends every click and phrase
/// through <see cref="Workspace.Execute"/>, so the three ways to interact cannot drift apart.
/// </summary>
public sealed partial class MainPage : Page
{
    private readonly Workspace _workspace;
    private readonly JsonMailStore _store;
    private IVoiceProvider _voice = null!; // set by UseVoice, and again when the setup finds a better one
    private CancellationTokenSource? _speaking;
    private readonly DispatcherTimer _reaction = new() { Interval = TimeSpan.FromSeconds(4) };
    private readonly TalkKeys? _talkKeys;
    private Companion? _companion;
    private readonly OnScreen _onScreen;
    private readonly MovingList _list;
    private readonly DispatcherTimer _typing = new() { Interval = TimeSpan.FromMilliseconds(220) };
    private string _shown = "";
    private readonly TelekinesisEyes _eyes = new();
    private readonly HeardLog _heard;
    private readonly string _mascotFile, _downloads;
    private readonly ChatUnderstanding? _model;
    private CancellationTokenSource? _thinking;
    private XRay? _xray;
    private bool _xrayOpening;
    private MicrophoneCheck _check = new();
    private readonly HashSet<VirtualKey> _typedTalkKeys = new();
    private (TextBox Box, string Text, int Caret)? _beforeTalk;
    private Task _speech = Task.CompletedTask;
    private bool _listening, _opening, _recognising, _byKeys, _keysHeld, _speakAloud, _rendering;
    private string _suggested = "";
    private LogEntry? _startup; // the app opened the inbox itself; the activity list shows only what someone asked for

    public MainPage()
    {
        InitializeComponent();
        _onScreen = new OnScreen(ShowAllButton, EmptyPanel, MessagePanel, OpenButton, FileCard, SaveFileButton, ShowFileButton, MessageActions, ComposePanel, ConfirmStrip, ComposeActions);
        var args = Environment.GetCommandLineArgs();
        var dataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "telekinesis-voice");
        var mailbox = Path.Combine(dataDir, "mailbox.json");
        // A fresh mailbox for a repeatable run from a blank start (issue #10); the previous one is kept beside it.
        if (args.Contains("--fresh-mailbox") && File.Exists(mailbox)) File.Move(mailbox, mailbox + $".{DateTime.UtcNow:yyyyMMddHHmmss}.bak");
        _store = new JsonMailStore(mailbox);
        _mascotFile = Path.Combine(dataDir, "mascot.txt");
        Directory.CreateDirectory(dataDir);
        var asked = args.FirstOrDefault(a => a.StartsWith("--mascot="))?["--mascot=".Length..];
        if (_shelf.Find(asked ?? (File.Exists(_mascotFile) ? File.ReadAllText(_mascotFile) : "")) is { } who) Controls.Mascot.Current = who;
        _setupDone = Path.Combine(dataDir, "setup-done.txt");
        _heard = new HeardLog(Environment.GetCommandLineArgs().Contains("--no-log") ? null : Path.Combine(dataDir, "heard.jsonl"));
        _workspace = new Workspace(Fixture.Demo, _store, new FolderFileStore(_downloads = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads")));
        // The model for what the rules do not know: TELEKINESIS_VOICE_MODEL names one that Ollama has here. Without it, rules only.
        if (Environment.GetEnvironmentVariable("TELEKINESIS_VOICE_MODEL") is { Length: > 0 } name) { _model = ChatUnderstanding.Local(name); _ = _model.WarmAsync(_workspace, new CancellationTokenSource(TimeSpan.FromMinutes(2)).Token); }
        _list = new MovingList(MessageList, NewRow);
        _typing.Tick += (_, _) => { _typing.Stop(); FilterAsTyped(); };
        // A web page is no place for a key, and the rest of the setup is about this computer.
        if (OperatingSystem.IsBrowser()) SetupButton.Visibility = Visibility.Collapsed;
        if (OperatingSystem.IsBrowser())
        {
            // A page that opens puts the cursor in its first box, after our own start. Here people begin in the command box.
            void First(object s, RoutedEventArgs e) { SearchBox.GotFocus -= First; if (SearchBox.FocusState != FocusState.Pointer && _workspace.Log[^1] == _startup) DispatcherQueue.TryEnqueue(() => CommandBox.Focus(FocusState.Programmatic)); }
            SearchBox.GotFocus += First;
        }
        UseVoice((args.Contains("--no-azure") ? null : AzureVoice.FromConfiguration()) as IVoiceProvider ?? new LocalVoice());
        if (!args.Contains("--no-talk-keys"))
            _talkKeys = TalkKeys.Watch(g => DispatcherQueue.TryEnqueue(() => OnGesture(g)), k => DispatcherQueue.TryEnqueue(() => _setup?.Held(k)),
                (typed, released) => DispatcherQueue.TryEnqueue(() => { if (_typedTalkKeys.Count == 0) _ = Task.Run(() => StrayKeys.TakeBackAsync(typed, released)); })); // not typed here, so elsewhere
        PreviewKeyDown += OnPreviewKeyDown;
        PreviewKeyUp += (_, e) => _typedTalkKeys.Remove(e.Key);
        if (args.Contains("--theme=dark")) SetTheme(ElementTheme.Dark);
        if (args.Contains("--theme=light")) SetTheme(ElementTheme.Light);
        _reaction.Tick += (_, _) => { _reaction.Stop(); if (!_listening) Face(Assistant.Resting(_workspace)); };

        _workspace.Changed += o =>
        {
            if (!o.Refused) { var chosen = _workspace.SelectedEmail; DispatcherQueue.TryEnqueue(() => _xray?.Touch(_xray.Picture.For(o.Request, chosen))); }
            DispatcherQueue.TryEnqueue(Render);
        };
        Loaded += (_, _) =>
        {
            _workspace.Execute(new ActionRequest("openInbox"), Modality.Visual);
            _startup = _workspace.Log[^1];
            // After the list has drawn its rows: an empty list cannot take the focus.
            if (args.Contains("--hood")) DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, () => SwitchHood(true, null));
            if (args.Contains("--setup") || (!File.Exists(_setupDone) && !args.Contains("--no-setup") && !OperatingSystem.IsBrowser())) { DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, () => OpenSetup(0)); return; }
            DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, () =>
            {
                if (FocusManager.GetFocusedElement(XamlRoot!) is TextBox { Text.Length: > 0 }) return; // somebody types already
                (OperatingSystem.IsBrowser() ? CommandBox : MessageList.ContainerFromIndex(0) as Control)?.Focus(FocusState.Programmatic);
            });
        };
        Unloaded += (_, _) => { _talkKeys?.Dispose(); _eyes.Dispose(); _model?.Dispose(); };
    }

    // ---- The one way in -------------------------------------------------------------------------------------

    private Outcome Run(ActionRequest request, Modality source, bool speak = true)
    {
        var outcome = _workspace.Execute(request, source);
        if (speak) Say(outcome.Speech, Assistant.MoodFor(outcome));
        return outcome;
    }

    /// <summary>Several requests for one click, each through the boundary; the first refusal stops them.</summary>
    private void RunAll(IEnumerable<ActionRequest> requests, Modality source)
    {
        var last = _workspace.ExecuteAll(requests, source)[^1];
        Say(last.Speech, Assistant.MoodFor(last));
    }

    /// <summary>The list stays on screen in every view, but its actions belong to the inbox: go back there first.</summary>
    private IEnumerable<ActionRequest> FromInbox(params ActionRequest[] then) =>
        _workspace.View is "inbox" or "home" ? then : then.Prepend(new ActionRequest("back"));

    private void RunPhrase(string phrase, Modality source) => _ = RunPhraseAsync(phrase, source);

    /// <summary>The rules answer at once; only what they do not know goes to the model. Either way it is written down.</summary>
    private async Task RunPhraseAsync(string phrase, Modality source)
    {
        _thinking?.Cancel();
        _thinking = null;
        HeardText.Text = source switch { Modality.Typed => $"You typed: {phrase}", Modality.Voice => $"You said: {phrase}", _ => $"You chose: {phrase}" };
        HeardText.Visibility = Visibility.Visible;
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var screen = Briefing.Screen(_workspace);
        Meaning? meaning = null;
        long thought = 0;
        void Note(string result, string by, string did)
        {
            _heard.Add(new(DateTimeOffset.Now, phrase, source.ToString(), screen, result, by, did, SaidText.Text, clock.ElapsedMilliseconds));
            _hood?.Understood(by, meaning, _model?.Name ?? "", thought);
            _hood?.Done(did, result, _workspace.Pending is not null, SaidText.Text, _voice.CanSpeak && _speakAloud ? $"Text to speech: {_voice.Name}" : "Shown as text");
        }
        _hood?.Heard(phrase, source, _voice.Name);

        if (HeardPhrases.IsComplaint(phrase))
        {
            Say(_heard.LastWasWrong() ? "Sorry. I wrote that down so it can be fixed. Try saying it another way." : "Sorry. Try saying it another way.", AssistantMood.Sorry);
            return;
        }
        if (_companion is not null && WindowPhrases.Resolve(phrase) is var command and not WindowCommand.None)
        {
            if (command == WindowCommand.Quit)
            {
                Say("Goodbye.", AssistantMood.Happy);
                Note("done", "rules", "quit");
                await Task.Delay(2000); // long enough to hear it
                Companion.Quit();
                return;
            }
            if (command == WindowCommand.Hide) { _companion.HideMail(); Say("Mail is put away. I am still here."); }
            else if (command == WindowCommand.Bring) { _companion.BringMail(); Say("Here is your mail."); }
            else { _companion.ShowMail(); Say("Here is your mail."); }
            Note("done", "rules", command.ToString());
            return;
        }
        if (MascotPhrases.Resolve(phrase, Controls.Mascot.Current, _shelf.All()) is { } friend) { Become(friend); Note("done", "rules", $"mascot {friend.Name}"); return; }
        if (_workspace.Pending is null && SetupPhrases.Resolve(phrase) is { } page) { OpenSetup(page); Note("done", "rules", "setup"); return; }
        if (_workspace.Pending is null && ShowPhrases.Resolve(phrase) is { } first)
        {
            if (first.Length > 0)
            {
                var steps = PhraseResolver.Resolve(first, _workspace);
                if (!steps.Requests.Any(r => r.Action == "saveAttachment")) { Say(steps.Clarification ?? "Save what?", AssistantMood.Sorry); Note("lost", "rules", ""); return; }
                var done = _workspace.ExecuteAll(steps.Requests, source)[^1];
                if (done.Status != Status.Verified) { Say(done.Speech, Assistant.MoodFor(done)); Note("refused", "rules", first); return; }
            }
            await ShowFile();
            Note("done", "rules", first.Length > 0 ? $"{first}, show" : "show file");
            return;
        }
        if (_workspace.Pending is null && HoodPhrases.Resolve(phrase) is { } hood) { SwitchHood(hood.On, hood.App); _hood?.Heard(phrase, source, _voice.Name); Note("done", "rules", hood.On ? "open the hood" : "close the hood"); return; }
        if (XRayPhrases.Resolve(phrase) is { } look) { await SwitchXRay(look.On, look.App); Note("done", "rules", look.On ? $"xray {look.App}" : "xray off"); return; }

        var resolution = PhraseResolver.Resolve(phrase, _workspace);
        var by = resolution.Lost ? "nobody" : "rules";
        if (resolution.Lost && _workspace.Pending is not null) resolution = new(Array.Empty<ActionRequest>(), "Please say yes, or no.", Lost: true);
        else if ((resolution.Lost || resolution.Guess) && _workspace.Pending is null && _model is not null)
        {
            var mine = _thinking = new CancellationTokenSource(TimeSpan.FromSeconds(12));
            Face(AssistantMood.Thinking);
            try { meaning = await _model.ReadAsync(phrase, _workspace, mine.Token); } catch (OperationCanceledException) { }
            thought = clock.ElapsedMilliseconds;
            if (_thinking != mine) { Note("dropped", "nobody", ""); return; } // something else was said meanwhile
            _thinking = null;
            if (meaning is not null && _workspace.Pending is null)
            {
                by = _model.Name;
                if (meaning.Intent is "xray_on" or "xray_off") { await SwitchXRay(meaning.Intent == "xray_on", null); Note("done", by, meaning.Intent); return; }
                var better = Meanings.ToRequests(meaning, phrase, _workspace);
                if (better.Understood || !resolution.Guess) resolution = better;
                else by = "rules";
            }
        }
        if (!resolution.Understood)
        {
            Say(resolution.Clarification!, AssistantMood.Sorry);
            Note(resolution.Lost ? "lost" : "answered", by, "");
            return;
        }
        if (_companion is { MailShown: false }) _companion.ShowMail(); // the assistant brings out what it is working on
        var last = _workspace.ExecuteAll(resolution.Requests, source)[^1];
        Say(last.Speech, Assistant.MoodFor(last));
        Note(last.Refused ? "refused" : "done", by, string.Join(", ", resolution.Requests.Select(r => r.Argument is { Length: > 0 } a ? $"{r.Action}({a})" : r.Action)));
    }

    private void Become(MascotLook who)
    {
        Controls.Mascot.Current = who;
        try { File.WriteAllText(_mascotFile, who.Name); } catch (IOException) { } // it will be the first one next time
        Say(MascotPhrases.Greeting(who), AssistantMood.Happy);
    }

    /// <summary>Opens the file explorer on what was saved last, or on Downloads.</summary>
    private async Task ShowFile()
    {
        var path = _workspace.SavedFile?.Path is { } saved && File.Exists(saved) ? saved : _downloads;
        Say($"One moment. I am looking for {(path == _downloads ? "your downloads" : Path.GetFileName(path))}.", AssistantMood.Thinking);
        var problem = await Explorer.ShowAsync(path, ActualTheme == ElementTheme.Dark);
        if (problem is null) Say(path == _downloads ? "Here are your downloads." : $"Here it is: {Path.GetFileName(path)}, in {Path.GetFileName(_downloads)}.", AssistantMood.Happy);
        else Say(problem, AssistantMood.Sorry);
    }

    private Task SwitchXRay(bool on, string? app)
    {
        if (on) return OpenXRay(app);
        _xray?.Leave();
        Say("Back to the normal screen.");
        return Task.CompletedTask;
    }

    // ---- The X-ray ------------------------------------------------------------------------------------------

    private void OnXRay(object s, RoutedEventArgs e) => _ = ToggleXRay();

    private Task ToggleXRay()
    {
        if (_xray is null) return OpenXRay(null);
        _xray.Leave();
        return Task.CompletedTask;
    }

    /// <summary>Shows an application as its accessibility tree tells it. Null is the mail.</summary>
    private async Task OpenXRay(string? app)
    {
        if (_xrayOpening) return;
        _xrayOpening = true;
        var typing = OperatingSystem.IsBrowser() ? FocusManager.GetFocusedElement(XamlRoot!) as Control : null;
        try
        {
            if (app is null) _companion?.ShowMail();
            var picture = await _eyes.LookAsync(app ?? TelekinesisEyes.Self);
            if (picture is null) { Say(app is null ? "I cannot look: Telekinesis is not answering." : $"I cannot see {app}. Is it open?", AssistantMood.Sorry); return; }
            _xray?.Leave();
            var xray = new XRay(picture, app ?? TelekinesisEyes.Self, _eyes, () => _companion?.Hand, calm: !Motion.On, OperatingSystem.IsBrowser() ? Root : null);
            xray.Opened += () => _companion?.Raise(); // the assistant stands in front of what it shows
            xray.Closed += () => { if (_xray == xray) _xray = null; };
            _xray = xray;
            Say("This is what I see: names and places, no picture. A screen reader gets the same.");
            if (typing is not null) xray.Opened += () => DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, () => typing.Focus(FocusState.Programmatic));
        }
        finally { _xrayOpening = false; }
    }

    // ---- Under the hood -------------------------------------------------------------------------------------

    private Hood? _hood;

    private void OnHood(object s, RoutedEventArgs e) => SwitchHood(_hood is null, null);

    private void SwitchHood(bool on, string? app)
    {
        if (!on) { _hood?.Close(); Say("Closed. You do not need to know any of it."); return; }
        if (_hood is null)
        {
            _hood = new Hood(app ?? TelekinesisEyes.Self, _eyes, OperatingSystem.IsBrowser() ? Root : null);
            _hood.Closed += () => _hood = null;
            _companion?.Raise();
        }
        else _hood.App = app ?? TelekinesisEyes.Self;
        Say("This is how it works: your sentence on top, and the tree below.");
    }

    // ---- Speech --------------------------------------------------------------------------------------------

    /// <summary>The assistant steps out onto the desktop: one body, so the panel keeps the words and gives up the drawing.</summary>
    public void Attach(Companion companion)
    {
        _companion = companion;
        Mascot.Visibility = Visibility.Collapsed;
        companion.SetTheme(ActualTheme);
        companion.TalkRequested += ToggleListening;
        companion.XRayRequested += () => _ = ToggleXRay();
        companion.FriendRequested += () => RunPhrase("change your look", Modality.Visual);
        Reflect();
    }

    private void Reflect() => _companion?.Show(Mascot.Mood, Mascot.Speaking, HeardText.Text, _listening ? MicText.Text : SaidText.Text, _voice.CanListen);

    /// <summary>The mascot and its stage. The words beside it carry the same state for people who cannot see it.</summary>
    private void Face(AssistantMood mood)
    {
        Mascot.Mood = mood;
        VisualStateManager.GoToState(this, mood.ToString(), false);
        _reaction.Stop();
        if (mood is AssistantMood.Happy or AssistantMood.Sorry or AssistantMood.Asking) _reaction.Start();
        Reflect();
    }

    private void Say(string text, AssistantMood mood = AssistantMood.Idle)
    {
        Announce(!_speakAloud);
        SaidText.Text = text;
        if (_listening) return; // the person is talking: write it, never talk over them
        Face(mood);
        StopSpeaking();
        if (!_speakAloud || string.IsNullOrWhiteSpace(text)) return;
        var cts = _speaking = new CancellationTokenSource();
        _speech = SpeakAfter(_speech, text, cts);
    }

    /// <summary>
    /// One voice for one answer: what this app says aloud is not given to a screen reader to say as well. With spoken
    /// answers off, or when speech fails, the screen reader says it. The text can always be read in its place.
    /// </summary>
    private void Announce(bool byScreenReader)
    {
        AutomationProperties.SetLiveSetting(SaidText, byScreenReader ? AutomationLiveSetting.Polite : AutomationLiveSetting.Off);
        _setup?.Announce(byScreenReader);
    }

    private void StopSpeaking()
    {
        _speaking?.Cancel();
        _speaking = null;
        if (!Mascot.Speaking) return;
        Mascot.Speaking = false;
        Reflect();
    }

    /// <summary>One voice at a time: the previous answer has really stopped before the next one starts.</summary>
    private async Task SpeakAfter(Task previous, string text, CancellationTokenSource cts)
    {
        try { await previous; } catch (Exception e) { Console.Error.WriteLine($"speech: {e}"); } // one that failed must not silence the rest
        if (cts.IsCancellationRequested) return;
        Mascot.Speaking = true;
        Reflect();
        try { await _voice.SpeakAsync(text, cts.Token); if (_voice.CanSpeak && !cts.IsCancellationRequested) _workspace.WasHeard(text); }
        catch (OperationCanceledException) { }
        catch (Exception e) { Console.Error.WriteLine($"speech: {e.Message}"); if (_speaking == cts) { Announce(true); SaidText.Text = $"{text}  (speech failed: {e.Message})"; } }
        if (_speaking == cts) StopSpeaking();
    }

    private async void ToggleListening()
    {
        if (!_voice.CanListen) { _byKeys = false; Say("No speech service is configured. Type a command instead."); CommandBox.Focus(FocusState.Programmatic); return; }
        if (_recognising || _opening) return;
        if (!_listening)
        {
            // Never record our own voice: wait until the answer has stopped and the room is quiet, then open the microphone.
            _opening = true;
            try
            {
                var talking = !_speech.IsCompleted;
                StopSpeaking();
                await _speech;
                if (talking) await Task.Delay(250);
                if (_byKeys && !_keysHeld) { _byKeys = false; return; } // let go before it opened
                _voice.StartListening();
                SetMic(true);
            }
            catch (Exception e) { Say($"The microphone did not start: {e.Message}", AssistantMood.Sorry); }
            finally { _opening = false; }
            return;
        }
        _recognising = true;
        SetMic(false, "Recognising…");
        string? text = null, problem = null;
        try { text = await _voice.StopListeningAsync(CancellationToken.None); }
        catch (Exception e) { problem = e.Message; }
        _recognising = false;
        SetMic(false);
        if (_setup is { TakesWords: true } trying)
        {
            if (!string.IsNullOrWhiteSpace(text)) { trying.Understood(text); Say($"I heard: {text}", AssistantMood.Happy); return; }
            trying.NotUnderstood(problem ?? "I heard no words. Is the right microphone chosen in your sound settings?");
        }
        if (problem is not null) Say($"Speech recognition failed: {problem}", AssistantMood.Sorry);
        else if (string.IsNullOrWhiteSpace(text))
            Say(_check.State == MicrophoneState.Hearing ? "I heard you, but could not make out the words. Please try again."
                : "I heard no voice. Hold F and J, speak after the high tone, then let go.", AssistantMood.Sorry);
        else RunPhrase(text, Modality.Voice);
    }

    private void SetMic(bool on, string? label = null)
    {
        _listening = on;
        MicDot.Opacity = on ? 1 : 0.45;
        if (on) _check = new MicrophoneCheck();
        MicText.Text = label ?? (on ? MicWords(MicrophoneState.Checking) : "Microphone off");
        Meter.Clear();
        Meter.Visibility = Shown(on);
        TalkButton.Content = on && !_byKeys ? "Stop listening" : on ? "Listening" : "Hold F + J to talk";
        Face(on ? AssistantMood.Checking : label is null ? AssistantMood.Idle : AssistantMood.Thinking);
        if (!on && label is null) Play(false); // the high tone comes when it is ready
    }

    /// <summary>
    /// The audible listening tone: a high beep when it is ready, a low one off (issue #4: audible and visible). A tone and
    /// not words: a screen reader that says "speak now" would talk into the open microphone.
    /// </summary>
    private static void Play(bool on)
    {
        if (!OperatingSystem.IsLinux()) return;
        try { System.Diagnostics.Process.Start("sh", $"-c \"command -v speaker-test >/dev/null && timeout 0.15 speaker-test -q -t sine -f {(on ? 880 : 440)} -l 1 >/dev/null 2>&1\""); } catch { }
    }

    // ---- Drawing from state --------------------------------------------------------------------------------

    private void Render()
    {
        _rendering = true;
        var w = _workspace;
        var view = w.View is "home" ? "inbox" : w.View;
        ViewTitle.Text = SemanticModel.Views[w.View].Label;
        var open = view == "message";
        var preview = view == "inbox" && w.SelectedEmail is not null;
        _onScreen.Show(MessagePanel, open || preview);
        _onScreen.Show(FileCard, (open || preview) && w.SelectedEmail?.File is not null);
        _onScreen.Show(MessageActions, open);
        _onScreen.Show(OpenButton, preview);
        _onScreen.Show(EmptyPanel, view == "inbox" && !preview);
        _onScreen.Show(ComposePanel, view == "compose");
        CountText.Text = (w.VisibleEmails.Count == 1 ? "1 message" : $"{w.VisibleEmails.Count} messages") + (w.Filter.Length > 0 ? $" matching “{w.Filter}”" : "");

        _onScreen.Show(ShowAllButton, w.Filter.Length > 0);
        if (!SearchBox.Text.Trim().Equals(w.Filter, StringComparison.OrdinalIgnoreCase)) SearchBox.Text = w.Filter;
        DrawList(w);
        if ((open || preview) && w.SelectedEmail is { } m)
        {
            MessageFrom.Text = $"From {m.Sender}";
            MessageInitial.Text = MessageRow.InitialOf(m.Sender);
            MessageAvatar.Background = MessageRow.TintOf(m.Sender);
            MessageSubject.Text = m.Subject;
            MessageBody.Text = m.Body;
            if (m.File is { } file)
            {
                var saved = w.SavedFile is { } s && s.Message == m.Id ? s.Path : null;
                FileName.Text = file.Name;
                FileFacts.Text = saved is null ? $"{Math.Max(1, (file.Bytes().Length + 500) / 1000)} KB" : $"Saved in {Path.GetFileName(Path.GetDirectoryName(saved))}";
                _onScreen.Show(SaveFileButton, open && saved is null);
                _onScreen.Show(ShowFileButton, open && saved is not null);
            }
            if (_shown.Length > 0 && _shown != m.Id) Motion.Arrive(MessagePanel);
            _shown = m.Id;
        }
        if (view == "compose" && w.Draft is { } d)
        {
            ComposeTitle.Text = d.InReplyTo is null ? "New message" : $"Reply to {w.SelectedEmail?.Sender ?? d.Recipient}";
            if (ToBox.Text != d.Recipient) ToBox.Text = d.Recipient;
            if (BodyBox.Text != d.Body) BodyBox.Text = d.Body;
        }
        _onScreen.Show(ComposeActions, w.Pending is null);
        _onScreen.Show(ConfirmStrip, w.Pending is not null);
        if (w.Pending is { } p) ConfirmText.Text = $"Send to {p.Recipient}: “{p.Body}”? This sample only records it; nothing leaves the machine.";

        var box = JsonMailStore.Read(_store.Path); // read back from disk, not from memory
        MailboxText.Text = $"Saved on disk: {Count(box.Drafts.Count, "draft")}, {box.Sent.Count} sent";
        LastDraftText.Text = box.Drafts.Count > 0 ? $"Last draft to {box.Drafts[^1].Recipient}: “{box.Drafts[^1].Body}”" : "No drafts yet.";

        LogList.ItemsSource = w.Log.Where(l => l != _startup).TakeLast(6).Reverse().Select(ActivityRow.From).ToList();
        DrawSuggestions(w);
        _rendering = false;
    }

    private static Visibility Shown(bool on) => on ? Visibility.Visible : Visibility.Collapsed;
    private static string Count(int n, string noun) => n == 1 ? $"1 {noun}" : $"{n} {noun}s";

    /// <summary>Rows stay the same objects while their message is shown, so the keyboard focus stays on the row it was on.</summary>
    private void DrawList(Workspace w)
    {
        if (w.SelectedEmail is { } mail && _list.Row(mail.Id) is { Content: MessageRow { Unread: true } } row && !w.IsUnread(mail)) Fill(row, mail);
        _list.Show(w.VisibleEmails.Select(e => e.Id).ToList());
        var chosen = _list.Row(w.Selected);
        if (MessageList.SelectedItem == chosen) return;
        MessageList.SelectedItem = chosen;
        if (chosen is not null) MessageList.ScrollIntoView(chosen);
    }

    private ListViewItem NewRow(string id)
    {
        var e = _workspace.Inbox.First(m => m.Id == id);
        var item = new MessageItem { Tag = e.Id, ContentTemplate = (DataTemplate)Resources["MessageRow"], HorizontalContentAlignment = HorizontalAlignment.Stretch, Padding = new Thickness(0), CornerRadius = new CornerRadius(14) };
        Fill(item, e);
        AutomationProperties.SetAutomationId(item, $"message-{e.Id}");
        return item;
    }

    /// <summary>The dot of a new message is for the eyes; the name says the same to everyone else.</summary>
    private void Fill(ListViewItem row, Email e)
    {
        var unread = _workspace.IsUnread(e);
        row.Content = MessageRow.From(e, unread);
        AutomationProperties.SetName(row, $"From {e.Sender}: {e.Subject}{(unread ? ", unread" : "")}");
    }

    /// <summary>Phrases to try here. A click runs the phrase itself, so the button teaches what to say.</summary>
    private void DrawSuggestions(Workspace w)
    {
        var phrases = Assistant.Suggestions(w);
        var key = string.Join("|", phrases);
        if (key == _suggested) return;
        _suggested = key;
        Suggestions.Children.Clear();
        foreach (var phrase in phrases)
        {
            var b = new Button { Content = $"“{phrase}”", Style = (Style)Application.Current.Resources["OutlinedButtonStyle"], HorizontalAlignment = HorizontalAlignment.Left };
            AutomationProperties.SetName(b, phrase);
            b.Click += (_, _) => RunPhrase(phrase, Modality.Visual);
            Suggestions.Children.Add(b);
            Motion.Arrive(b, fromX: 16, fromY: 0, delay: 60 * Suggestions.Children.Count);
        }
    }

    private void OnTheme(object s, RoutedEventArgs e) => SetTheme(ActualTheme == ElementTheme.Dark ? ElementTheme.Light : ElementTheme.Dark);

    private void SetTheme(ElementTheme theme)
    {
        RequestedTheme = theme;
        _companion?.SetTheme(theme);
        ThemeIcon.Glyph = theme == ElementTheme.Dark ? "\uE706" : "\uE708"; // the theme a click switches to
    }

    // ---- Visual controls: each is one request ----------------------------------------------------------------

    private void OnTalk(object s, RoutedEventArgs e) => ToggleListening();
    private void OnTalkShortcut(KeyboardAccelerator s, KeyboardAcceleratorInvokedEventArgs e) { e.Handled = true; ToggleListening(); }
    private void OnEscape(KeyboardAccelerator s, KeyboardAcceleratorInvokedEventArgs e)
    {
        if (_listening) { CancelListening(); e.Handled = true; }
        else if (_speaking is not null) { StopSpeaking(); e.Handled = true; }
    }

    /// <summary>The meter, and in words what the microphone really gives. The words change only when the state does.</summary>
    private void Hear(double loudness, TimeSpan open)
    {
        if (!_listening) return;
        var before = _check.State;
        var state = _check.Add(loudness, open);
        Meter.Add(_check.Level);
        Mascot.SetLevel(_check.Level);
        _companion?.SetLevel(_check.Level);
        if (_setup is { TakesWords: true }) _setup.Level(_check.Level, MicWords(_check.State));
        if (state == before) return;
        if (before == MicrophoneState.Checking) Play(true);
        MicText.Text = MicWords(state);
        Face(state is MicrophoneState.Ready or MicrophoneState.Hearing ? AssistantMood.Listening : AssistantMood.Checking);
    }

    private string MicWords(MicrophoneState state) => state switch
    {
        MicrophoneState.Checking => "Checking the microphone…",
        MicrophoneState.Hearing => _byKeys ? "I can hear you. Let go when you are done" : "I can hear you. Escape cancels",
        MicrophoneState.Silent => "I can't hear a voice. Come closer?",
        _ => "Ready. Speak now",
    };

    /// <summary>The three physical keys. Yes answers a question and does nothing else; No never deletes anything.</summary>
    private void OnGesture(KeyGesture gesture)
    {
        KeepTalkKeysOut();
        _keysHeld = gesture == KeyGesture.TalkStart;
        // In the setup the keys are only tried out; talking works on the page that listens.
        if (_setup is { TakesKeys: true }) { _setup.Tried(gesture); return; }
        if (_setup is not null && (!_setup.TakesWords || gesture is not (KeyGesture.TalkStart or KeyGesture.TalkStop))) { if (_listening) CancelListening(); else StopSpeaking(); return; }
        switch (gesture)
        {
            case KeyGesture.TalkStart:
                if (!_listening && !_recognising) { _byKeys = true; ToggleListening(); }
                break;
            case KeyGesture.TalkStop:
                if (_listening && _byKeys) { ToggleListening(); _byKeys = false; }
                break;
            case KeyGesture.TalkCancel: CancelListening(); break;
            case KeyGesture.Yes:
                if (_workspace.Pending is null) Say("I have not asked you anything. Hold F and J to talk.");
                else Run(new ActionRequest("confirm"), Modality.Keys);
                break;
            case KeyGesture.No:
                if (_listening) CancelListening();
                else if (_speaking is not null) StopSpeaking(); // first press: be quiet
                else if (_workspace.Pending is not null) { Run(new ActionRequest("back"), Modality.Keys, speak: false); Say("Not sent. Your text is still here. Say save as draft, or tell me what to change."); }
                else Run(new ActionRequest("back"), Modality.Keys);
                break;
            case KeyGesture.Where:
                CancelListening(aloud: false); // Space came down while talking: the question counts, not the half sentence
                var where = Run(new ActionRequest("where"), Modality.Keys, speak: false).Speech;
                Say($"{where} {Run(new ActionRequest("help"), Modality.Keys, speak: false).Speech}");
                break;
        }
    }

    private void CancelListening(bool aloud = true)
    {
        _keysHeld = false;
        if (!_listening) return;
        _voice.CancelListening();
        SetMic(false);
        _byKeys = false;
        if (aloud) Say("Stopped listening.");
    }

    /// <summary>The talk keys are letters too. Remember the text box as it was before them.</summary>
    private void OnPreviewKeyDown(object s, KeyRoutedEventArgs e)
    {
        if (e.Key is not (VirtualKey.F or VirtualKey.J or VirtualKey.Space)) return;
        if (_typedTalkKeys.Count == 0)
            _beforeTalk = FocusManager.GetFocusedElement(XamlRoot!) is TextBox box ? (box, box.Text, box.SelectionStart) : null;
        _typedTalkKeys.Add(e.Key);
    }

    private void KeepTalkKeysOut()
    {
        _typedTalkKeys.Clear();
        if (_beforeTalk is not { } b) return;
        _beforeTalk = null;
        if (b.Box.Text == b.Text) return;
        b.Box.Text = b.Text;
        b.Box.SelectionStart = b.Caret;
    }

    private void OnSpeakToggle(object s, RoutedEventArgs e) => SetSpeaking(!_speakAloud);

    private void SetSpeaking(bool on)
    {
        _speakAloud = on;
        if (!on) StopSpeaking();
        SpeakIcon.Glyph = on ? "\uE767" : "\uE74F";
        ReadButton.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
        AutomationProperties.SetName(SpeakButton, on ? "Spoken answers on. Turn off" : "Spoken answers off. Turn on");
    }

    private void OnCommandKey(object s, KeyRoutedEventArgs e)
    {
        if (e.Key != VirtualKey.Enter) return;
        e.Handled = true;
        RunCommand();
    }

    private void OnRunCommand(object s, RoutedEventArgs e) => RunCommand();

    private void RunCommand()
    {
        if (string.IsNullOrWhiteSpace(CommandBox.Text)) return;
        var text = CommandBox.Text;
        CommandBox.Text = "";
        RunPhrase(text, Modality.Typed); // typed fallback: the same phrases as speech, logged as typed
    }

    private void OnSearchKey(object s, KeyRoutedEventArgs e)
    {
        if (e.Key != VirtualKey.Enter) return;
        e.Handled = true;
        // An empty search shows everything again: leaving and reopening the inbox is how the model clears a filter.
        if (string.IsNullOrWhiteSpace(SearchBox.Text)) RunAll(FromInbox(new("back"), new("openInbox")), Modality.Visual);
        else RunAll(FromInbox(new ActionRequest("search", SearchBox.Text)), Modality.Visual);
    }

    /// <summary>The list narrows while the person types; a pause of a moment counts as one search.</summary>
    private void OnSearchTyped(object s, TextChangedEventArgs e)
    {
        _typing.Stop();
        if (!_rendering && _workspace.View == "inbox" && !SearchBox.Text.Trim().Equals(_workspace.Filter, StringComparison.OrdinalIgnoreCase)) _typing.Start();
    }

    private void FilterAsTyped()
    {
        var text = SearchBox.Text.Trim();
        if (_workspace.View != "inbox" || text.Equals(_workspace.Filter, StringComparison.OrdinalIgnoreCase)) return;
        if (text.Length > 0) Run(new ActionRequest("search", text), Modality.Visual, speak: false);
        else _workspace.ExecuteAll(new ActionRequest[] { new("back"), new("openInbox") }, Modality.Visual);
    }

    private void OnShowAll(object s, RoutedEventArgs e) => RunAll(FromInbox(new("back"), new("openInbox")), Modality.Visual);

    private void OnMessageSelected(object s, SelectionChangedEventArgs e)
    {
        if (_rendering || MessageList.SelectedItem is not ListViewItem { Tag: string id } || id == _workspace.Selected) return;
        if (_workspace.View is "inbox" or "home") { Run(new ActionRequest("select", id), Modality.Visual, speak: false); return; }
        // From an open message: back, then the one clicked. An unsaved draft refuses, and the list shows the old row again.
        RunAll(FromInbox(new("select", id), new("open")), Modality.Visual);
    }

    private void OnListKey(object s, KeyRoutedEventArgs e)
    {
        if (e.Key == VirtualKey.Enter) { e.Handled = true; OpenSelected(); }
    }

    private void OpenSelected() { if (_workspace.View == "inbox") Run(new ActionRequest("open"), Modality.Visual); }
    private void OnMessageOpen(object s, DoubleTappedRoutedEventArgs e) => OpenSelected();
    private void OnOpen(object s, RoutedEventArgs e) => OpenSelected();
    private void OnCompose(object s, RoutedEventArgs e) => RunAll(FromInbox(new ActionRequest("compose")), Modality.Visual);
    private void OnReply(object s, RoutedEventArgs e) { Run(new ActionRequest("reply"), Modality.Visual); BodyBox.Focus(FocusState.Programmatic); }
    private void OnRead(object s, RoutedEventArgs e) => Run(new ActionRequest("read"), Modality.Visual);
    private void OnSaveFile(object s, RoutedEventArgs e) => Run(new ActionRequest("saveAttachment"), Modality.Visual);
    private void OnShowFile(object s, RoutedEventArgs e) => _ = ShowFile();
    private void OnArchive(object s, RoutedEventArgs e) => Run(new ActionRequest("archive"), Modality.Visual);
    private void OnBack(object s, RoutedEventArgs e) => Run(new ActionRequest("back"), Modality.Visual);
    private void OnCancel(object s, RoutedEventArgs e) => Run(new ActionRequest("cancel"), Modality.Visual);
    private void OnConfirm(object s, RoutedEventArgs e) => Run(new ActionRequest("confirm"), Modality.Visual);

    private void OnRecipientCommit(object s, RoutedEventArgs e) => Commit("setRecipient", ToBox.Text, _workspace.Draft?.Recipient);
    private void OnBodyCommit(object s, RoutedEventArgs e) => Commit("setBody", BodyBox.Text, _workspace.Draft?.Body);

    private void Commit(string action, string text, string? current)
    {
        if (_rendering || _workspace.View != "compose" || text == current || text.Length == 0) return;
        Run(new ActionRequest(action, text), Modality.Visual, speak: false);
    }

    private void OnSaveDraft(object s, RoutedEventArgs e) { CommitBoth(); Run(new ActionRequest("saveDraft"), Modality.Visual); }
    private void OnSend(object s, RoutedEventArgs e) { CommitBoth(); Run(new ActionRequest("requestSend"), Modality.Visual); }

    private void CommitBoth()
    {
        Commit("setRecipient", ToBox.Text, _workspace.Draft?.Recipient);
        Commit("setBody", BodyBox.Text, _workspace.Draft?.Body);
    }
}
