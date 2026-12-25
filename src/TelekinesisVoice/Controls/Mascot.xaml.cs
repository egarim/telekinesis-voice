using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Media.Imaging;
using TelekinesisVoice.Core;

namespace TelekinesisVoice.Controls;

/// <summary>
/// The assistant's face. It only draws the mood it is given (<see cref="Assistant.MoodFor"/>) and whether speech is
/// playing now; it holds no state of its own and stays still when the desktop asks for no animations.
/// </summary>
public sealed partial class Mascot : UserControl
{
    public static readonly DependencyProperty MoodProperty = DependencyProperty.Register(
        nameof(Mood), typeof(AssistantMood), typeof(Mascot), new PropertyMetadata(AssistantMood.Idle, (d, _) => ((Mascot)d).Draw(true)));
    public static readonly DependencyProperty SpeakingProperty = DependencyProperty.Register(
        nameof(Speaking), typeof(bool), typeof(Mascot), new PropertyMetadata(false, (d, _) => ((Mascot)d).Draw(false)));
    public static readonly DependencyProperty ShellProperty = DependencyProperty.Register(
        nameof(Shell), typeof(Brush), typeof(Mascot), new PropertyMetadata(new SolidColorBrush(ColorFor(AssistantMood.Idle, MascotKind.Caret))));

    /// <summary>Who the assistant is now; every drawing of it follows. A drawing with its own <see cref="Look"/> does not.</summary>
    public static MascotLook Current { get => _current; set { _current = value; CurrentChanged?.Invoke(); } }
    private static MascotLook _current = MascotLook.BuiltIn[0];
    private static event Action? CurrentChanged;

    /// <summary>Set to draw one character whoever is chosen, for a choice of them.</summary>
    public MascotLook? Look { get; set; }
    private MascotKind Who => (Look ?? Current).Kind;
    private static readonly Dictionary<string, BitmapImage> Pictures = new();

    private readonly bool _animate;
    private bool _measured;

    public Mascot()
    {
        InitializeComponent();
        _animate = AnimationsWanted();
        Action follow = () => Draw(true);
        Loaded += (_, _) => { CurrentChanged -= follow; CurrentChanged += follow; Draw(true); };
        Unloaded += (_, _) => { CurrentChanged -= follow; foreach (var s in new[] { Bob, Blink, Talk, Pulse, Tap, Hop }) s.Stop(); };
    }

    public AssistantMood Mood { get => (AssistantMood)GetValue(MoodProperty); set => SetValue(MoodProperty, value); }
    public bool Speaking { get => (bool)GetValue(SpeakingProperty); set => SetValue(SpeakingProperty, value); }
    public Brush Shell { get => (Brush)GetValue(ShellProperty); private set => SetValue(ShellProperty, value); }

    /// <summary>The ring around the assistant grows with the real voice instead of pulsing on its own.</summary>
    public void SetLevel(double level)
    {
        if (!_measured) { _measured = true; Pulse.Stop(); }
        RingScale.ScaleX = RingScale.ScaleY = 0.9 + 0.3 * level;
        Ring.Opacity = 0.25 + 0.75 * level;
    }

