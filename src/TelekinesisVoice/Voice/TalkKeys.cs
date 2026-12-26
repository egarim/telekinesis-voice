using System.Diagnostics;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text;
using TelekinesisVoice.Core;

namespace TelekinesisVoice.Voice;

/// <summary>
/// The three physical keys (<see cref="KeyGestures"/>), whichever window has the focus. X11 only.
/// It asks the X server which keys are down right now and looks at four positions and how many are down: no key is
/// recorded, logged or kept. Positions, not letters, so it works in any layout. Once a gesture is recognised the
/// keys stop repeating until they are up: not into the focused window, and not into a screen reader, which would say
/// "j, j, j" into the open microphone. The keyboard is not grabbed as a whole: the focused window would lose the focus,
/// and a screen reader would read it all again when it came back. What was typed in the
/// first moment still reaches it: this app takes it out of its own text boxes, and <see cref="StrayKeys"/> out of others.
/// </summary>
internal sealed class TalkKeys : IDisposable
{
    private const int KeyF = 41, KeyJ = 44, KeySpace = 65, KeyEscape = 9; // X11 key codes: evdev position + 8
    private readonly Action<KeyGesture> _gesture;
    private readonly Action<TalkKey> _held;
    private readonly Action<IReadOnlyList<string>, Task> _typed;
    private volatile bool _quit;

    private TalkKeys(Action<KeyGesture> gesture, Action<TalkKey> held, Action<IReadOnlyList<string>, Task> typed) { _gesture = gesture; _held = held; _typed = typed; }

    /// <summary>Null where there is no X display; Ctrl+Space and the buttons still work there. Calls back on its own thread.</summary>
    /// <param name="held">Which of the three are down, whenever that changes; the setup lights them up.</param>
    /// <param name="typed">Before the gesture: what its keys typed until now, in either order when they came together, and when they are up.</param>
    public static TalkKeys? Watch(Action<KeyGesture> gesture, Action<TalkKey> held, Action<IReadOnlyList<string>, Task> typed)
    {
        if (!OperatingSystem.IsLinux() || string.IsNullOrEmpty(Environment.GetEnvironmentVariable("DISPLAY"))) return null;
        IntPtr display;
        try { display = XOpenDisplay(null); } catch (DllNotFoundException) { return null; }
        if (display == IntPtr.Zero) return null;
        var keys = new TalkKeys(gesture, held, typed);
        new Thread(() => keys.Loop(display)) { IsBackground = true, Name = "talk keys" }.Start();
        return keys;
    }

    public void Dispose() => _quit = true;

    // The display connection belongs to this thread alone.
    private void Loop(IntPtr display)
    {
        var gestures = new KeyGestures();
        var map = new byte[32];
        var clock = Stopwatch.StartNew();
        var held = false;
        var usual = (Delay: 0u, Interval: 0u);
        var before = TalkKey.None;
        IReadOnlyList<string> typed = [""];
        var up = new TaskCompletionSource();
        while (!_quit)
        {
            Thread.Sleep(20);
            XQueryKeymap(display, map);
            if (held) XSync(display, 1); // drop the key events that came here, unread
            var down = (Down(map, KeyF) ? TalkKey.F : 0) | (Down(map, KeyJ) ? TalkKey.J : 0) | (Down(map, KeySpace) ? TalkKey.Space : 0);
            if (down != before)
            {
                if (!held) typed = StrayText.After(typed, before, down, k => Letter(display, k));
                _held(before = down);
            }
            var count = 0;
            foreach (var b in map) count += BitOperations.PopCount(b);
            var gesture = gestures.Update(down, count == BitOperations.PopCount((uint)down), clock.Elapsed);
            if (gestures.Talking && Down(map, KeyEscape)) { gestures.End(); gesture = KeyGesture.TalkCancel; }
            if (gesture != KeyGesture.None)
            {
                if (!held)
                {
                    held = true;
                    usual = Hold(display);
                    up = new(TaskCreationOptions.RunContinuationsAsynchronously);
                    _typed(typed, up.Task);
                }
                _gesture(gesture);
            }
            // Kept until all are up: a key still held would start repeating again.
            if (held && down == TalkKey.None) { Release(display, usual); held = false; }
            if (down == TalkKey.None) up.TrySetResult();
        }
        if (held) Release(display, usual);
        XCloseDisplay(display);
    }

