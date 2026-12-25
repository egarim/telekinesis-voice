using System.Diagnostics;
using TelekinesisVoice.Core;

namespace TelekinesisVoice;

/// <summary>
/// Shows a file in Pathfinder the way a person would: pastes its path into the bar and presses Go, through Telekinesis
/// and the accessibility tree. The two apps share no code path, so the same would work with another explorer.
/// </summary>
internal static class Explorer
{
    private const string App = "Pathfinder";

    /// <summary>Null when the file is on screen; otherwise what went wrong, in words.</summary>
    public static async Task<string?> ShowAsync(string path, bool dark, CancellationToken stop = default)
    {
        if (OperatingSystem.IsBrowser()) return $"{Path.GetFileName(path)} is saved, but a web page cannot open the file explorer. On a computer I would show it to you there.";
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(stop);
        limit.CancelAfter(TimeSpan.FromSeconds(40));
        var typed = PathTarget.Short(path, Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
        try
        {
            if (!await DoAsync(limit.Token, "set-text", "Edit:Path", typed))
            {
                if (Program() is not { } program) return "I cannot find the file explorer.";
                var start = new ProcessStartInfo(Environment.ProcessPath is { } host && Path.GetFileNameWithoutExtension(host) == "dotnet" ? host : "dotnet") { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(program)! };
                start.ArgumentList.Add(program);
                start.ArgumentList.Add(dark ? "--theme=dark" : "--theme=light");
                Process.Start(start)?.Dispose();
                while (!await DoAsync(limit.Token, "set-text", "Edit:Path", typed)) await Task.Delay(400, limit.Token);
            }
            if (!await DoAsync(limit.Token, "invoke", "Button:Go to path")) return "The file explorer is open, but its Go button did not answer.";
            if (Directory.Exists(path)) return null;
            // Done is when the file is in the list on screen, not when the button was pressed.
            for (var i = 0; i < 10; i++)
            {
                if ((await RunAsync(limit.Token, "find", $"ListItem:{Path.GetFileName(path)}")).Output.Contains("\"Ref\"", StringComparison.Ordinal)) return null;
                await Task.Delay(200, limit.Token);
            }
            return "The file explorer is open, but I do not see the file in it.";
        }
        catch (OperationCanceledException) { return "The file explorer did not open."; }
        catch (System.ComponentModel.Win32Exception) { return "I cannot reach the file explorer: Telekinesis is not here."; }
    }

    private static async Task<bool> DoAsync(CancellationToken stop, params string[] command) => (await RunAsync(stop, [.. command, "--enable-actions"])).Worked;

    private static async Task<(bool Worked, string Output)> RunAsync(CancellationToken stop, params string[] command)
    {
        var start = TelekinesisEyes.Command([.. command, "--app", App]);
        using var p = Process.Start(start)!;
        _ = p.StandardError.ReadToEndAsync(stop);
        try
        {
            var output = await p.StandardOutput.ReadToEndAsync(stop);
            await p.WaitForExitAsync(stop);
            return (p.ExitCode == 0, output);
        }
        catch (OperationCanceledException) { try { p.Kill(); } catch (InvalidOperationException) { } throw; }
    }

    /// <summary>PATHFINDER, or the build beside this one.</summary>
    private static string? Program()
    {
        if (Environment.GetEnvironmentVariable("PATHFINDER") is { Length: > 0 } set) return File.Exists(set) ? set : null;
        var here = AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar);
        var beside = Path.Combine(here.Replace($"{Path.DirectorySeparatorChar}TelekinesisVoice{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", $"{Path.DirectorySeparatorChar}Pathfinder{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"), "Pathfinder.dll");
        return File.Exists(beside) ? beside : null;
    }
}
