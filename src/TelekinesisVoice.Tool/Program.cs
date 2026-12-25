// The `telekinesis-voice` command: starts the assistant and its helpers, and says plainly what is missing.
using System.Diagnostics;
using System.Runtime.InteropServices;
using TelekinesisVoice.Core;

var root = AppContext.BaseDirectory;
var app = Path.Combine(root, "app", "TelekinesisVoice.dll");
var explorer = Path.Combine(root, "app", "Pathfinder.dll");
var engine = Path.Combine(root, "engine", "Telekinesis.Cli.dll");
// The same .NET that runs this command: a tool can be started where `dotnet` is not on the PATH.
var host = Path.GetFullPath(Path.Combine(RuntimeEnvironment.GetRuntimeDirectory(), "..", "..", "..", OperatingSystem.IsWindows() ? "dotnet.exe" : "dotnet"));

return args.FirstOrDefault() switch
{
    "help" or "--help" or "-h" => Help(),
    "version" or "--version" => Version(),
    "doctor" => Doctor(),
    "engine" => Run(engine, args[1..], wait: true),
    "setup" => Start(["--setup", .. args[1..]]),
    "hood" => Start(["--hood", .. args[1..]]),
    "mascot" => Mascot(args[1..]),
    "files" => Ready() ? Run(explorer, args[1..], wait: false) : 1,
    "start" => Start(args[1..]),
    null => Start([]),
    var first when first.StartsWith("--") => Start(args),
    var unknown => Unknown(unknown),
};

int Help()
{
    Console.WriteLine("""
        telekinesis-voice                 start the assistant and the sample mail app
        telekinesis-voice --mascot=cat    start with another look: caret, cat, ghost, folder, toast, or your own
        telekinesis-voice setup           the voice, the three keys, the microphone and the look, step by step
        telekinesis-voice mascot add pizza ~/Pictures/pizza.png
                                          a mascot of your own; then say "Be the pizza"
        telekinesis-voice hood            start with a window that shows how it all works
        telekinesis-voice --theme=light   light or dark
        telekinesis-voice files [folder]  open the file explorer
        telekinesis-voice doctor          what works on this computer, and what is missing
        telekinesis-voice engine ...      the Telekinesis engine, for example:
                                          telekinesis-voice engine check --app "Telekinesis Voice"

        Three keys, found without looking (F and J have bumps):
          F + J hold, and talk      Space + J  yes      Space + F  no, stop, back
          all three                 where am I, and what can I say?

        Without a speech service you type instead.
        Everything runs on sample mail. Nothing is ever really sent.
        """);
    return 0;
}

