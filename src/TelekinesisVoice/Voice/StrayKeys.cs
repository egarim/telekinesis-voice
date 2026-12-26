using System.Diagnostics;
using System.Runtime.InteropServices;

namespace TelekinesisVoice.Voice;

/// <summary>
/// The talk keys are letters, and their first moment goes to the program that has the keyboard. This takes them out of
/// its text again. Telekinesis looks at the text before the cursor first: when it is not exactly these letters, nothing
/// is touched. The text itself is not read into this program.
/// </summary>
internal static class StrayKeys
{
    private const int KeyBackspace = 22; // X11 key code

    /// <param name="typed">What the keys may have typed; all of one length.</param>
    /// <param name="released">Done when the keys are up, and typing goes to the other program again.</param>
    public static async Task TakeBackAsync(IReadOnlyList<string> typed, Task released)
    {
        if (typed.Count == 0) return;
        try
        {
            if (await AskAsync(typed, look: false)) return;
            // Again when the keys are up: a browser needs a moment to tell what was typed. It also does not let others
            // edit its text, so there it is Backspace, and only while the letters are still what stands before the cursor.
            await released;
            if (await AskAsync(typed, look: false)) return;
            if (await AskAsync(typed, look: true)) Backspace(typed[0].Length);
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or IOException or DllNotFoundException) { } // no Telekinesis: the letters stay
    }

    private static async Task<bool> AskAsync(IReadOnlyList<string> typed, bool look)
    {
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(4));
        using var p = Process.Start(TelekinesisEyes.Command(["take-back", .. typed, "--enable-actions", .. look ? new[] { "--check" } : []]))!;
        p.StandardInput.Close();
        try
        {
            await Task.WhenAll(p.StandardOutput.ReadToEndAsync(limit.Token), p.StandardError.ReadToEndAsync(limit.Token));
            await p.WaitForExitAsync(limit.Token);
            return p.ExitCode == 0;
        }
        catch (OperationCanceledException) { try { p.Kill(); } catch (InvalidOperationException) { } return false; }
    }

    private static void Backspace(int times)
    {
        var display = XOpenDisplay(null);
        if (display == IntPtr.Zero) return;
        for (var i = 0; i < times; i++) { XTestFakeKeyEvent(display, KeyBackspace, 1, 0); XTestFakeKeyEvent(display, KeyBackspace, 0, 0); }
        XCloseDisplay(display); // also sends them
    }

    [DllImport("libX11.so.6")] private static extern IntPtr XOpenDisplay(string? name);
    [DllImport("libX11.so.6")] private static extern int XCloseDisplay(IntPtr display);
    [DllImport("libXtst.so.6")] private static extern int XTestFakeKeyEvent(IntPtr display, uint key, int down, nuint delay);
}
