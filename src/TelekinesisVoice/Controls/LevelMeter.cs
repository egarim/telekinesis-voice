using Microsoft.UI.Xaml.Media;

namespace TelekinesisVoice.Controls;

/// <summary>The last moments of the microphone as moving bars. It draws only levels it was given: no sound, no movement.</summary>
public sealed partial class LevelMeter : UserControl
{
    private const int Count = 15;
    private const double Tallest = 28, Shortest = 4;
    private readonly Border[] _bars = new Border[Count];
    private readonly double[] _levels = new double[Count];

    public LevelMeter()
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, Height = Tallest };
        for (var i = 0; i < Count; i++)
            row.Children.Add(_bars[i] = new Border { Width = 6, Height = Shortest, CornerRadius = new CornerRadius(3), VerticalAlignment = VerticalAlignment.Center, Background = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 0xF2, 0x60, 0x4B)) });
        Content = row;
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetAccessibilityView(this, Microsoft.UI.Xaml.Automation.Peers.AccessibilityView.Raw);
    }

    public void Add(double level)
    {
        Array.Copy(_levels, 1, _levels, 0, Count - 1);
        _levels[^1] = level;
        for (var i = 0; i < Count; i++) _bars[i].Height = Shortest + (Tallest - Shortest) * _levels[i];
    }

    public void Clear() { Array.Clear(_levels); foreach (var b in _bars) b.Height = Shortest; }
}
