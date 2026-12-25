using System.Diagnostics;
using Microsoft.UI;
using Microsoft.UI.Text;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using TelekinesisVoice.Core;
using Uno.UI.Xaml;
using Windows.Graphics;
using Windows.UI;

namespace TelekinesisVoice;

/// <summary>
/// The X-ray: a see-through sheet over the desktop. It darkens one application, a line passes over it, and what is left
/// is only what the accessibility tree says: the same thing a screen reader reads and an agent works with. Every box
/// comes from a read by Telekinesis, repeated while the X-ray is open. The sheet takes no clicks and no keyboard.
/// </summary>
internal sealed class XRay : UserControl
{
    private const double Dim = 0.35, Scan = 1.9, Hold = 2.6, Dark = 3.5; // seconds: darken, scan to, look, only the tree
    private static readonly Color Night = Color.FromArgb(255, 9, 13, 26);

    private readonly TelekinesisEyes _eyes;
    private readonly string _app;
    private readonly Func<PointInt32?> _hand;
    private readonly bool _calm;
    private readonly Window? _window;
    private readonly Panel? _host;
    private readonly Canvas _sheet = new() { IsHitTestVisible = false }, _boxes = new();
    private readonly Rectangle _night = new() { Fill = new SolidColorBrush(Night), Opacity = 0, RadiusX = 14, RadiusY = 14 };
    private readonly Rectangle _line = new() { Height = 90, Opacity = 0 };
    private readonly Line _reach = new() { StrokeThickness = 3, StrokeDashArray = new DoubleCollection { 2, 2 }, StrokeStartLineCap = PenLineCap.Round, Opacity = 0 };
    private readonly Border _title = new() { CornerRadius = new CornerRadius(10), Padding = new Thickness(12, 6, 12, 6), Opacity = 0 };
    private readonly TextBlock _titleText = new() { FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Colors.White) };
    private readonly DispatcherTimer _frame = new() { Interval = TimeSpan.FromMilliseconds(16) };
    private readonly Stopwatch _clock = new();
    private readonly CancellationTokenSource _stop = new();
    private readonly List<Box> _drawn = new();
    private readonly List<Windows.Foundation.Rect> _labels = new();
    private XRayPicture _picture;
    private RectInt32 _area;
    private (XRayItem Item, double Since)? _touched;
    private double _leaving = -1;

    private sealed record Box(XRayItem Item, Border Frame, UIElement Words, Border Glow);

    public event Action? Opened, Closed;

    /// <param name="hand">Where the assistant stands, so the line can start at it.</param>
    /// <param name="host">In a browser: the page to lie on, as there is only one window.</param>
    /// <param name="calm">No scan and no flashes: it fades in and stays still.</param>
    public XRay(XRayPicture picture, string app, TelekinesisEyes eyes, Func<PointInt32?> hand, bool calm, Panel? host = null)
    {
        _picture = picture; _app = app; _eyes = eyes; _hand = hand; _calm = calm;
        _title.Background = new SolidColorBrush(Color.FromArgb(255, 47, 85, 212));
        _title.Child = _titleText;
        _line.Fill = new LinearGradientBrush
        {
            StartPoint = new(0, 0), EndPoint = new(0, 1),
            GradientStops = { new() { Color = Color.FromArgb(0, 122, 214, 255), Offset = 0 }, new() { Color = Color.FromArgb(70, 122, 214, 255), Offset = 0.93 }, new() { Color = Color.FromArgb(255, 190, 240, 255), Offset = 1 } },
        };
        foreach (var part in new UIElement[] { _night, _boxes, _line, _reach, _title }) _sheet.Children.Add(part);
        Content = _sheet;
        AutomationProperties.SetAccessibilityView(this, Microsoft.UI.Xaml.Automation.Peers.AccessibilityView.Raw);

        if (host is not null)
        {
            _host = host;
            _area = new RectInt32 { Width = (int)picture.Width, Height = (int)picture.Height };
            IsHitTestVisible = false;
            Loaded += (_, _) => { Opened?.Invoke(); Begin(); };
            _frame.Tick += (_, _) => Draw();
            OnePage.Lay(this, host);
            return;
        }
        _area = DesktopWindow.WorkArea();
        // A window may reach under the panels, and without a window manager there is no work area to ask for.
        int right = Math.Max(_area.X + _area.Width, (int)(picture.X + picture.Width)), bottom = Math.Max(_area.Y + _area.Height, (int)(picture.Y + picture.Height));
        _area.X = Math.Min(_area.X, Math.Max(0, (int)picture.X)); _area.Y = Math.Min(_area.Y, Math.Max(0, (int)picture.Y));
        _area.Width = right - _area.X; _area.Height = bottom - _area.Y;
        var window = _window = new Window { Title = "X-ray", Content = this };
        window.SetBackground(new SolidColorBrush(Colors.Transparent));
        if (window.AppWindow.Presenter is OverlappedPresenter p) { p.SetBorderAndTitleBar(false, false); p.IsAlwaysOnTop = true; p.IsResizable = false; }
        window.AppWindow.Resize(new SizeInt32 { Width = _area.Width, Height = _area.Height });
        var before = DesktopWindow.Active();
        Loaded += (_, _) =>
        {
            DesktopWindow.SeeThrough(this);
            var settle = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(150) };
            settle.Tick += (_, _) =>
            {
                settle.Stop();
                DesktopWindow.SeeThrough(this);
                DesktopWindow.Float(window);
                DesktopWindow.AcceptClicksOnlyIn(window, Array.Empty<RectInt32>());
                window.AppWindow.Move(new PointInt32 { X = _area.X, Y = _area.Y });
                Opened?.Invoke();
                DesktopWindow.Activate(before); // the person was typing somewhere
                Begin();
            };
            settle.Start();
        };
        _frame.Tick += (_, _) => Draw();
        DesktopWindow.Unlisted(window);
        window.Activate();
    }

    private void Begin()
    {
        Place();
        _clock.Start();
        _frame.Start();
        _ = KeepLooking();
    }

    /// <summary>The assistant uses this control now: a line from its hand, and the box lights up.</summary>
    public void Touch(XRayItem? item)
    {
        if (item is null || _calm) return;
        _touched = (item, _clock.Elapsed.TotalSeconds);
    }

    public XRayPicture Picture => _picture;

    public void Leave() { if (_leaving < 0) _leaving = _clock.Elapsed.TotalSeconds; }

    /// <summary>The X-ray's own words are not part of what it shows. In one page with the app it would read itself.</summary>
    internal static void Unread(UIElement part)
    {
        AutomationProperties.SetAccessibilityView(part, Microsoft.UI.Xaml.Automation.Peers.AccessibilityView.Raw);
        if (part is Panel panel) foreach (var child in panel.Children) Unread(child);
        else if (part is Border { Child: { } only }) Unread(only);
        else if (part is ScrollViewer { Content: UIElement inside }) Unread(inside);
    }

    private async Task KeepLooking()
    {
        var misses = 0;
        while (!_stop.IsCancellationRequested)
        {
            try { await Task.Delay(400, _stop.Token); } catch (OperationCanceledException) { return; }
            // While a box is lit it stays: the button it stands for may be gone from the app already.
            if (_touched is not null || _clock.Elapsed.TotalSeconds < Scan) continue;
            XRayPicture? next;
            try { next = await _eyes.LookAsync(_app, _stop.Token); } catch (OperationCanceledException) { return; }
            if (next is null) { if (++misses == 3) Leave(); continue; }
            misses = 0;
            if (_touched is not null || Same(next, _picture)) continue;
            _picture = next;
            Place();
        }
    }

    private static bool Same(XRayPicture a, XRayPicture b) =>
        (a.Title, a.X, a.Y, a.Width, a.Height) == (b.Title, b.X, b.Y, b.Width, b.Height) && a.Items.SequenceEqual(b.Items);

    private void Place()
    {
        Set(_night, _picture.X, _picture.Y, _picture.Width, _picture.Height);
        Set(_line, _picture.X, _picture.Y, _picture.Width, 90);
        _drawn.Clear();
        _labels.Clear();
        _boxes.Children.Clear();
        foreach (var item in _picture.Items.Where(i => i is { Width: > 3, Height: > 3 })) _drawn.Add(Make(item));
        var controls = _picture.Items.Count(i => i.Control);
        var texts = _picture.Items.Count(i => !i.Control && !i.Picture);
        var nameless = _picture.Items.Count(i => i.Nameless);
        _titleText.Text = $"What an agent and a screen reader get from “{_picture.Title}”: {controls} controls, {texts} texts{(nameless > 0 ? $", {nameless} without a name" : "")}";
        // Above the window when there is room, else along its lower edge.
        var above = _picture.Y - _area.Y >= 84;
        _title.Measure(new Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity));
        Canvas.SetLeft(_title, _picture.X - _area.X + (above ? 16 : Math.Max(16, (_picture.Width - _title.DesiredSize.Width) / 2)));
        Canvas.SetTop(_title, above ? _picture.Y - _area.Y - 84 : _picture.Y - _area.Y + _picture.Height - 44);
        Draw();
        Unread(_sheet);
    }

    private void Set(FrameworkElement e, double x, double y, double w, double h)
    {
        Canvas.SetLeft(e, x - _area.X); Canvas.SetTop(e, y - _area.Y);
        e.Width = Math.Max(1, w); e.Height = Math.Max(1, h);
    }

    private Box Make(XRayItem i)
    {
        var tint = Tint(i);
        var words = i.Nameless ? "no name" : i.Name.Length > 0 && i.Value is { Length: > 0 } ? $"{i.Name}: {i.Value}" : i.Name.Length > 0 ? i.Name : i.Value ?? "";
        var role = i.NeedsYes ? $"{i.Role} · needs your yes" : i.Role;
        bool tiny = i is { Control: true, Width: < 48 }, tall = i.Height >= 34 && i.Width >= 64;
        var name = new TextBlock
        {
            Text = words, TextTrimming = TextTrimming.CharacterEllipsis, TextWrapping = !i.Control || i.Height >= 56 || !tall ? TextWrapping.Wrap : TextWrapping.NoWrap,
            FontSize = !i.Control ? SizeOf(words, i.Width, i.Height) : tall ? 13 : 11, FontWeight = i.Control ? FontWeights.SemiBold : FontWeights.Normal,
            Foreground = new SolidColorBrush(i.Control ? Colors.White : Color.FromArgb(255, 176, 188, 214)), Opacity = 0,
        };
        var inside = new StackPanel { VerticalAlignment = i.Height > 80 ? VerticalAlignment.Top : VerticalAlignment.Center };
        if (i.Picture) { name.FontSize = 13; name.FontWeight = FontWeights.SemiBold; name.Foreground = new SolidColorBrush(tint); if (i.Nameless) name.Text = "picture, no name"; }
        if (i.Control && tall) inside.Children.Add(new TextBlock { Text = role.ToUpperInvariant(), FontSize = 9, FontWeight = FontWeights.Bold, CharacterSpacing = 60, Foreground = new SolidColorBrush(tint), TextTrimming = TextTrimming.CharacterEllipsis, TextWrapping = TextWrapping.NoWrap });
        if (!tiny) inside.Children.Add(name);
        var glow = new Border { Background = new SolidColorBrush(tint), CornerRadius = new CornerRadius(8), Opacity = 0 };
        var frame = new Border
        {
            CornerRadius = new CornerRadius(8), Opacity = 0,
            BorderThickness = new Thickness(i.Control || i.Picture ? 2 : 0), BorderBrush = new SolidColorBrush(tint),
            Background = new SolidColorBrush(Color.FromArgb((byte)(i.Selected ? 70 : i.Control ? 28 : i.Picture ? 14 : 0), tint.R, tint.G, tint.B)),
            Child = new Grid { Children = { glow, new Border { Padding = i.Control || i.Picture ? new Thickness(8, 1, 6, 1) : new Thickness(0), Child = inside } } },
        };
        Set(frame, i.X, i.Y, i.Width, i.Height);
        _boxes.Children.Add(frame);
        if (tiny)
        {
            // An icon has no room for its name, so it stands under it, ending where the icon ends.
            name.FontSize = 11; name.TextWrapping = TextWrapping.NoWrap; name.TextAlignment = TextAlignment.Right; name.Foreground = new SolidColorBrush(tint);
            var wide = Math.Min(240, words.Length * 6.2);
            var under = new Windows.Foundation.Rect(i.X + i.Width - wide, i.Y + i.Height + 2, wide, 14);
            var taken = _picture.Items.Any(o => o != i && o.X < under.Right && o.X + o.Width > under.Left && o.Y < under.Bottom && o.Y + o.Height > under.Top)
                || _labels.Any(l => l.X < under.Right && l.Right > under.X && l.Y < under.Bottom && l.Bottom > under.Y);
            _labels.Add(taken ? new(under.X, i.Y - 17, wide, 14) : under);
            Set(name, i.X + i.Width - 240, taken ? i.Y - 17 : i.Y + i.Height + 2, 240, 16);
            _boxes.Children.Add(name);
        }
        return new Box(i, frame, name, glow);
    }

    /// <summary>About the size the text has in the app, so the page stays recognisable without its paint.</summary>
    private static double SizeOf(string words, double width, double height)
    {
        var size = Math.Min(30, height * 0.72);
        var lines = words.Split('\n');
        while (size > 9 && lines.Sum(l => Math.Max(1, Math.Ceiling(l.Length * 0.54 * size / width))) * 1.32 * size > height * 1.06) size -= 0.5;
        return size;
    }

    private static Color Tint(XRayItem i) =>
        i.Nameless ? Color.FromArgb(255, 255, 107, 107)
        : i.NeedsYes ? Color.FromArgb(255, 255, 190, 77)
        : i.Role switch
        {
            "Text box" or "Password" or "Writing" => Color.FromArgb(255, 112, 224, 160),
            "Row" => Color.FromArgb(255, 190, 160, 255),
            _ => Color.FromArgb(255, 105, 190, 255),
        };

    private void Draw()
    {
        var t = _clock.Elapsed.TotalSeconds;
        var gone = _leaving < 0 ? 0 : Between(t, _leaving, _leaving + 0.45);
        if (gone >= 1) { End(); return; }
        _sheet.Opacity = 1 - gone;

        var only = _calm ? Between(t, 0, 0.8) : Between(t, Hold, Dark);
        _night.Opacity = _calm ? 0.97 * only : 0.5 * Between(t, 0, Dim) + 0.47 * only;
        _title.Opacity = _calm ? only : Between(t, Dim, Dim + 0.3);
        var scan = _calm ? 1 : Between(t, Dim, Scan);
        var at = _picture.Y + scan * _picture.Height;
        _line.Opacity = scan is > 0 and < 1 ? 1 : 0;
        Canvas.SetTop(_line, at - _area.Y - 90);

        foreach (var b in _drawn)
        {
            b.Frame.Opacity = b.Item.Control || b.Item.Picture ? (_calm ? only : Math.Clamp((at - b.Item.Y) / 50, 0, 1)) : only;
            b.Words.Opacity = only;
            b.Glow.Opacity = 0;
        }

        _reach.Opacity = 0;
        if (_touched is not { } touch) return;
        var since = t - touch.Since;
        if (since > 1.1) { _touched = null; return; }
        var box = _drawn.FirstOrDefault(b => b.Item == touch.Item);
        if (box is null) return;
        var lit = since < 0.35 ? since / 0.35 : 1 - Between(since, 0.8, 1.1);
        box.Glow.Opacity = 0.55 * (since < 0.3 ? 0 : lit);
        if (_hand() is not { } hand) return;
        var reach = Between(since, 0, 0.3);
        double x = touch.Item.X + touch.Item.Width / 2 - _area.X, y = touch.Item.Y + touch.Item.Height / 2 - _area.Y;
        _reach.Stroke = new SolidColorBrush(Tint(touch.Item));
        _reach.X1 = hand.X - _area.X; _reach.Y1 = hand.Y - _area.Y;
        _reach.X2 = _reach.X1 + (x - _reach.X1) * reach; _reach.Y2 = _reach.Y1 + (y - _reach.Y1) * reach;
        _reach.Opacity = since < 0.3 ? 1 : lit;
    }

    private void End()
    {
        _frame.Stop();
        if (_stop.IsCancellationRequested) return;
        _stop.Cancel();
        _window?.Close();
        _host?.Children.Remove(this);
        Closed?.Invoke();
    }

    /// <summary>0 before, 1 after, and an even, soft way between.</summary>
    private static double Between(double t, double from, double to)
    {
        var x = Math.Clamp((t - from) / (to - from), 0, 1);
        return x * x * (3 - 2 * x);
    }
}