int Mascot(string[] rest)
{
    var shelf = new MascotShelf(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config", "telekinesis-voice", "mascots"));
    if (rest is ["add", var name, var picture])
    {
        if (shelf.Add(name, picture) is { } problem) { Console.Error.WriteLine(problem); return 1; }
        Console.WriteLine($"Hello, {name}. Say \"Be the {name}\", or start with: telekinesis-voice --mascot={name}");
        Console.WriteLine($"The picture works best at 840 x 1000 with a transparent background. It is in {Path.Combine(shelf.Folder, name)}");
        return 0;
    }
    if (rest is [] or ["list"]) { Console.WriteLine(string.Join(Environment.NewLine, shelf.All().Select(m => m.Name))); return 0; }
    Console.Error.WriteLine("Use it like this: telekinesis-voice mascot add pizza ~/Pictures/pizza.png");
    return 2;
}

int Version()
{
    Console.WriteLine(FileVersionInfo.GetVersionInfo(typeof(Program).Assembly.Location).ProductVersion?.Split('+')[0]);
    return 0;
}

int Unknown(string word)
{
    Console.Error.WriteLine($"There is no command \"{word}\". Try: telekinesis-voice help");
    return 2;
}

int Start(string[] rest)
{
    if (!Ready()) return 1;
    var code = Run(app, rest, wait: false);
    if (code == 0) Console.WriteLine("Started. Hold F and J to talk, or type in the assistant. Something missing? telekinesis-voice doctor");
    return code;
}

bool Ready()
{
    if (!OperatingSystem.IsLinux()) { Console.Error.WriteLine("This preview runs on Linux only. Uno runs on Windows and macOS too, but the assistant has not been tried there."); return false; }
    if (Environment.GetEnvironmentVariable("DISPLAY") is not { Length: > 0 }) { Console.Error.WriteLine("No desktop was found (DISPLAY is empty). Start it from a terminal on your desktop."); return false; }
    // Uno describes its windows to other programs only while the desktop's accessibility is on. Lasts until you log out.
    if (Ask("busctl", "--user", "set-property", "org.a11y.Bus", "/org/a11y/bus", "org.a11y.Status", "IsEnabled", "b", "true") is null)
        Console.Error.WriteLine("Could not turn desktop accessibility on, so the X-ray and the explorer will not work. Is busctl (systemd) installed?");
    return true;
}

int Run(string dll, string[] rest, bool wait)
{
    if (!File.Exists(dll)) { Console.Error.WriteLine($"This package is incomplete: {dll} is missing."); return 1; }
    // A started app must outlive this command and its terminal; its messages go to a log.
    var log = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.Create), "telekinesis-voice", Path.GetFileNameWithoutExtension(dll) + ".log");
    var start = wait
        ? new ProcessStartInfo(host, [dll, .. rest])
        : new ProcessStartInfo("setsid", ["-f", "sh", "-c", "log=$1; shift; exec \"$@\" >\"$log\" 2>&1 </dev/null", "sh", log, host, dll, .. rest]) { WorkingDirectory = Path.GetDirectoryName(dll)! };
    if (!wait)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(log)!);
        start.Environment.TryAdd("TELEKINESIS", $"{host} {engine}");
        start.Environment.TryAdd("PATHFINDER", explorer);
    }
    try
    {
        using var process = Process.Start(start)!;
        process.WaitForExit();
        return process.ExitCode;
    }
    catch (System.ComponentModel.Win32Exception problem) { Console.Error.WriteLine($"Could not start {start.FileName}: {problem.Message}"); return 1; }
}

int Doctor()
{
    var must = true;
    void Say(bool ok, string what, string missing, bool needed = false)
    {
        Console.WriteLine($"{(ok ? "ok     " : needed ? "MISSING" : "without")}  {what}{(ok ? "" : ": " + missing)}");
        must &= ok || !needed;
    }
    Say(OperatingSystem.IsLinux(), "Linux", "this preview was only made for Linux", needed: true);
    Say(Environment.GetEnvironmentVariable("DISPLAY") is { Length: > 0 }, "a desktop to show windows on", "start this from your desktop", needed: true);
    Say(File.Exists(app) && File.Exists(explorer) && File.Exists(engine), "the apps and the engine", "this package is incomplete", needed: true);
    Say(Ask("busctl", "--user", "get-property", "org.a11y.Bus", "/org/a11y/bus", "org.a11y.Status", "IsEnabled") is not null, "desktop accessibility", "the X-ray and saving files need it", needed: true);
    Say(Environment.GetEnvironmentVariable("XDG_SESSION_TYPE") != "wayland", "an X11 desktop", "on Wayland the talk keys and the floating assistant are untested");
    Say(Ask("arecord", "-l")?.Contains("card ") == true, "a microphone", "type instead of talking (needs alsa-utils)");
    var azure = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config", "telekinesis-voice", "azure-speech.env");
    Say(File.Exists(azure) || Environment.GetEnvironmentVariable("AZURE_SPEECH_KEY") is { Length: > 0 }, "a speech service", $"type instead of talking, or run: telekinesis-voice setup");
    Say(Environment.GetEnvironmentVariable("TELEKINESIS_VOICE_MODEL") is { Length: > 0 }, "a language model on this computer", "simple phrases still work (set TELEKINESIS_VOICE_MODEL to the name of an Ollama model)");
    return must ? 0 : 1;
}

/// What a program answers, or null when it is not there or fails.
static string? Ask(string program, params string[] arguments)
{
    try
    {
        using var p = Process.Start(new ProcessStartInfo(program, arguments) { RedirectStandardOutput = true, RedirectStandardError = true })!;
        var errors = p.StandardError.ReadToEndAsync();
        var output = p.StandardOutput.ReadToEnd();
        p.WaitForExit();
        return p.ExitCode == 0 ? output : null;
    }
    catch (System.ComponentModel.Win32Exception) { return null; }
}