    private void Draw(bool moodChanged)
    {
        var m = Mood;
        Shell = new SolidColorBrush(ColorFor(m, Who));
        Show(CaretBody, Who == MascotKind.Caret);
        Show(CatBody, Who == MascotKind.Cat);
        Show(GhostBody, Who == MascotKind.Ghost);
        Show(FolderBody, Who == MascotKind.Folder);
        Show(ToastBody, Who == MascotKind.Toast);
        Show(ChefHat, Who == MascotKind.Toast);
        // A look somebody made: a body for our face, or a complete drawing of theirs with nothing of ours on it.
        var body = Who == MascotKind.Own ? (Look ?? Current).Body : null;
        var whole = Who == MascotKind.Own && body is null ? (Look ?? Current).Whole(Speaking ? "speaking" : m.ToString().ToLowerInvariant()) : null;
        OwnBody.Source = Load(body);
        OwnWhole.Source = Load(whole);
        Show(OwnBody, body is not null);
        Show(OwnWhole, whole is not null);
        Show(Drawn, whole is null);
        Show(Legs, Who != MascotKind.Ghost); // it floats
        Visor.RadiusX = Visor.RadiusY = Who switch { MascotKind.Ghost => 40, MascotKind.Cat => 32, _ => 11 };
        Show(ArmsUp, m == AssistantMood.Happy);
        Show(ArmsAsk, m is AssistantMood.Asking or AssistantMood.Listening);
        Show(ArmTap, m == AssistantMood.Checking);
        Show(ArmTapRest, m == AssistantMood.Checking);
        Show(ArmsRest, m is not (AssistantMood.Checking or AssistantMood.Happy or AssistantMood.Asking or AssistantMood.Listening));
        Show(EyesHappy, m == AssistantMood.Happy);
        Show(EyesWide, m == AssistantMood.Listening);
        Show(EyesOpen, m is not (AssistantMood.Happy or AssistantMood.Listening));
        Show(BrowsWorried, m == AssistantMood.Sorry);
        Show(BrowAsk, m == AssistantMood.Asking);

        Show(MouthTalk, Speaking);
        Show(MouthIdle, !Speaking && m == AssistantMood.Idle);
        Show(MouthHappy, !Speaking && m == AssistantMood.Happy);
        Show(MouthSorry, !Speaking && m == AssistantMood.Sorry);
        Show(MouthSmall, !Speaking && m is (AssistantMood.Asking or AssistantMood.Listening or AssistantMood.Checking));
        Show(MouthThinking, !Speaking && m == AssistantMood.Thinking);
        Show(Ring, m == AssistantMood.Listening);
        Show(MicTipLive, m is AssistantMood.Listening or AssistantMood.Checking);

        if (!_animate || !IsLoaded) return;
        Play(Talk, Speaking);
        if (!moodChanged) return;
        Play(Tap, m == AssistantMood.Checking);
        if (m == AssistantMood.Listening && !_measured) Pulse.Begin(); else Pulse.Stop();
        Play(Blink, m is not (AssistantMood.Happy or AssistantMood.Listening));
        // Bob and Hop move the same transform, so only one of them runs.
        Play(Bob, m != AssistantMood.Happy);
        Play(Hop, m == AssistantMood.Happy);
    }

    /// <summary>Each file once. Somebody who changes a picture starts the assistant again, or picks the look again.</summary>
    private static BitmapImage? Load(string? file)
    {
        if (file is null) return null;
        var key = $"{file}|{File.GetLastWriteTimeUtc(file).Ticks}";
        return Pictures.TryGetValue(key, out var picture) ? picture : Pictures[key] = new BitmapImage(new Uri(file));
    }

    private static void Show(UIElement e, bool on) => e.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
    private static void Play(Storyboard s, bool on) { s.Stop(); if (on) s.Begin(); }

    private static Windows.UI.Color Rgb(byte r, byte g, byte b) => Windows.UI.Color.FromArgb(255, r, g, b);

    private static Windows.UI.Color ColorFor(AssistantMood mood, MascotKind who) => mood switch
    {
        AssistantMood.Checking => Rgb(0xF5, 0xA6, 0x98),
        AssistantMood.Listening => Rgb(0xF2, 0x8B, 0x7A),
        AssistantMood.Thinking => Rgb(0xA9, 0x93, 0xF0),
        AssistantMood.Asking => Rgb(0xF0, 0xB4, 0x3C),
        AssistantMood.Happy => Rgb(0x6F, 0xC2, 0x6B),
        AssistantMood.Sorry => Rgb(0x8E, 0x9A, 0xB5),
        // A mood has the same colour on everyone; only at rest does each have its own.
        _ => who switch
        {
            MascotKind.Cat => Rgb(0xE5, 0x8F, 0xC0),
            MascotKind.Ghost => Rgb(0x5B, 0xC4, 0xBE),
            MascotKind.Folder => Rgb(0x4F, 0xB0, 0xE8),
            MascotKind.Toast => Rgb(0xC9, 0x8A, 0x4B),
            MascotKind.Own => Rgb(0x7C, 0x8A, 0xA8),
            _ => Rgb(0x6F, 0x97, 0xF5),
        },
    };

    private static bool AnimationsWanted()
    {
        try { return new Windows.UI.ViewManagement.UISettings().AnimationsEnabled; }
        catch (Exception) { return true; } // not implemented on this platform: the small default movements stay on
    }
}
