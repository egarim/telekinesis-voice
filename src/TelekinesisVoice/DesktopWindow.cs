using System.Runtime.InteropServices;
using Uno.UI.NativeElementHosting;
using Microsoft.UI.Xaml.Media;
using Uno.UI.Xaml;
using Windows.Graphics;

namespace TelekinesisVoice;

/// <summary>What a desktop companion needs from X11 that the window API does not offer. Elsewhere these do nothing.</summary>
internal static class DesktopWindow
{
    private const int ShapeInput = 2, ShapeSet = 0, ClientMessage = 33, SubstructureMask = (1 << 19) | (1 << 20);

    /// <summary>
    /// No frame, above other windows, on every workspace, not in the taskbar. The presenter's own calls are lost when
    /// made before the window is mapped, and a frame also makes GNOME paint the see-through part black.
    /// </summary>
    public static void Float(Window window) => With(window, (display, id) =>
    {
        var motif = XInternAtom(display, "_MOTIF_WM_HINTS", 0);
        XChangeProperty(display, id, motif, motif, 32, 0, new nint[] { 2 /* decorations are given */, 0, 0 /* none */, 0, 0 }, 5);
        foreach (var state in new[] { "_NET_WM_STATE_ABOVE", "_NET_WM_STATE_SKIP_TASKBAR", "_NET_WM_STATE_SKIP_PAGER", "_NET_WM_STATE_STICKY" })
        {
            var e = new XClientMessageEvent
            {
                type = ClientMessage, display = display, window = id, message_type = XInternAtom(display, "_NET_WM_STATE", 0), format = 32,
                l0 = 1 /* add */, l1 = XInternAtom(display, state, 0), l3 = 1 /* a normal application asks */,
            };
            XSendEvent(display, XDefaultRootWindow(display), 0, SubstructureMask, ref e);
        }
    });

    /// <summary>
    /// Uno puts a panel in the theme's background colour under a window's content, and paints it again whenever the
    /// desktop's theme is applied (also once shortly after the start). A window that must be see-through clears it.
    /// </summary>
    public static void SeeThrough(FrameworkElement content)
    {
        var clear = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
        for (var up = VisualTreeHelper.GetParent(content); up is not null; up = VisualTreeHelper.GetParent(up))
        {
            if (up is Panel panel) panel.Background = clear;
            else if (up is Border border) border.Background = clear;
            else if (up is Control control) control.Background = clear;
            else if (up is ContentPresenter presenter) presenter.Background = clear;
        }
    }

    /// <summary>
    /// Before the window is shown: not in the taskbar, so GNOME does not announce "X-ray is ready" for a window that
    /// comes up without a click. After it is shown the window manager owns this property, and <see cref="Float"/> asks it.
    /// </summary>
    public static void Unlisted(Window window) => With(window, (display, id) =>
        XChangeProperty(display, id, XInternAtom(display, "_NET_WM_STATE", 0), 4 /* atom */, 32, 0,
            new nint[] { XInternAtom(display, "_NET_WM_STATE_SKIP_TASKBAR", 0), XInternAtom(display, "_NET_WM_STATE_SKIP_PAGER", 0), XInternAtom(display, "_NET_WM_STATE_ABOVE", 0) }, 3));

    /// <summary>In front of the other windows that float.</summary>
    public static void Raise(Window window) => With(window, (display, id) => XRaiseWindow(display, id));

    /// <summary>The window that has the keyboard, for giving it back after opening one that should not take it.</summary>
    public static IntPtr Active()
    {
        if (!OperatingSystem.IsLinux()) return IntPtr.Zero;
        var display = XOpenDisplay(null);
        if (display == IntPtr.Zero) return IntPtr.Zero;
        try
        {
            var found = IntPtr.Zero;
            if (XGetWindowProperty(display, XDefaultRootWindow(display), XInternAtom(display, "_NET_ACTIVE_WINDOW", 0), 0, 1, 0, 0, out _, out _, out var count, out _, out var data) == 0 && data != IntPtr.Zero)
            {
                if (count > 0) found = Marshal.ReadIntPtr(data);
                XFree(data);
            }
            return found;
        }
        finally { XCloseDisplay(display); }
    }

