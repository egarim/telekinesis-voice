using Microsoft.UI.Xaml.Media;
using TelekinesisVoice.Controls;
using TelekinesisVoice.Core;

namespace TelekinesisVoice;

/// <summary>Design sheet (--mascot-sheet): each mood on its stage colour, labelled. No workspace, voice or agent runs here.</summary>
public sealed partial class MascotSheet : Page
{
    public MascotSheet()
    {
        if (Environment.GetCommandLineArgs().Contains("--theme=dark")) RequestedTheme = ElementTheme.Dark;
        var dark = RequestedTheme == ElementTheme.Dark;
        var stages = (ResourceDictionary)Application.Current.Resources.MergedDictionaries[2].ThemeDictionaries[dark ? "Default" : "Light"];
        var grid = new Grid { Padding = new Thickness(24), ColumnSpacing = 16, RowSpacing = 16 };
        var all = Environment.GetCommandLineArgs().Contains("--all");
        var cards = all
            ? new[] { AssistantMood.Idle, AssistantMood.Happy }.SelectMany(m => Enum.GetValues<MascotKind>().Select(k => (Mood: m, Kind: k, Name: k.ToString()))).ToList()
            : Enum.GetValues<AssistantMood>().Select(m => (Mood: m, Kind: MascotKind.Caret, Name: m.ToString())).ToList();
        var across = all ? 5 : 4;
        for (var c = 0; c < across; c++) grid.ColumnDefinitions.Add(new ColumnDefinition());
        for (var r = 0; r < 2; r++) grid.RowDefinitions.Add(new RowDefinition());
        foreach (var ((mood, kind, name), i) in cards.Select((c, i) => (c, i)))
        {
            var card = new Border
            {
                CornerRadius = new CornerRadius(20), Padding = new Thickness(18), Background = (Brush)stages[$"Stage{mood}Brush"],
                Child = new StackPanel
                {
                    Spacing = 14, VerticalAlignment = VerticalAlignment.Center,
                    Children =
                    {
                        new Mascot { Mood = mood, Kind = kind, Height = 240 },
                        new TextBlock { Text = name, FontSize = 20, HorizontalAlignment = HorizontalAlignment.Center, Foreground = (Brush)stages["StageInkBrush"] },
                    },
                },
            };
            Grid.SetColumn(card, i % across); Grid.SetRow(card, i / across);
            grid.Children.Add(card);
        }
        Content = grid;
    }
}
