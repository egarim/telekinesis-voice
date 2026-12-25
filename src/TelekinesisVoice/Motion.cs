using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;

namespace TelekinesisVoice;

/// <summary>Small movements that show what changed: rows leave and arrive, a page rises into place. None with --calm, or when the desktop asks for less movement.</summary>
internal static class Motion
{
    public static readonly bool On = !Environment.GetCommandLineArgs().Contains("--calm") && Wanted();

    /// <summary>In a browser things are simply there. The end of a fade can get lost, and then words stay invisible.</summary>
    private static readonly bool Still = OperatingSystem.IsBrowser();

    private static bool Wanted()
    {
        try { return new Windows.UI.ViewManagement.UISettings().AnimationsEnabled; }
        catch (Exception) { return true; } // not implemented on this platform
    }

    /// <summary>Starts with the next drawn frame. The change that caused the movement takes time to lay out, and a clock already running would skip it.</summary>
    /// <remarks>
    /// The shift is put on only then, too: Uno tells the accessibility tree where a control is while laying it out, so a
    /// control laid out already shifted would be reported beside its place for good.
    /// </remarks>
    private static void Start(Storyboard s, FrameworkElement e, TranslateTransform move)
    {
        var frames = 0;
        void Now(object? sender, object args)
        {
            if (++frames < 3) return; // the event comes before the layout of its own frame
            CompositionTarget.Rendering -= Now;
            e.RenderTransform = move;
            s.Begin();
        }
        CompositionTarget.Rendering += Now;
    }

    /// <summary>Fades in while moving the last few pixels to its place.</summary>
    public static void Arrive(FrameworkElement e, double fromX = 0, double fromY = 14, int delay = 0, double? growTo = null)
    {
        if (!On || Still) return;
        var move = new TranslateTransform { X = fromX, Y = fromY };
        e.Opacity = 0;
        var s = new Storyboard { BeginTime = TimeSpan.FromMilliseconds(delay) };
        Add(s, e, "Opacity", 0, 1, 300);
        if (fromX != 0) Add(s, move, "X", fromX, 0, 380);
        if (fromY != 0) Add(s, move, "Y", fromY, 0, 380);
        if (growTo is { } height) { e.Height = 0; Add(s, e, "Height", 0, height, 320); }
        s.Completed += (_, _) => { s.Stop(); e.Opacity = 1; e.RenderTransform = null; if (growTo is not null) e.Height = double.NaN; };
        Start(s, e, move);
    }

    /// <summary>Slides out and closes the gap, then calls <paramref name="gone"/>.</summary>
    public static void Leave(FrameworkElement e, int delay, Action gone)
    {
        if (!On || Still || e.ActualHeight < 1) { gone(); return; }
        var move = new TranslateTransform();
        e.MinHeight = 0;
        var s = new Storyboard { BeginTime = TimeSpan.FromMilliseconds(delay) };
        Add(s, e, "Opacity", 1, 0, 240);
        Add(s, move, "X", 0, -48, 300);
        Add(s, e, "Height", e.ActualHeight, 0, 380);
        s.Completed += (_, _) => { s.Stop(); e.Opacity = 0; e.Height = 0; gone(); };
        Start(s, e, move);
    }

    private static void Add(Storyboard s, DependencyObject target, string property, double from, double to, int ms)
    {
        var a = new DoubleAnimation { From = from, To = to, Duration = new Duration(TimeSpan.FromMilliseconds(ms)), EnableDependentAnimation = true, EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
        Storyboard.SetTarget(a, target);
        Storyboard.SetTargetProperty(a, property);
        s.Children.Add(a);
    }
}

/// <summary>Turns "these messages, in this order" into rows that leave and arrive, instead of a list drawn anew.</summary>
internal sealed class MovingList(ListView list, Func<string, ListViewItem> make, double rowHeight = 73)
{
    private readonly HashSet<ListViewItem> _leaving = new();

    public ListViewItem? Row(string? id) => list.Items.OfType<ListViewItem>().FirstOrDefault(i => (string)i.Tag == id && !_leaving.Contains(i));

    public void Show(IReadOnlyList<string> ids)
    {
        var first = list.Items.Count == 0;
        var step = 0;
        foreach (var row in list.Items.OfType<ListViewItem>().Where(i => !_leaving.Contains(i) && !ids.Contains((string)i.Tag)).ToList())
        {
            _leaving.Add(row);
            row.IsHitTestVisible = false;
            Motion.Leave(row, Math.Min(step++, 8) * 18, () => { list.Items.Remove(row); _leaving.Remove(row); });
        }
        step = 0;
        var at = 0;
        const int seen = 24; // rows below the window's edge need no movement
        foreach (var id in ids)
        {
            if (Row(id) is { } here) { at = list.Items.IndexOf(here) + 1; continue; }
            var row = make(id);
            list.Items.Insert(at++, row);
            if (step < seen) Motion.Arrive(row, fromX: first ? 0 : 28, fromY: first ? 18 : 0, delay: Math.Min(step++, 9) * (first ? 45 : 22), growTo: first ? null : rowHeight);
        }
    }
}
