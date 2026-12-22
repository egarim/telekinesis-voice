using Microsoft.UI;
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
    private bool _listening, _rendering;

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
        ProviderText.Text = $"Voice: {_voice.Name}. Mailbox: {mailbox}";
        TalkButton.IsEnabled = _voice.CanListen;
        if (!_voice.CanListen) TalkButton.Content = "Talk (no speech service configured)";

        _workspace.Changed += _ => DispatcherQueue.TryEnqueue(Render);
        if (!args.Contains("--no-agent"))
        {
            _agent = new AgentEndpoint(47652, ExecuteFromAgent, StateFromAgent);
            _agent.Start();
        }
        Loaded += (_, _) =>
        {
            _workspace.Execute(new ActionRequest("openInbox"), Modality.Visual);
            MessageList.Focus(FocusState.Programmatic);
        };
        Unloaded += (_, _) => _agent?.Dispose();
    }

    // ---- The one way in -------------------------------------------------------------------------------------

    private Outcome Run(ActionRequest request, Modality source, bool speak = true)
    {
        var outcome = _workspace.Execute(request, source);
        if (speak) Say(outcome.Speech);
        return outcome;
    }

    private void RunPhrase(string phrase, Modality source)
    {
        HeardText.Text = source == Modality.Typed ? $"(typed) {phrase}" : phrase;
        var resolution = PhraseResolver.Resolve(phrase, _workspace);
        if (!resolution.Understood) { Say(resolution.Clarification!); return; }
        var outcomes = _workspace.ExecuteAll(resolution.Requests, source);
        Say(outcomes[^1].Speech);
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

    private void Say(string text)
    {
        SaidText.Text = text;
        _speaking?.Cancel();
        if (string.IsNullOrWhiteSpace(text)) return;
        var cts = _speaking = new CancellationTokenSource();
        _ = Task.Run(async () =>
        {
            try { await _voice.SpeakAsync(text, cts.Token); }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                DispatcherQueue.TryEnqueue(() => SaidText.Text = $"{text}  (speech failed: {e.Message})");
            }
        });
    }

    private async void ToggleListening()
    {
        if (!_voice.CanListen) { Say("No speech service is configured. Type a command instead."); CommandBox.Focus(FocusState.Programmatic); return; }
        if (!_listening)
        {
            _speaking?.Cancel(); // never record our own voice
            _voice.StartListening();
            SetMic(true);
            return;
        }
        SetMic(false, "Recognising…");
        try
        {
            var text = await _voice.StopListeningAsync(CancellationToken.None);
            SetMic(false);
            if (string.IsNullOrWhiteSpace(text)) Say("I did not catch that. Press Control Space and try again.");
            else RunPhrase(text, Modality.Voice);
        }
        catch (Exception e) { SetMic(false); Say($"Speech recognition failed: {e.Message}"); }
    }

    private void SetMic(bool on, string? label = null)
    {
        _listening = on;
        MicDot.Fill = new SolidColorBrush(on ? Colors.Red : Colors.Gray);
        MicText.Text = label ?? (on ? "Listening… press Ctrl+Space to stop, Escape to cancel" : "Microphone off");
        TalkButton.Content = on ? "Stop listening  (Ctrl+Space)" : "Talk  (Ctrl+Space)";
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
        InboxPanel.Visibility = view == "inbox" ? Visibility.Visible : Visibility.Collapsed;
        MessagePanel.Visibility = view == "message" ? Visibility.Visible : Visibility.Collapsed;
        ComposePanel.Visibility = view == "compose" ? Visibility.Visible : Visibility.Collapsed;

        if (view == "inbox")
        {
            if (SearchBox.Text != w.Filter) SearchBox.Text = w.Filter;
            MessageList.Items.Clear();
            foreach (var e in w.VisibleEmails)
            {
                var item = new ListViewItem
                {
                    Tag = e.Id,
                    Content = new StackPanel { Children = { new TextBlock { Text = e.Sender, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold }, new TextBlock { Text = e.Subject, Opacity = 0.8 } } },
                };
                AutomationProperties.SetName(item, $"From {e.Sender}: {e.Subject}");
                AutomationProperties.SetAutomationId(item, $"message-{e.Id}");
                MessageList.Items.Add(item);
                if (e.Id == w.Selected) MessageList.SelectedItem = item;
            }
        }
        if (view == "message" && w.SelectedEmail is { } m)
        {
            MessageFrom.Text = $"From {m.Sender}";
            MessageSubject.Text = m.Subject;
            MessageBody.Text = m.Body;
        }
        if (view == "compose" && w.Draft is { } d)
        {
            if (ToBox.Text != d.Recipient) ToBox.Text = d.Recipient;
            if (BodyBox.Text != d.Body) BodyBox.Text = d.Body;
        }
        ConfirmStrip.Visibility = w.Pending is null ? Visibility.Collapsed : Visibility.Visible;
        if (w.Pending is { } p) ConfirmText.Text = $"Send to {p.Recipient}: “{p.Body}”? This sample only records it; nothing leaves the machine.";

        var box = JsonMailStore.Read(_store.Path); // read back from disk, not from memory
        MailboxText.Text = $"Drafts: {box.Drafts.Count} · Sent: {box.Sent.Count}";
        LastDraftText.Text = box.Drafts.Count > 0 ? $"Last draft to {box.Drafts[^1].Recipient}: “{box.Drafts[^1].Body}”" : "No drafts yet.";

        LogList.Items.Clear();
        foreach (var l in w.Log.TakeLast(10).Reverse())
            LogList.Items.Add(new TextBlock { Text = $"{l.At.ToLocalTime():HH:mm:ss}  {l.Source,-6}  {l.Request}  → {l.Status}", FontFamily = new FontFamily("monospace"), FontSize = 12 });
        _rendering = false;
    }

    // ---- Visual controls: each is one request ----------------------------------------------------------------

    private void OnTalk(object s, RoutedEventArgs e) => ToggleListening();
    private void OnTalkShortcut(KeyboardAccelerator s, KeyboardAcceleratorInvokedEventArgs e) { e.Handled = true; ToggleListening(); }
    private void OnEscape(KeyboardAccelerator s, KeyboardAcceleratorInvokedEventArgs e)
    {
        if (_listening) { _voice.CancelListening(); SetMic(false); Say("Stopped listening."); e.Handled = true; }
        else if (_speaking is { IsCancellationRequested: false }) { _speaking.Cancel(); e.Handled = true; }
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
        Run(new ActionRequest("search", SearchBox.Text.Length == 0 ? " " : SearchBox.Text), Modality.Visual);
    }

    private void OnMessageSelected(object s, SelectionChangedEventArgs e)
    {
        if (_rendering || MessageList.SelectedItem is not ListViewItem { Tag: string id } || id == _workspace.Selected) return;
        Run(new ActionRequest("select", id), Modality.Visual, speak: false);
    }

    private void OnListKey(object s, KeyRoutedEventArgs e)
    {
        if (e.Key == VirtualKey.Enter) { e.Handled = true; Run(new ActionRequest("open"), Modality.Visual); }
    }

    private void OnMessageOpen(object s, DoubleTappedRoutedEventArgs e) => Run(new ActionRequest("open"), Modality.Visual);
    private void OnOpen(object s, RoutedEventArgs e) => Run(new ActionRequest("open"), Modality.Visual);
    private void OnCompose(object s, RoutedEventArgs e) => Run(new ActionRequest("compose"), Modality.Visual);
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