    private static readonly int[] Ours = [KeyF, KeyJ, KeySpace, KeyEscape];

    /// <summary>
    /// No repeating, and what is pressed of ours from now on comes here and not to the focused window. X repeats only the
    /// key that was pressed last, so a tap on one that writes nothing ends it. Switching repeat off does not: that counts
    /// from the next press on. The slow rate is for a keyboard that does not care about the tap.
    /// </summary>
    private static (uint Delay, uint Interval) Hold(IntPtr display)
    {
        try { XTestFakeKeyEvent(display, NoKey, 1, 0); XTestFakeKeyEvent(display, NoKey, 0, 0); } catch (DllNotFoundException) { }
        if (XkbGetAutoRepeatRate(display, CoreKeyboard, out var delay, out var interval) != 0) XkbSetAutoRepeatRate(display, CoreKeyboard, delay, 60_000);
        foreach (var key in Ours) foreach (var locks in Locks) XGrabKey(display, key, locks, XDefaultRootWindow(display), 0, 1, 1);
        XFlush(display);
        return (delay, interval);
    }

    private static void Release(IntPtr display, (uint Delay, uint Interval) usual)
    {
        foreach (var key in Ours) foreach (var locks in Locks) XUngrabKey(display, key, locks, XDefaultRootWindow(display));
        if (usual.Interval > 0) XkbSetAutoRepeatRate(display, CoreKeyboard, usual.Delay, usual.Interval); // as the person had it
        XFlush(display);
    }

    /// <summary>What a key writes in the layout that is on now.</summary>
    private static string Letter(IntPtr display, TalkKey key)
    {
        var (code, usual) = key switch { TalkKey.F => (KeyF, "f"), TalkKey.J => (KeyJ, "j"), _ => (KeySpace, " ") };
        try
        {
            XkbGetState(display, CoreKeyboard, out var state);
            var rune = xkb_keysym_to_utf32((uint)XkbKeycodeToKeysym(display, (byte)code, state.Group, 0));
            return Rune.IsValid(rune) && rune > 0 ? new Rune(rune).ToString() : usual;
        }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException) { return usual; }
    }

    private static bool Down(byte[] map, int code) => (map[code / 8] & (1 << (code % 8))) != 0;

    [StructLayout(LayoutKind.Sequential, Size = 32)] private struct XkbState { public byte Group; } // only the first field is of interest

    private const string X11 = "libX11.so.6";
    [DllImport(X11)] private static extern int XkbGetState(IntPtr display, uint device, out XkbState state);
    [DllImport(X11)] private static extern nuint XkbKeycodeToKeysym(IntPtr display, byte code, uint group, uint level);
    [DllImport("libxkbcommon.so.0")] private static extern uint xkb_keysym_to_utf32(uint keysym);
    [DllImport(X11)] private static extern IntPtr XOpenDisplay(string? name);
    [DllImport(X11)] private static extern int XCloseDisplay(IntPtr display);
    [DllImport(X11)] private static extern int XQueryKeymap(IntPtr display, byte[] keys);
    [DllImport(X11)] private static extern IntPtr XDefaultRootWindow(IntPtr display);
    private static readonly uint[] Locks = [0, 1 << 1, 1 << 4, 1 << 1 | 1 << 4]; // alone, or with Caps Lock and Num Lock on; the desktop has Super+Space and the like
    private const uint CoreKeyboard = 0x100, NoKey = 248; // "unknown" on every Linux keyboard map: no letter, no name
    [DllImport(X11)] private static extern int XkbGetAutoRepeatRate(IntPtr display, uint device, out uint delay, out uint interval);
    [DllImport(X11)] private static extern int XkbSetAutoRepeatRate(IntPtr display, uint device, uint delay, uint interval);
    [DllImport("libXtst.so.6")] private static extern int XTestFakeKeyEvent(IntPtr display, uint key, int down, nuint delay);
    [DllImport(X11)] private static extern int XGrabKey(IntPtr display, int code, uint modifiers, IntPtr window, int ownerEvents, int pointerMode, int keyboardMode);
    [DllImport(X11)] private static extern int XUngrabKey(IntPtr display, int code, uint modifiers, IntPtr window);
    [DllImport(X11)] private static extern int XSync(IntPtr display, int discard);
    [DllImport(X11)] private static extern int XFlush(IntPtr display);
}
