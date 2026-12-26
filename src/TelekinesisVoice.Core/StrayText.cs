namespace TelekinesisVoice.Core;

/// <summary>What the talk keys have typed into some text before it was clear that they are a gesture.</summary>
public static class StrayText
{
    /// <summary>Every text it can be: two keys that came down between two looks can have typed in either order.</summary>
    public static IReadOnlyList<string> After(IReadOnlyList<string> typed, TalkKey before, TalkKey down, Func<TalkKey, string> letter)
    {
        var soFar = before == TalkKey.None ? [""] : typed;
        var added = new[] { TalkKey.F, TalkKey.J, TalkKey.Space }.Where(k => down.HasFlag(k) && !before.HasFlag(k)).Select(letter).ToArray();
        return soFar.SelectMany(t => Orders(added).Select(o => t + o)).Distinct().ToList();
    }

    private static IEnumerable<string> Orders(string[] letters) => letters.Length == 0 ? [""] :
        letters.SelectMany((first, i) => Orders(letters.Where((_, n) => n != i).ToArray()).Select(rest => first + rest));
}
