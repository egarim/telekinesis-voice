using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using TelekinesisVoice.Agent;
using TelekinesisVoice.Core;
using TelekinesisVoice.Voice;
using Windows.System;

namespace TelekinesisVoice;

/// <summary>
/// The Mail demo's one screen. It draws from <see cref="Workspace"/> state and sends every click, phrase and agent
/// request through <see cref="Workspace.Execute"/>, so the three ways to interact cannot drift apart.
/// </summary>
public sealed partial class MainPage : Page
{
    private readonly Workspace _workspace;
    private readonly JsonMailStore _store;
    private readonly IVoiceProvider _voice;
    private readonly AgentEndpoint? _agent;
    private CancellationTokenSource? _speaking;
    private readonly DispatcherTimer _reaction = new() { Interval = TimeSpan.FromSeconds(4) };
    private readonly TalkKeys? _talkKeys;
    private Companion? _companion;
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
        var args = Environment.GetCommandLineArgs();
        var dataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "telekinesis-voice");
        var mailbox = Path.Combine(dataDir, "mailbox.json");
        // A fresh mailbox for a repeatable run from a blank start (issue #10); the previous one is kept beside it.
        if (args.Contains("--fresh-mailbox") && File.Exists(mailbox)) File.Move(mailbox, mailbox + $".{DateTime.UtcNow:yyyyMMddHHmmss}.bak");
        _store = new JsonMailStore(mailbox);
        _workspace = new Workspace(store: _store);
        _voice = (args.Contains("--no-azure") ? null : AzureVoice.FromConfiguration()) as IVoiceProvider ?? new LocalVoice();
        ProviderText.Text = $"Voice: {_voice.Name}. Sample mail: no message leaves this computer.{(_voice.CanListen ? " Your voice goes to that service only while you talk." : "")}";
        if (!_voice.CanListen) { TalkButton.Visibility = Visibility.Collapsed; MicText.Text = "No microphone: type a command"; }
        _voice.Heard += (loudness, open) => DispatcherQueue.TryEnqueue(() => Hear(loudness, open));
        SetSpeaking(_voice.CanSpeak && !args.Contains("--quiet"));
        SpeakButton.Visibility = Shown(_voice.CanSpeak);
        if (!args.Contains("--no-talk-keys"))
            _talkKeys = TalkKeys.Watch(g => DispatcherQueue.TryEnqueue(() => OnGesture(g)));
        PreviewKeyDown += OnPreviewKeyDown;
        PreviewKeyUp += (_, e) => _typedTalkKeys.Remove(e.Key);
        if (args.Contains("--theme=dark")) SetTheme(ElementTheme.Dark);
        if (args.Contains("--theme=light")) SetTheme(ElementTheme.Light);
        _reaction.Tick += (_, _) => { _reaction.Stop(); if (!_listening) Face(Assistant.Resting(_workspace)); };

        _workspace.Changed += _ => DispatcherQueue.TryEnqueue(Render);
        if (!args.Contains("--no-agent"))
        {
            _agent = new AgentEndpoint(47652, ExecuteFromAgent, StateFromAgent);
            _agent.Start();
        }
        Loaded += (_, _) =>
        {
            _workspace.Execute(new ActionRequest("openInbox"), Modality.Visual);
            _startup = _workspace.Log[^1];
            // After the list has drawn its rows: an empty list cannot take the focus.
            DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, () => (MessageList.ContainerFromIndex(0) as Control)?.Focus(FocusState.Programmatic));
        };
        Unloaded += (_, _) => { _agent?.Dispose(); _talkKeys?.Dispose(); };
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

    private void RunPhrase(string phrase, Modality source)
    {
        HeardText.Text = source switch { Modality.Typed => $"You typed: {phrase}", Modality.Voice => $"You said: {phrase}", _ => $"You chose: {phrase}" };
        HeardText.Visibility = Visibility.Visible;
        if (_companion is not null && WindowPhrases.Resolve(phrase) is var command and not WindowCommand.None)
        {
            if (command == WindowCommand.Hide) { _companion.HideMail(); Say("Mail is put away. I am still here."); }
            else if (command == WindowCommand.Bring) { _companion.BringMail(); Say("Here is your mail."); }
            else { _companion.ShowMail(); Say("Here is your mail."); }
            return;
        }
        var resolution = PhraseResolver.Resolve(phrase, _workspace);
        if (!resolution.Understood) { Say(resolution.Clarification!, AssistantMood.Sorry); return; }
        if (_companion is { MailShown: false }) _companion.ShowMail(); // the assistant brings out what it is working on
        RunAll(resolution.Requests, source);
    }

    private Task<(Outcome, object)> ExecuteFromAgent(ActionRequest request)
    {
        var done = new TaskCompletionSource<(Outcome, object)>();
        DispatcherQueue.TryEnqueue(() =>
        {
            try { var o = Run(request, Modality.Agent); done.SetResult((o, Snapshot())); }
            catch (Exception e) { done.SetException(e); }
        });
        return done.Task;
    }

    private Task<object> StateFromAgent()
    {
        var done = new TaskCompletionSource<object>();
        DispatcherQueue.TryEnqueue(() => done.SetResult(Snapshot()));
        return done.Task;
    }

    /// <summary>What an agent sees: the semantic context, not pixels. The mailbox counts are read from the file.</summary>
    private object Snapshot()
    {
        var box = JsonMailStore.Read(_store.Path);
        return new
        {
            view = _workspace.View, selected = _workspace.Selected, stateVersion = _workspace.StateVersion,
            available = _workspace.AvailableActions,
            messages = _workspace.View == "inbox" ? _workspace.VisibleEmails.Select(e => new { e.Id, e.Sender, e.Subject }) : null,
            draft = _workspace.Draft, pending = _workspace.Pending is not null,
            mailboxOnDisk = new { drafts = box.Drafts.Count, sent = box.Sent.Count },
        };
    }

    // ---- Speech --------------------------------------------------------------------------------------------

    /// <summary>The assistant steps out onto the desktop: one body, so the panel keeps the words and gives up the drawing.</summary>
    public void Attach(Companion companion)
    {
        _companion = companion;
        Mascot.Visibility = Visibility.Collapsed;
        companion.SetTheme(ActualTheme);
        companion.TalkRequested += ToggleListening;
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
        SaidText.Text = text;
        if (_listening) return; // the person is talking: write it, never talk over them
        Face(mood);
        StopSpeaking();
        if (!_speakAloud || string.IsNullOrWhiteSpace(text)) return;
        var cts = _speaking = new CancellationTokenSource();
        _speech = SpeakAfter(_speech, text, cts);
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
        await previous;
        if (cts.IsCancellationRequested) return;
        Mascot.Speaking = true;
        Reflect();
        try { await _voice.SpeakAsync(text, cts.Token); }
        catch (OperationCanceledException) { }
        catch (Exception e) { if (_speaking == cts) SaidText.Text = $"{text}  (speech failed: {e.Message})"; }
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
        if (problem is not null) Say($"Speech recognition failed: {problem}", AssistantMood.Sorry);
        else if (string.IsNullOrWhiteSpace(text))
            Say(_check.State == MicrophoneState.Hearing ? "I heard you, but could not make out the words. Please try again."
                : "I heard no voice. Hold F and J, speak when I say I am ready, then let go.", AssistantMood.Sorry);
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
        if (on) Play(true);
        else if (label is null) Play(false);
    }

    /// <summary>The audible listening tone: a high beep on, a low one off (issue #4: audible and visible).</summary>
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
        MessagePanel.Visibility = Shown(open || preview);
        MessageActions.Visibility = Shown(open);
        OpenButton.Visibility = Shown(preview);
        EmptyPanel.Visibility = Shown(view == "inbox" && !preview);
        ComposePanel.Visibility = Shown(view == "compose");
        CountText.Text = (w.VisibleEmails.Count == 1 ? "1 message" : $"{w.VisibleEmails.Count} messages") + (w.Filter.Length > 0 ? $" matching “{w.Filter}”" : "");

        if (SearchBox.Text != w.Filter) SearchBox.Text = w.Filter;
        DrawList(w);
        if ((open || preview) && w.SelectedEmail is { } m)
        {
            MessageFrom.Text = $"From {m.Sender}";
            MessageInitial.Text = MessageRow.InitialOf(m.Sender);
            MessageAvatar.Background = MessageRow.TintOf(m.Sender);
            MessageSubject.Text = m.Subject;
            MessageBody.Text = m.Body;
        }
        if (view == "compose" && w.Draft is { } d)
        {
            ComposeTitle.Text = d.InReplyTo is null ? "New message" : $"Reply to {w.SelectedEmail?.Sender ?? d.Recipient}";
            if (ToBox.Text != d.Recipient) ToBox.Text = d.Recipient;
            if (BodyBox.Text != d.Body) BodyBox.Text = d.Body;
        }
        ComposeActions.Visibility = Shown(w.Pending is null);
        ConfirmStrip.Visibility = w.Pending is null ? Visibility.Collapsed : Visibility.Visible;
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

    /// <summary>Rebuilds the list only when its messages changed, so the keyboard focus stays on the row it was on.</summary>
    private void DrawList(Workspace w)
    {
        var emails = w.VisibleEmails;
        if (!emails.Select(e => e.Id).SequenceEqual(MessageList.Items.OfType<ListViewItem>().Select(i => (string)i.Tag)))
        {
            MessageList.Items.Clear();
            foreach (var e in emails)
            {
                var item = new ListViewItem { Tag = e.Id, Content = MessageRow.From(e), ContentTemplate = (DataTemplate)Resources["MessageRow"], HorizontalContentAlignment = HorizontalAlignment.Stretch, Padding = new Thickness(0), CornerRadius = new CornerRadius(14) };
                AutomationProperties.SetName(item, $"From {e.Sender}: {e.Subject}");
                AutomationProperties.SetAutomationId(item, $"message-{e.Id}");
                MessageList.Items.Add(item);
            }
        }
        MessageList.SelectedItem = MessageList.Items.OfType<ListViewItem>().FirstOrDefault(i => (string)i.Tag == w.Selected);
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
        if (state == before) return;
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
                var where = Run(new ActionRequest("where"), Modality.Keys, speak: false).Speech;
                Say($"{where} {Run(new ActionRequest("help"), Modality.Keys, speak: false).Speech}");
                break;
        }
    }

    private void CancelListening()
    {
        _keysHeld = false;
        if (!_listening) return;
        _voice.CancelListening();
        SetMic(false);
        _byKeys = false;
        Say("Stopped listening.");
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
        if (_beforeTalk is not { } b || b.Box.Text == b.Text) return;
        b.Box.Text = b.Text;
        b.Box.SelectionStart = b.Caret;
        _typedTalkKeys.Clear(); // the grab took the key-up events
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
        if (e.Key != VirtualKey.Enter || string.IsNullOrWhiteSpace(CommandBox.Text)) return;
        e.Handled = true;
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
