using System.Text.Json;
using Microsoft.UI;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using TelekinesisVoice.Core;
using Windows.Graphics;
using Windows.UI;

namespace TelekinesisVoice;

/// <summary>
/// Under the hood: the last sentence on its way through the parts, and below it the accessibility tree as text, read
/// again and again by Telekinesis. It only shows; nothing can be done from here.
/// </summary>
internal sealed class Hood : UserControl
{
    private static readonly SolidColorBrush Back = Paint(0x0B, 0x10, 0x20), Card = Paint(0x15, 0x1D, 0x33), Plain = Paint(0xE6, 0xEC, 0xFA), Dim = Paint(0x9A, 0xA9, 0xCB),
        Role = Paint(0x7A, 0xD6, 0xFF), Name = Paint(0xFF, 0xD0, 0x7A), Value = Paint(0xA5, 0xE8, 0x9C), Danger = Paint(0xFF, 0x9A, 0x8F), Fresh = Paint(0x1F, 0x5A, 0x3A);
    private static readonly FontFamily Mono = new("DejaVu Sans Mono, Consolas, Menlo, monospace");
    private static readonly (string Title, string With)[] Stations =
    {
        ("Heard", ""), ("Understood", ""), ("Decided", "Our core: plain C#, no packages"), ("On screen", OperatingSystem.IsBrowser() ? "Uno Platform draws it and tells the browser" : "Uno Platform draws it and tells AT-SPI"), ("Said", ""),
    };

    private readonly TelekinesisEyes _eyes;
    private readonly Window? _window;
    private readonly Panel? _host;
    private readonly CancellationTokenSource _stop = new();
    private readonly StackPanel _lines = new() { Spacing = 1 };
    private readonly ScrollViewer _scroll;
    private readonly TextBlock _count = Text(14, Dim);
    private readonly (TextBlock What, TextBlock With)[] _stations = new (TextBlock, TextBlock)[Stations.Length];
    private TreeText? _tree;
    private int _added, _gone;

    /// <summary>The application that is looked at.</summary>
    public string App { get; set; }
    public event Action? Closed;

