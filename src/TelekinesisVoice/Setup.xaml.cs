using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Media;
using TelekinesisVoice.Controls;
using TelekinesisVoice.Core;
using TelekinesisVoice.Voice;

namespace TelekinesisVoice;

/// <summary>
/// The setup, one page at a time. It decides nothing about speech, keys or looks itself: the page behind it owns them,
/// tells it what happened, and is asked for what should happen.
/// </summary>
public sealed partial class Setup : UserControl
{
    private static readonly (string Title, string Lead)[] Steps =
    {
        ("Give me a voice", "I can listen and talk with your own speech service. Without one, you type and I write."),
        ("Three keys, no looking", "F and J have small bumps. Rest your fingers there, and a thumb on Space. That is all you need to find."),
        ("Say hello", "Hold F and J, wait for the high tone, and say something. Then let go."),
        ("Who should I be?", "Pick one. Later you can say it: “Be the cat.”"),
    };
    private static readonly (KeyGesture Gesture, string[] Keys, string What, string When)[] Chords =
    {
        (KeyGesture.TalkStart, new[] { "F", "J" }, "Talk", "Hold while you talk. Let go when you are done."),
        (KeyGesture.Yes, new[] { "Space", "J" }, "Yes", "The right hand says yes, and only when I asked."),
        (KeyGesture.No, new[] { "F", "Space" }, "No", "The left hand says no. It also means stop, and go back."),
        (KeyGesture.Where, new[] { "F", "Space", "J" }, "Where am I?", "All three, at any time. I tell you what you can do."),
    };

    private readonly MascotShelf _shelf;
    private readonly Dictionary<string, Border> _caps = new();
    private readonly Dictionary<KeyGesture, TextBlock> _ticks = new();
    private readonly OnScreen _onScreen;
    private int _step;

    public event Action<string>? Speak;
    public event Action<MascotLook>? Chosen;
    public event Action? Left, OwnWanted;
    /// <summary>Tries a voice for real and, when it answers, keeps it. Gives what is wrong, or null.</summary>
    public Func<SpeechSettings, Task<string?>>? TryAndKeep { get; set; }
    public Func<IVoiceProvider>? Voice { get; set; }

    public int Step => _step;
    /// <summary>What is said now is a test, not a command.</summary>
    public bool TakesWords => _step == 2;
    public bool TakesKeys => _step == 1;

    public Setup(MascotShelf shelf)
    {
        _shelf = shelf;
        InitializeComponent();
        _onScreen = new OnScreen(VoicePage, KeysPage, MicPage, LookPage, HaveKey);
        DrawKeyboard();
        DrawChords();
    }

    /// <summary>With spoken answers on, the pages are read aloud by the app; otherwise a screen reader is told of them.</summary>
    public void Announce(bool byScreenReader)
    {
        var how = byScreenReader ? AutomationLiveSetting.Polite : AutomationLiveSetting.Off;
        foreach (var text in new[] { TitleText, LeadText, HeardWords }) AutomationProperties.SetLiveSetting(text, how);
    }

    public void Go(int step)
    {
        _step = Math.Clamp(step, 0, Steps.Length - 1);
        StepText.Text = $"Setup, {_step + 1} of {Steps.Length}";
        (TitleText.Text, LeadText.Text) = Steps[_step];
        FrameworkElement[] pages = { VoicePage, KeysPage, MicPage, LookPage };
        for (var i = 0; i < pages.Length; i++) _onScreen.Show(pages[i], i == _step);
        BackStep.IsEnabled = _step > 0;
        NextStep.Content = _step == Steps.Length - 1 ? "Done" : "Next";
        if (_step == 0) DrawVoice();
        if (_step == 2)
        {
            var listens = Voice?.Invoke().CanListen == true;
            MicSays.Text = listens ? "Hold F and J" : "There is no speech service yet, so there is nothing to hear.";
            HeardWords.Text = listens ? "What I hear appears here." : "You can go back one step, or type your commands.";
        }
        if (_step == 3) DrawLooks();
        Speak?.Invoke($"{Steps[_step].Title}{(Steps[_step].Title.EndsWith('?') ? "" : ".")} {Steps[_step].Lead}");
        // Not on a button: Space would press it while somebody tries the keys.
        if (TakesKeys) Focus(FocusState.Programmatic); else NextStep.Focus(FocusState.Programmatic);
    }

