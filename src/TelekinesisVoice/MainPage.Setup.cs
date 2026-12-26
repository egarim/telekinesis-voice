using TelekinesisVoice.Core;
using TelekinesisVoice.Voice;

namespace TelekinesisVoice;

/// <summary>The setup, and what it changes here: the voice, and who the assistant looks like.</summary>
public sealed partial class MainPage
{
    private readonly MascotShelf _shelf = new(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config", "telekinesis-voice", "mascots"));
    private readonly string _setupDone;
    private Setup? _setup;
    /// <summary>Uno holds what XAML names only weakly. Without this the page would be collected while the setup is in its place.</summary>
    private UIElement? _mail;

    private void OnSetup(object s, RoutedEventArgs e) => OpenSetup(0);

    private void OpenSetup(int step)
    {
        if (_setup is not null) { _setup.Go(step); return; }
        _xray?.Leave();
        _companion?.ShowMail();
        var setup = _setup = new Setup(_shelf) { Voice = () => _voice, TryAndKeep = TryAndKeep };
        setup.Speak += text => Say(text);
        setup.Chosen += Become;
        setup.Left += CloseSetup;
        setup.OwnWanted += () => _ = ShowMascotFolder();
        // Off the screen is out of the accessibility tree too: nobody can press what is behind the setup.
        _mail = Content;
        Content = setup;
        setup.Margin = new Thickness(16);
        setup.Announce(!_speakAloud);
        setup.Go(step);
    }

    private void CloseSetup()
    {
        if (_setup is null) return;
        if (_listening) CancelListening();
        _setup = null;
        Content = _mail;
        try { File.WriteAllText(_setupDone, "The setup was opened. Delete this file to see it at the next start.\n"); } catch (IOException) { } // then it opens once more
        Say(_voice.CanListen ? "Ready. Hold F and J, and say: open the message from Mom." : "Ready. Type a command, for example: open the message from Mom.", AssistantMood.Happy);
        DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, () => (MessageList.ContainerFromIndex(0) as Control)?.Focus(FocusState.Programmatic));
    }

    /// <summary>The key is kept only after the service has really answered with sound.</summary>
    private async Task<string?> TryAndKeep(SpeechSettings settings)
    {
        var next = new AzureVoice(settings);
        StopSpeaking();
        await _speech;
        try { await next.SpeakAsync("Hello! I can talk now.", CancellationToken.None); }
        catch (Exception e)
        {
            return e.Message.Contains("HTTP 401") ? "The service did not accept this key for this region. Both stand on the same page in Azure."
                : e is System.Net.Http.HttpRequestException ? "I could not reach the service. Is the region right, and the internet on?" : $"It did not work: {e.Message}";
        }
        try { settings.Save(SpeechSettings.DefaultFile); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return $"It works, but I could not save it: {e.Message}"; }
        UseVoice(next);
        return null;
    }

    /// <summary>From now on this is how it listens and talks.</summary>
    private void UseVoice(IVoiceProvider voice)
    {
        if (_voice is not null) _voice.Heard -= OnHeard;
        _voice = voice;
        _voice.Heard += OnHeard;
        ProviderText.Text = $"Voice: {_voice.Name}. Sample mail: no message leaves this computer.{(_voice.CanListen ? " Your voice goes to that service only while you talk." : "")}";
        TalkButton.Visibility = SpeakButton.Visibility = Shown(_voice.CanListen);
        MicText.Text = _voice.CanListen ? "Microphone off" : "No microphone: type a command";
        SetSpeaking(_voice.CanSpeak && !Environment.GetCommandLineArgs().Contains("--quiet"));
    }

    private void OnHeard(double loudness, TimeSpan open) => DispatcherQueue.TryEnqueue(() => Hear(loudness, open));

    /// <summary>Opens the folder for own mascots, with an example and a note in it the first time.</summary>
    private async Task ShowMascotFolder()
    {
        try
        {
            var from = Path.Combine(AppContext.BaseDirectory, "Examples", "mascots");
            foreach (var file in Directory.EnumerateFiles(from, "*", SearchOption.AllDirectories))
            {
                var to = Path.Combine(_shelf.Folder, Path.GetRelativePath(from, file));
                Directory.CreateDirectory(Path.GetDirectoryName(to)!);
                if (!File.Exists(to)) File.Copy(file, to);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Say($"I could not make the folder: {e.Message}", AssistantMood.Sorry); return; }
        _setup?.Refresh();
        Say("This is the folder. The avocado is an example: one picture, and I bring the face.");
        if (await Explorer.ShowAsync(_shelf.Folder, ActualTheme == ElementTheme.Dark) is { } problem) Say(problem, AssistantMood.Sorry);
    }
}
