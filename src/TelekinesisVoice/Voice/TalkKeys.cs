using System.Diagnostics;
using System.Numerics;
using System.Runtime.InteropServices;
using TelekinesisVoice.Core;

namespace TelekinesisVoice.Voice;

/// <summary>
/// The three physical keys (<see cref="KeyGestures"/>), whichever window has the focus. X11 only.
/// It asks the X server which keys are down right now and looks at four positions and how many are down: no key is
/// recorded, logged or kept. Positions, not letters, so it works in any layout. Once a gesture is recognised the
/// keyboard is grabbed until the keys are up, so they do not repeat into the focused window. What was typed in the
/// first moment still reaches it: this app takes it out of its own text boxes, but cannot from another program's.
/// </summary>
internal sealed class TalkKeys : IDisposable
{
    private const int KeyF = 41, KeyJ = 44, KeySpace = 65, KeyEscape = 9; // X11 key codes: evdev position + 8
    private readonly Action<KeyGesture> _gesture;
    private readonly Action<TalkKey> _held;
    private volatile bool _quit;

    private TalkKeys(Action<KeyGesture> gesture, Action<TalkKey> held) { _gesture = gesture; _held = held; }

    /// <summary>Null where there is no X display; Ctrl+Space and the buttons still work there. Calls back on its own thread.</summary>
    /// <param name="held">Which of the three are down, whenever that changes; the setup lights them up.</param>
    public static TalkKeys? Watch(Action<KeyGesture> gesture, Action<TalkKey> held)
    {
        if (!OperatingSystem.IsLinux() || string.IsNullOrEmpty(Environment.GetEnvironmentVariable("DISPLAY"))) return null;
        IntPtr display;
        try { display = XOpenDisplay(null); } catch (DllNotFoundException) { return null; }
        if (display == IntPtr.Zero) return null;
        var keys = new TalkKeys(gesture, held);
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
        var grabbed = false;
        var before = TalkKey.None;
        while (!_quit)
        {
            Thread.Sleep(20);
            XQueryKeymap(display, map);
            if (grabbed) XSync(display, 1); // drop the key events the grab sent here, unread
            var down = (Down(map, KeyF) ? TalkKey.F : 0) | (Down(map, KeyJ) ? TalkKey.J : 0) | (Down(map, KeySpace) ? TalkKey.Space : 0);
            if (down != before) _held(before = down);
            var count = 0;
            foreach (var b in map) count += BitOperations.PopCount(b);
            var gesture = gestures.Update(down, count == BitOperations.PopCount((uint)down), clock.Elapsed);
            if (gestures.Talking && Down(map, KeyEscape)) { gestures.End(); gesture = KeyGesture.TalkCancel; }
            if (gesture != KeyGesture.None)
            {
                if (!grabbed) grabbed = XGrabKeyboard(display, XDefaultRootWindow(display), 0, 1, 1, 0) == 0;
                _gesture(gesture);
            }
            // Kept until all are up: a key still held would start repeating into the focused window.
            if (grabbed && down == TalkKey.None) { XUngrabKeyboard(display, 0); XFlush(display); grabbed = false; }
        }
        XCloseDisplay(display); // also ends a grab
    }

    private static bool Down(byte[] map, int code) => (map[code / 8] & (1 << (code % 8))) != 0;

    private const string X11 = "libX11.so.6";
    [DllImport(X11)] private static extern IntPtr XOpenDisplay(string? name);
    [DllImport(X11)] private static extern int XCloseDisplay(IntPtr display);
    [DllImport(X11)] private static extern int XQueryKeymap(IntPtr display, byte[] keys);
    [DllImport(X11)] private static extern IntPtr XDefaultRootWindow(IntPtr display);
    [DllImport(X11)] private static extern int XGrabKeyboard(IntPtr display, IntPtr window, int ownerEvents, int pointerMode, int keyboardMode, nint time);
    [DllImport(X11)] private static extern int XUngrabKeyboard(IntPtr display, nint time);
    [DllImport(X11)] private static extern int XSync(IntPtr display, int discard);
    [DllImport(X11)] private static extern int XFlush(IntPtr display);
}
