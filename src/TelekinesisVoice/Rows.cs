using Microsoft.UI.Xaml.Media;
using TelekinesisVoice.Core;

namespace TelekinesisVoice;

/// <summary>One message as the list draws it.</summary>
public sealed record MessageRow(string Sender, string Subject, string Preview, string When, bool Unread)
{
    private static readonly uint[] Tints = { 0xFFB9CBFF, 0xFFFFC9BD, 0xFFBFE8C4, 0xFFFFDF9E, 0xFFD9CCFA };
    public string Initial => InitialOf(Sender);
    public Brush Tint => TintOf(Sender);

    public Visibility Dot => Unread ? Visibility.Visible : Visibility.Collapsed;
    public Windows.UI.Text.FontWeight Weight => Unread ? Microsoft.UI.Text.FontWeights.Bold : Microsoft.UI.Text.FontWeights.Normal;

    public static MessageRow From(Email e, bool unread) => new(e.Sender, e.Subject, e.Body, e.When, unread);
    public static string InitialOf(string name) => name.Length == 0 ? "?" : name[..1].ToUpperInvariant();

    /// <summary>The same sender always gets the same colour (a plain sum: string hash codes change per run).</summary>
    public static Brush TintOf(string name)
    {
        var c = Tints[name.Sum(ch => ch) % Tints.Length];
        return new SolidColorBrush(Windows.UI.Color.FromArgb(255, (byte)(c >> 16), (byte)(c >> 8), (byte)c));
    }
}

/// <summary>One log line in plain words: who asked, for what, and what came of it.</summary>
public sealed record ActivityRow(string What, string Result)
{
    public static ActivityRow From(LogEntry l)
    {
        var who = l.Source switch { Modality.Voice => "Said", Modality.Typed => "Typed", Modality.Agent => "Agent", Modality.Keys => "Keys", Modality.Visual => "Clicked", _ => l.Source.ToString() };
        var label = SemanticModel.Actions.GetValueOrDefault(l.Request.Action)?.Label ?? l.Request.Action;
        return new($"{who}: {label}", l.Status switch
        {
            Status.Ok => "done", Status.Announced => "answered", Status.Verified or Status.VerifiedSynthetic => "checked",
            Status.ConfirmationRequired => "asked first", Status.Cancelled => "cancelled", Status.Unavailable => "refused: not here",
            Status.NoConfirmation => "refused: not confirmed", Status.NotFound => "not found", Status.SelectionRequired => "nothing selected",
            Status.Unsaved => "draft not saved", Status.Boundary => "end of list", Status.Invalid => "incomplete", _ => l.Status,
        });
    }
}
