namespace TelekinesisVoice;

/// <summary>In a browser everything is in one page: what is a window on a desktop lies on top of the page there.</summary>
internal static class OnePage
{
    public static void Lay(FrameworkElement sheet, Panel host)
    {
        if (host is Grid grid)
        {
            Grid.SetColumnSpan(sheet, Math.Max(1, grid.ColumnDefinitions.Count));
            Grid.SetRowSpan(sheet, Math.Max(1, grid.RowDefinitions.Count));
            sheet.Margin = new Thickness(-grid.Padding.Left, -grid.Padding.Top, -grid.Padding.Right, -grid.Padding.Bottom);
        }
        Canvas.SetZIndex(sheet, 10);
        host.Children.Add(sheet);
    }
}