    public static void Activate(IntPtr id)
    {
        if (id == IntPtr.Zero || !OperatingSystem.IsLinux()) return;
        var display = XOpenDisplay(null);
        if (display == IntPtr.Zero) return;
        try
        {
            var e = new XClientMessageEvent { type = ClientMessage, display = display, window = id, message_type = XInternAtom(display, "_NET_ACTIVE_WINDOW", 0), format = 32, l0 = 2 /* asked by a tool the person uses */ };
            XSendEvent(display, XDefaultRootWindow(display), 0, SubstructureMask, ref e);
            XFlush(display);
        }
        finally { XCloseDisplay(display); }
    }

    public static void AcceptClicksOnlyIn(Window window, IReadOnlyList<RectInt32> areas)
    {
        var rects = areas.Select(a => new XRectangle { x = (short)a.X, y = (short)a.Y, width = (ushort)a.Width, height = (ushort)a.Height }).ToArray();
        With(window, (display, id) => XShapeCombineRectangles(display, id, ShapeInput, 0, 0, rects, rects.Length, ShapeSet, 0));
    }

    /// <summary>The desktop without its panels and dock, as the window manager reports it; else a common screen size.</summary>
    public static RectInt32 WorkArea()
    {
        var area = new RectInt32 { Width = 1366, Height = 768 };
        if (!OperatingSystem.IsLinux()) return area;
        var display = XOpenDisplay(null);
        if (display == IntPtr.Zero) return area;
        try
        {
            // Format 32 properties arrive as C longs: x, y, width, height of the first workspace.
            if (XGetWindowProperty(display, XDefaultRootWindow(display), XInternAtom(display, "_NET_WORKAREA", 0), 0, 4, 0, 0, out _, out var format, out var count, out _, out var data) == 0 && data != IntPtr.Zero)
            {
                if (format == 32 && count >= 4)
                {
                    int At(int i) => (int)Marshal.ReadIntPtr(data, i * IntPtr.Size);
                    area = new RectInt32 { X = At(0), Y = At(1), Width = At(2), Height = At(3) };
                }
                XFree(data);
            }
        }
        finally { XCloseDisplay(display); }
        return area;
    }

    private static void With(Window window, Action<IntPtr, IntPtr> act)
    {
        if (window.GetNativeWindow() is not X11NativeWindow native) return;
        var display = XOpenDisplay(null);
        if (display == IntPtr.Zero) return;
        try { act(display, native.WindowId); XFlush(display); }
        finally { XCloseDisplay(display); }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct XRectangle { public short x, y; public ushort width, height; }

    // XEvent is a union of 24 longs; the padding keeps XSendEvent from reading past this struct.
    [StructLayout(LayoutKind.Sequential, Size = 192)]
    private struct XClientMessageEvent
    {
        public int type; public nuint serial; public int send_event; public IntPtr display, window, message_type; public int format;
        public nint l0, l1, l2, l3, l4;
    }

    private const string X11 = "libX11.so.6";
    [DllImport(X11)] private static extern IntPtr XOpenDisplay(string? name);
    [DllImport(X11)] private static extern int XCloseDisplay(IntPtr display);
    [DllImport(X11)] private static extern int XRaiseWindow(IntPtr display, IntPtr window);
    [DllImport(X11)] private static extern int XFlush(IntPtr display);
    [DllImport(X11)] private static extern IntPtr XDefaultRootWindow(IntPtr display);
    [DllImport(X11)] private static extern IntPtr XInternAtom(IntPtr display, string name, int onlyIfExists);
    [DllImport(X11)] private static extern int XSendEvent(IntPtr display, IntPtr window, int propagate, nint mask, ref XClientMessageEvent e);
    [DllImport(X11)] private static extern int XChangeProperty(IntPtr display, IntPtr window, IntPtr property, IntPtr type, int format, int mode, nint[] data, int count);
    [DllImport(X11)] private static extern int XFree(IntPtr data);
    [DllImport(X11)] private static extern int XGetWindowProperty(IntPtr display, IntPtr window, IntPtr property, nint offset, nint length, int delete, nint type, out IntPtr actualType, out int format, out nuint count, out nuint left, out IntPtr data);
    [DllImport("libXext.so.6")] private static extern void XShapeCombineRectangles(IntPtr display, IntPtr window, int kind, int x, int y, XRectangle[] rects, int count, int op, int ordering);
}
