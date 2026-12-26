using System.Text.RegularExpressions;

namespace TelekinesisVoice.Core;

public enum WindowCommand { None, Show, Hide, Bring, Quit }

/// <summary>
/// Phrases that move the mail window around the desktop, or end the program. They never touch mail, so they are not actions of the
/// semantic model and do not pass its boundary. Only a whole phrase counts: dictated text can never match one.
/// </summary>
public static partial class WindowPhrases
{
    public static WindowCommand Resolve(string phrase)
    {
        var said = phrase.Trim().TrimEnd('.', '!', '?').ToLowerInvariant();
        if (QuitPattern().IsMatch(said)) return WindowCommand.Quit;
        var m = Pattern().Match(said);
        if (!m.Success) return WindowCommand.None;
        if (m.Groups["bring"].Success) return WindowCommand.Bring;
        return m.Groups["verb"].Value is "hide" or "close" or "put away" or "minimize" ? WindowCommand.Hide : WindowCommand.Show;
    }

    [GeneratedRegex(@"^(?:please\s+)?(?:(?<bring>bring)\s+(?:me\s+)?(?:(?:the|my)\s+)?(?:mail|email|emails)(?:\s+window)?(?:\s+(?:here|over here|to me))?|(?<verb>show|open|hide|close|put away|minimize)\s+(?:me\s+)?(?:(?:the|my)\s+)?(?:mail|email|emails)(?:\s+window)?)$")]
    private static partial Regex Pattern();

    [GeneratedRegex(@"^(?:please\s+)?(?:quit|exit|goodbye|good bye|(?:quit|exit|close|turn off|shut down)\s+(?:yourself|(?:the\s+)?(?:app|assistant|agent|program)|telekinesis(?:\s+voice)?))(?:\s+please)?$")]
    private static partial Regex QuitPattern();
}