    // ---- 1. The voice

    private void DrawVoice()
    {
        var has = Voice?.Invoke() is { CanSpeak: true };
        _onScreen.Show(HaveKey, has);
        HaveKeyText.Text = "Your speech service is connected. You can go on, or use another key.";
        TryVoiceButton.IsEnabled = has;
    }

    private async void OnSaveKey(object s, RoutedEventArgs e)
    {
        var (settings, problem) = SpeechSettings.Read(KeyBox.Password, RegionBox.Text);
        if (settings is null) { VoiceResult.Text = problem!; return; }
        SaveKeyButton.IsEnabled = false;
        VoiceResult.Text = "Trying it…";
        problem = TryAndKeep is null ? "This window cannot save it." : await TryAndKeep(settings);
        SaveKeyButton.IsEnabled = true;
        VoiceResult.Text = problem ?? "It works, and it is saved.";
        if (problem is not null) return;
        KeyBox.Password = "";
        DrawVoice();
    }

    private void OnTryVoice(object s, RoutedEventArgs e) => Speak?.Invoke("Hello! This is how I sound.");

    // ---- 2. The keys

    private static readonly SolidColorBrush Bright = new(Windows.UI.Color.FromArgb(255, 0xFF, 0xC8, 0x61)), Ink = new(Windows.UI.Color.FromArgb(255, 0x2A, 0x1D, 0x00)), Pressed = new(Windows.UI.Color.FromArgb(255, 0x6F, 0xC2, 0x6B));

    private Style Dress(string name) => (Style)Resources[name]; // styles follow the theme of this window, brushes looked up in code do not

