namespace TelekinesisVoice.Core;

[Flags] public enum TalkKey { None = 0, F = 1, J = 2, Space = 4 }

public enum KeyGesture { None, TalkStart, TalkStop, TalkCancel, Yes, No, Where }

/// <summary>
/// The only physical controls: three keys a hand finds without looking. F and J have bumps, the thumb rests on Space.
/// Always two or more, held together with nothing else down, for a moment: typing never triggers one, and each key
/// alone keeps its normal job. F+J talks, Space with the right hand is yes, with the left is no. All three is always
/// "where am I", also in the middle of talking: then what was being said is thrown away.
/// </summary>
public sealed class KeyGestures
{
    public static readonly TimeSpan HoldFor = TimeSpan.FromMilliseconds(300), Longest = TimeSpan.FromSeconds(30);
    private TalkKey _last;
    private TimeSpan _since;
    private bool _spent;

    public bool Talking { get; private set; }

    /// <param name="down">Which of the three are down.</param>
    /// <param name="alone">No other key is down.</param>
    public KeyGesture Update(TalkKey down, bool alone, TimeSpan now)
    {
        if (Talking)
        {
            if (down.HasFlag(TalkKey.Space)) { End(); return KeyGesture.Where; }
            if (down != (TalkKey.F | TalkKey.J) || now - _since >= Longest) { End(); return KeyGesture.TalkStop; }
            return KeyGesture.None;
        }
        if (down == TalkKey.None) { _spent = false; _last = down; return KeyGesture.None; }
        if (_spent) return KeyGesture.None; // one gesture per press: all keys up before the next
        if (down != _last || !alone) { _last = down; _since = now; return KeyGesture.None; }
        if (now - _since < HoldFor) return KeyGesture.None;
        switch (down)
        {
            case TalkKey.F | TalkKey.J: Talking = true; _since = now; return KeyGesture.TalkStart;
            case TalkKey.Space | TalkKey.J: _spent = true; return KeyGesture.Yes;
            case TalkKey.Space | TalkKey.F: _spent = true; return KeyGesture.No;
            case TalkKey.F | TalkKey.J | TalkKey.Space: _spent = true; return KeyGesture.Where;
            default: return KeyGesture.None; // one key held alone is none of our business
        }
    }

    /// <summary>Ends talking from outside (Escape); the keys must all be let go before the next gesture.</summary>
    public void End() { Talking = false; _spent = true; }
}
