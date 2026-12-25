using System.Text.RegularExpressions;

namespace TelekinesisVoice.Core;

/// <summary>
/// The person's own speech service: a key and a region, in the environment or in one file that only they can read.
/// The key is never logged, shown or sent anywhere but to that service.
/// </summary>
public sealed partial record SpeechSettings(string Key, string Region, string? Voice = null)
{
    public static string DefaultFile => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config", "telekinesis-voice", "azure-speech.env");

    /// <summary>Printing the settings must not print the key.</summary>
    public override string ToString() => $"speech service in {Region}";

    public static SpeechSettings? Load(string file, Func<string, string?> environment)
    {
        var values = new Dictionary<string, string>();
        if (File.Exists(file))
            foreach (var line in File.ReadAllLines(file))
                if (line.Split('=', 2) is [var k, var v] && !line.TrimStart().StartsWith('#')) values[k.Trim()] = v.Trim().Trim('"');
        string? Get(string name) => environment(name) is { Length: > 0 } e ? e : values.GetValueOrDefault(name);
        return Get("AZURE_SPEECH_KEY") is { Length: > 0 } key && Get("AZURE_SPEECH_REGION") is { Length: > 0 } region ? new(key, region, Get("AZURE_SPEECH_VOICE")) : null;
    }

    /// <summary>What a person typed or pasted, or what is wrong with it. "East US" is the region eastus.</summary>
    public static (SpeechSettings? Settings, string? Problem) Read(string key, string region)
    {
        key = key.Trim(); region = region.Trim().Replace(" ", "").ToLowerInvariant();
        if (key.Length == 0) return (null, "Paste the key first.");
        if (!KeyShape().IsMatch(key)) return (null, "That does not look like a key. It is one long word of letters and digits.");
        if (!RegionShape().IsMatch(region)) return (null, "The region is one word, for example eastus or westeurope. It stands beside the key.");
        return (new(key, region), null);
    }

    /// <summary>Written so that only this person can read it, from the first moment. Other lines in the file stay.</summary>
    public void Save(string file)
    {
        var kept = File.Exists(file) ? File.ReadAllLines(file).Where(l => !Ours().IsMatch(l)) : [];
        var folder = Path.GetDirectoryName(file)!;
        var next = file + ".new";
        if (OperatingSystem.IsWindows()) Directory.CreateDirectory(folder);
        else Directory.CreateDirectory(folder, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        File.Delete(next);
        var how = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write };
        if (!OperatingSystem.IsWindows()) how.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        using (var w = new StreamWriter(next, how))
            foreach (var line in kept.Append($"AZURE_SPEECH_KEY={Key}").Append($"AZURE_SPEECH_REGION={Region}")) w.WriteLine(line);
        File.Move(next, file, overwrite: true);
    }

    [GeneratedRegex("^[A-Za-z0-9]{20,200}$")] private static partial Regex KeyShape();
    [GeneratedRegex("^[a-z][a-z0-9]{2,30}$")] private static partial Regex RegionShape(); // it becomes part of a web address
    [GeneratedRegex(@"^\s*AZURE_SPEECH_(KEY|REGION)\s*=")] private static partial Regex Ours();
}