    private Border Cap(string label, double wide, bool ours, double size = 58)
    {
        var inside = new Grid();
        inside.Children.Add(new TextBlock { Text = label, FontSize = size * (label.Length > 1 ? 0.3 : 0.42), FontWeight = Microsoft.UI.Text.FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Style = Dress(ours ? "OnKey" : "Soft"), Opacity = ours ? 1 : 0.45 });
        if (label is "F" or "J") inside.Children.Add(new Border { Width = size * 0.3, Height = size * 0.07, CornerRadius = new CornerRadius(3), Background = Ink, VerticalAlignment = VerticalAlignment.Bottom, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, size * 0.12) });
        return new Border { Width = wide, Height = size, CornerRadius = new CornerRadius(size * 0.2), Style = Dress(ours ? "Key" : "OtherKey"), Child = inside };
    }

    private void DrawKeyboard()
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Center };
        foreach (var letter in "ASDFGHJKL")
        {
            var ours = letter is 'F' or 'J';
            var cap = Cap(letter.ToString(), 58, ours);
            if (ours) _caps[letter.ToString()] = cap;
            row.Children.Add(cap);
        }
        Keyboard.Children.Add(row);
        Keyboard.Children.Add(_caps["Space"] = Cap("Space", 330, true));
    }

    private void DrawChords()
    {
        foreach (var (gesture, keys, what, when) in Chords)
        {
            var line = new Grid { ColumnSpacing = 20, Width = 860 };
            foreach (var w in new[] { new GridLength(190), new GridLength(130), new GridLength(1, GridUnitType.Star), new GridLength(110) }) line.ColumnDefinitions.Add(new ColumnDefinition { Width = w });
            var chips = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, HorizontalAlignment = HorizontalAlignment.Right };
            foreach (var k in keys) chips.Children.Add(Cap(k, k == "Space" ? 72 : 38, true, 38));
            AutomationProperties.SetAccessibilityView(chips, Microsoft.UI.Xaml.Automation.Peers.AccessibilityView.Raw);
            var name = new TextBlock { Text = what, FontSize = 20, FontWeight = Microsoft.UI.Text.FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center, Style = Dress("Strong") };
            AutomationProperties.SetName(name, $"{what}: {string.Join(" and ", keys)} together");
            var text = new TextBlock { Text = when, FontSize = 16, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center, Style = Dress("Soft") };
            var tick = _ticks[gesture] = new TextBlock { Text = "try it", FontSize = 15, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right, Style = Dress("Soft"), Opacity = 0.7 };
            FrameworkElement[] cells = { chips, name, text, tick };
            for (var i = 0; i < cells.Length; i++) { Grid.SetColumn(cells[i], i); line.Children.Add(cells[i]); }
            Gestures.Children.Add(line);
        }
    }

    /// <summary>The keys light up while they are down.</summary>
    public void Held(TalkKey down)
    {
        foreach (var (name, key) in new[] { ("F", TalkKey.F), ("J", TalkKey.J), ("Space", TalkKey.Space) })
            _caps[name].Background = down.HasFlag(key) ? Pressed : Bright;
    }

    /// <summary>A gesture somebody tried on the keys page: it is only named, nothing is done.</summary>
    public void Tried(KeyGesture gesture)
    {
        if (!_ticks.TryGetValue(gesture, out var tick)) return;
        var first = tick.Text != "you did it";
        tick.Text = "you did it";
        tick.Opacity = 1;
        tick.Style = Dress("Accent");
        var all = _ticks.Values.All(t => t.Text == "you did it");
        Speak?.Invoke(gesture switch
        {
            KeyGesture.TalkStart => "That is talk.",
            KeyGesture.Yes => "That is yes.",
            KeyGesture.No => "That is no.",
            _ => "That is, where am I.",
        } + (all && first ? " You know them all." : ""));
        if (all) StepText.Text = $"Setup, {_step + 1} of {Steps.Length}: you know them all";
    }

    // ---- 3. The microphone

    public void Level(double level, string words) { Meter.Add(level); MicSays.Text = words; }
    public void Quiet() { Meter.Clear(); MicSays.Text = "Hold F and J"; }
    public void Understood(string words) { Quiet(); MicSays.Text = "I heard you"; HeardWords.Text = $"“{words}”"; }
    public void NotUnderstood(string why) { Quiet(); HeardWords.Text = why; }

    // ---- 4. The look

    private void DrawLooks()
    {
        Looks.Children.Clear();
        foreach (var look in _shelf.All().Take(9))
        {
            var chosen = look.Name == Mascot.Current.Name;
            var inside = new StackPanel { Spacing = 8 };
            inside.Children.Add(new Mascot { Look = look, Height = 128, Mood = chosen ? AssistantMood.Happy : AssistantMood.Idle });
            inside.Children.Add(new TextBlock { Text = char.ToUpperInvariant(look.Name[0]) + look.Name[1..], FontSize = 16, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center, Style = Dress("Strong") });
            var b = new Button { Content = inside, Padding = new Thickness(12, 14, 12, 14), CornerRadius = new CornerRadius(18), BorderThickness = new Thickness(chosen ? 3 : 0), Style = Dress("Choice") };
            AutomationProperties.SetName(b, $"Be the {look.Name}{(chosen ? ", chosen" : "")}");
            b.Click += (_, _) => { Chosen?.Invoke(look); DrawLooks(); };
            Looks.Children.Add(b);
        }
    }

    public void Refresh() { if (_step == 3) DrawLooks(); }
    private void OnOwn(object s, RoutedEventArgs e) => OwnWanted?.Invoke();
    private void OnLookAgain(object s, RoutedEventArgs e) => DrawLooks();

    private void OnBack(object s, RoutedEventArgs e) => Go(_step - 1);
    private void OnNext(object s, RoutedEventArgs e) { if (_step == Steps.Length - 1) Left?.Invoke(); else Go(_step + 1); }
    private void OnLeave(object s, RoutedEventArgs e) => Left?.Invoke();
}
