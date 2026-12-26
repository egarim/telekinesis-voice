using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using TelekinesisVoice.Core;
using Uno.UI.Xaml;
using Windows.Graphics;

namespace TelekinesisVoice;

/// <summary>
/// The assistant standing on the desktop, above other windows. It shows what the page tells it and handles the mail
/// window: click to bring it out or put it away, drag to carry it along. It has no commands of its own over the mail.
/// </summary>
public sealed partial class Companion : UserControl
{
    private const int Wide = 300, Tall = 400, BodyWide = 150, BodyTop = 186;
    private readonly Window _window, _mail;
    private readonly DispatcherTimer _quiet = new() { Interval = TimeSpan.FromSeconds(7) };
    private readonly DispatcherTimer _linger = new() { Interval = TimeSpan.FromSeconds(2) };
    private Windows.Foundation.Point _grip;
    private bool _pressed, _dragged, _over;

    public void Raise() => DesktopWindow.Raise(_window);

    public event Action? TalkRequested, XRayRequested, FriendRequested;

    /// <summary>The middle of the assistant's body on the screen.</summary>
    public PointInt32 Hand { get { var at = _window.AppWindow.Position; return new() { X = at.X + Wide / 2 - 40, Y = at.Y + BodyTop + 100 }; } }

    public Companion(Window mail)
    {
        InitializeComponent();
        _mail = mail;
        _window = new Window { Title = "Telekinesis Voice assistant", Content = this };
        _window.SetBackground(new SolidColorBrush(Microsoft.UI.Colors.Transparent));
        if (_window.AppWindow.Presenter is OverlappedPresenter p)
        {
            p.SetBorderAndTitleBar(false, false);
            p.IsAlwaysOnTop = true;
            p.IsResizable = false;
            p.IsMaximizable = false;
        }
        _window.AppWindow.Resize(new SizeInt32 { Width = Wide, Height = Tall });
        // Closing either window ends the program: one without the other is a program that nobody can find to close.
        // To put the mail away and keep the assistant: minimize it, click the assistant, or say "hide my mail".
        _mail.AppWindow.Closing += (_, _) => Quit();
        _window.AppWindow.Closing += (_, _) => Quit();
        _quiet.Tick += (_, _) => { _quiet.Stop(); ShowBubble(false); };
        _linger.Tick += (_, _) => { _linger.Stop(); Hover(false); };
        Body.AddHandler(PointerPressedEvent, new PointerEventHandler(OnPressed), true);
        Body.AddHandler(PointerMovedEvent, new PointerEventHandler(OnMoved), true);
        Body.AddHandler(PointerReleasedEvent, new PointerEventHandler(OnReleased), true);
        Body.Click += (_, _) => { if (!_dragged) ToggleMail(); _dragged = false; };
        TalkTool.Click += (_, _) => TalkRequested?.Invoke();
        XRayTool.Click += (_, _) => XRayRequested?.Invoke();
        FriendTool.Click += (_, _) => FriendRequested?.Invoke();
        QuitTool.Click += (_, _) => Quit();
        Root.PointerEntered += (_, _) => Hover(true);
        // The buttons wait: the way down to them leads past the edge of the body, and a hand may be slow or shake.
        Root.PointerExited += (_, _) => { _linger.Stop(); _linger.Start(); };
        TalkTool.GotFocus += (_, _) => Hover(true);
        XRayTool.GotFocus += (_, _) => Hover(true);
        FriendTool.GotFocus += (_, _) => Hover(true);
        QuitTool.GotFocus += (_, _) => Hover(true);
        Loaded += (_, _) =>
        {
            DesktopWindow.SeeThrough(this);
            // After the window manager has taken the window in: it ignores these before that.
            var settle = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(150) };
            settle.Tick += (_, _) =>
            {
                settle.Stop();
                DesktopWindow.SeeThrough(this);
                DesktopWindow.Float(_window);
                var area = DesktopWindow.WorkArea();
                _window.AppWindow.Move(new PointInt32 { X = area.X + area.Width - Wide - 24, Y = area.Y + area.Height - Tall - 24 });
            };
            settle.Start();
            LimitClicks();
        };
        DesktopWindow.Unlisted(_window);
        _window.Activate();
    }

    private static int _quitting;

    /// <summary>Ends the program, and does not wait forever for something that will not stop.</summary>
    public static void Quit()
    {
        if (Interlocked.Exchange(ref _quitting, 1) == 1) return;
        new Thread(() => { Thread.Sleep(3000); Environment.Exit(0); }) { IsBackground = true }.Start();
        Application.Current.Exit();
    }

    public bool MailShown => (_mail.AppWindow.Presenter as OverlappedPresenter)?.State != OverlappedPresenterState.Minimized;

    public void Show(AssistantMood mood, bool speaking, string heard, string said, bool talk)
    {
        Mascot.Mood = mood;
        Mascot.Speaking = speaking;
        TalkTool.Visibility = talk ? Visibility.Visible : Visibility.Collapsed;
        var changed = Said.Text != said || Heard.Text != heard;
        Said.Text = said;
        var open = mood is AssistantMood.Checking or AssistantMood.Listening;
        if (!open) Meter.Clear();
        Meter.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
        Heard.Text = heard;
        Heard.Visibility = heard.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        // The bubble stays while something is going on, then leaves the desktop clear.
        var busy = speaking || mood is AssistantMood.Checking or AssistantMood.Listening or AssistantMood.Thinking or AssistantMood.Asking;
        if (changed || busy) ShowBubble(said.Length > 0);
        _quiet.Stop();
        if (!busy) _quiet.Start();
    }

    public void SetLevel(double level) { Meter.Add(level); Mascot.SetLevel(level); }

    public void SetTheme(ElementTheme theme) => RequestedTheme = theme;

    public void ToggleMail() { if (MailShown) HideMail(); else ShowMail(); }

    public void HideMail() => (_mail.AppWindow.Presenter as OverlappedPresenter)?.Minimize();

    public void ShowMail()
    {
        (_mail.AppWindow.Presenter as OverlappedPresenter)?.Restore(true);
        _mail.Activate();
    }

    /// <summary>Out of the taskbar if needed, and beside the assistant.</summary>
    public void BringMail()
    {
        ShowMail();
        var me = _window.AppWindow.Position;
        var size = _mail.AppWindow.Size;
        var area = DesktopWindow.WorkArea();
        var left = me.X - size.Width + 40;
        var x = left >= area.X ? left : me.X + Wide - 40;
        x = Math.Clamp(x, area.X, Math.Max(area.X, area.X + area.Width - size.Width));
        var y = Math.Clamp(me.Y + Tall - size.Height, area.Y, Math.Max(area.Y, area.Y + area.Height - size.Height));
        _mail.AppWindow.Move(new PointInt32 { X = x, Y = y });
    }

    private void OnPressed(object s, PointerRoutedEventArgs e)
    {
        _grip = e.GetCurrentPoint(this).Position;
        _pressed = true; _dragged = false;
    }

    private void OnMoved(object s, PointerRoutedEventArgs e)
    {
        if (!_pressed) return;
        // The window moves under the pointer, so the distance to the grip is always how far there is still to go.
        var now = e.GetCurrentPoint(this).Position;
        int dx = (int)Math.Round(now.X - _grip.X), dy = (int)Math.Round(now.Y - _grip.Y);
        if (!_dragged && Math.Abs(dx) + Math.Abs(dy) < 8) return;
        _dragged = true;
        Shift(_window, dx, dy);
        if (MailShown) Shift(_mail, dx, dy);
    }

    private void OnReleased(object s, PointerRoutedEventArgs e) => _pressed = false;

    private static void Shift(Window w, int dx, int dy)
    {
        var at = w.AppWindow.Position;
        w.AppWindow.Move(new PointInt32 { X = at.X + dx, Y = at.Y + dy });
    }

    private void Hover(bool over)
    {
        _linger.Stop();
        if (_over == over) return;
        _over = over;
        Tools.Opacity = over ? 1 : 0;
        LimitClicks();
    }

    private void ShowBubble(bool on)
    {
        Bubble.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
        DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, () => { DesktopWindow.SeeThrough(this); LimitClicks(); });
    }

    /// <summary>Clicks beside the assistant go to whatever is behind it.</summary>
    private void LimitClicks()
    {
        var areas = new List<RectInt32> { new() { X = (Wide - BodyWide) / 2, Y = BodyTop, Width = BodyWide, Height = 170 } };
        if (_over) areas.Add(new() { X = 0, Y = BodyTop + 100, Width = Wide, Height = 114 }); // the buttons, and room to reach them at an angle
        if (Bubble.Visibility == Visibility.Visible)
        {
            var h = (int)Math.Min(BodyTop, Bubble.ActualHeight + 8);
            areas.Add(new() { X = 0, Y = BodyTop - h, Width = Wide, Height = h });
        }
        DesktopWindow.AcceptClicksOnlyIn(_window, areas);
    }
}