    /// <param name="host">In a browser: the page to lie on, as there is only one window.</param>
    public Hood(string app, TelekinesisEyes eyes, Panel? host = null)
    {
        App = app; _eyes = eyes;
        var page = new Grid { Background = Back, Padding = new Thickness(18), RowSpacing = 14 };
        page.RowDefinitions.Add(new() { Height = GridLength.Auto });
        page.RowDefinitions.Add(new() { Height = GridLength.Auto });
        page.RowDefinitions.Add(new());
        var trip = new StackPanel { Spacing = 9 };
        for (var i = 0; i < Stations.Length; i++)
        {
            var row = new Grid { ColumnSpacing = 12 };
            row.ColumnDefinitions.Add(new() { Width = new GridLength(104) });
            row.ColumnDefinitions.Add(new());
            var title = Text(15, Role, Stations[i].Title); title.FontWeight = FontWeights.Bold;
            var both = new StackPanel();
            both.Children.Add((_stations[i] = (Text(15, Plain, "…"), Text(12.5, Dim, Stations[i].With))).What);
            both.Children.Add(_stations[i].With);
            Grid.SetColumn(both, 1);
            row.Children.Add(title); row.Children.Add(both); trip.Children.Add(row);
        }
        var card = new Border { Background = Card, CornerRadius = new CornerRadius(14), Padding = new Thickness(16, 14, 16, 14), Child = trip };
        AutomationProperties.SetName(card, "The last sentence, step by step");
        var head = new StackPanel { Spacing = 2 };
        var name = Text(18, Plain, "The accessibility tree, live"); name.FontWeight = FontWeights.Bold;
        head.Children.Add(name); head.Children.Add(_count);
        _scroll = new ScrollViewer { Content = _lines, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        Grid.SetRow(head, 1); Grid.SetRow(_scroll, 2);
        page.Children.Add(card); page.Children.Add(head); page.Children.Add(_scroll);
        Content = page;
        RequestedTheme = ElementTheme.Dark;

        if (host is not null)
        {
            _host = host;
            XRay.Unread(this); XRay.Unread(page); // one page with the app: it would read its own lines, again and again
            OnePage.Lay(this, host);
            HorizontalAlignment = HorizontalAlignment.Left; Width = 470; // over the list; the message and the assistant stay in view
            Loaded += (_, _) => _ = KeepLooking();
            return;
        }
        var window = _window = new Window { Title = "Under the hood", Content = this };
        var area = DesktopWindow.WorkArea();
        var size = new SizeInt32 { Width = 640, Height = Math.Min(1040, area.Height - 40) };
        window.AppWindow.Resize(size);
        window.AppWindow.Move(new PointInt32 { X = area.X + area.Width - size.Width, Y = area.Y });
        window.Closed += (_, _) => { _stop.Cancel(); Closed?.Invoke(); };
        var before = DesktopWindow.Active();
        Loaded += (_, _) => { DesktopWindow.Activate(before); _ = KeepLooking(); };
        window.Activate();
    }

    public void Close()
    {
        if (_window is not null) { _window.Close(); return; }
        _stop.Cancel();
        _host?.Children.Remove(this);
        Closed?.Invoke();
    }

    /// <summary>The first half of the way, as soon as the words are there.</summary>
    public void Heard(string phrase, Modality source, string service)
    {
        _added = _gone = 0;
        Put(0, $"“{phrase}”", source switch { Modality.Voice => $"Speech to text: {service}", Modality.Typed => "Typed", _ => "Chosen on the screen" });
        for (var i = 1; i < _stations.Length; i++) Put(i, "…");
        Put(3, "nothing new yet");
    }

    public void Understood(string by, Meaning? form, string model, long ms) => Put(1, form is null || by != model
            ? by == "nobody" ? "Nobody understood it" : "Our own rules knew it"
            : $"{{ intent: {form.Intent}{Part("person", form.Person)}{Part("about", form.About)}{Part("text", form.Text)} }}",
        form is null || by != model ? "Our core: no model was asked" : $"{model} on this computer, through Microsoft.Extensions.AI, {ms / 1000.0:0.0} s. It fills in a form; it cannot press anything");

    private static string Part(string name, string value) => value.Length > 0 ? $", {name}: “{value}”" : "";

    public void Done(string did, string result, bool waits, string said, string voice)
    {
        Put(2, did.Length == 0 ? $"No step: {result}" : did, waits ? "Our core: this one needs your yes" : null);
        Put(4, said, voice);
    }

    private void Put(int station, string what, string? with = null)
    {
        _stations[station].What.Text = what;
        _stations[station].With.Text = with ?? Stations[station].With;
        _stations[station].With.Visibility = _stations[station].With.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private async Task KeepLooking()
    {
        while (!_stop.IsCancellationRequested)
        {
            string? json;
            try { json = await _eyes.TreeAsync(App, _stop.Token); } catch (OperationCanceledException) { return; }
            var next = json is null ? null : await Task.Run(() => TreeText.Read(json));
            if (next is null) _count.Text = $"I cannot see {App}. Is it open?";
            else if (_tree is null || !next.Lines.SequenceEqual(_tree.Lines)) Draw(next);
            try { await Task.Delay(450, _stop.Token); } catch (OperationCanceledException) { return; }
        }
    }

    private void Draw(TreeText next)
    {
        var (added, gone) = next.Since(_tree is { } t && t.App == next.App ? t : null);
        if (added.Count + gone > 0) { _added += added.Count; _gone += gone; Put(3, $"{_added} new lines in the tree, {_gone} gone"); }
        _tree = next;
        _count.Text = $"{(_host is null ? $"Telekinesis reads “{next.App}” over AT-SPI" : "What Uno tells the browser")}: {next.Lines.Count} lines, {next.LeftOut} silent parts left out";
        _lines.Children.Clear();
        FrameworkElement? first = null;
        for (var i = 0; i < next.Lines.Count; i++)
        {
            var row = Line(next.Lines[i], added.Contains(i));
            if (_host is not null) XRay.Unread(row);
            _lines.Children.Add(row);
            if (first is null && added.Contains(i)) first = row;
        }
        if (first is null) return;
        _lines.UpdateLayout();
        _scroll.ChangeView(null, Math.Max(0, first.TransformToVisual(_lines).TransformPoint(default).Y - 60), null, disableAnimation: !Motion.On);
    }

    private static FrameworkElement Line(TreeLine l, bool fresh)
    {
        var t = Text(13, Dim);
        t.FontFamily = Mono;
        t.TextWrapping = TextWrapping.NoWrap;
        t.TextTrimming = TextTrimming.CharacterEllipsis;
        t.Opacity = l.Hidden ? 0.5 : 1;
        void Add(string s, Brush b) => t.Inlines.Add(new Run { Text = s, Foreground = b });
        Add(l.Role, Role);
        if (l.Name.Length > 0) Add($" “{Short(l.Name)}”", Name);
        if (l.Value is not null) Add($" = {Short(l.Value)}", Value);
        if (l.Did.Length > 0) Add($"  [{l.Did}]", Plain);
        if (l.NeedsYes) Add("  needs your yes", Danger);
        if (l.Place.Length > 0) Add($"  {l.Place}", Dim);
        var row = new Grid { Padding = new Thickness(6 + Math.Min(l.Depth, 12) * 14, 1.5, 4, 1.5), CornerRadius = new CornerRadius(5) };
        if (fresh)
        {
            var glow = new Border { Background = Fresh, CornerRadius = new CornerRadius(5), Margin = new Thickness(-4, 0, 0, 0) };
            row.Children.Add(glow);
            if (Motion.On)
            {
                var fade = new DoubleAnimation { From = 1, To = 0.25, BeginTime = TimeSpan.FromSeconds(1.2), Duration = TimeSpan.FromSeconds(1.6) };
                Storyboard.SetTarget(fade, glow); Storyboard.SetTargetProperty(fade, "Opacity");
                var s = new Storyboard(); s.Children.Add(fade); s.Begin();
            }
        }
        row.Children.Add(t);
        return row;
    }

    private static string Short(string s) => (s = s.ReplaceLineEndings(" ")).Length > 60 ? s[..58] + "…" : s;
    private static SolidColorBrush Paint(byte r, byte g, byte b) => new(Color.FromArgb(255, r, g, b));
    private static TextBlock Text(double size, Brush brush, string text = "") => new() { Text = text, FontSize = size, Foreground = brush, TextWrapping = TextWrapping.Wrap };
}
