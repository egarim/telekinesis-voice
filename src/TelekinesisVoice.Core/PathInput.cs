namespace TelekinesisVoice.Core;

/// <summary>Where a pasted path leads: a folder to show, the file to choose in it, and what to say when it is not exactly there.</summary>
public sealed record PathTarget(string Folder, string? File, string? Notice)
{
    /// <summary>The path the way people write it: ~ for their own folder. <see cref="From"/> reads it back.</summary>
    public static string Short(string path, string home) =>
        path == home ? "~" : path.StartsWith(home.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar) ? "~" + path[home.TrimEnd(Path.DirectorySeparatorChar).Length..] : path;

    /// <summary>
    /// Takes a path the way people have it: with quotes around it, with ~, as a file:// address, with escaped spaces, of a
    /// folder or of a file. What does not exist leads to the closest folder that does, and says so.
    /// </summary>
    public static PathTarget? From(string pasted, string home, string current)
    {
        var text = pasted.Trim().Trim('"', '\'', '“', '”', '‘', '’', '`').Trim();
        text = text.Split('\n', '\r')[0].Trim();
        if (text.Length == 0) return null;
        if (Uri.TryCreate(text, UriKind.Absolute, out var uri) && uri.Scheme == "file" && text.StartsWith("file:", StringComparison.OrdinalIgnoreCase)) text = uri.LocalPath;
        if (text is "~" or "$HOME") text = home;
        else if (text.StartsWith("~/") || text.StartsWith("~\\")) text = Path.Combine(home, text[2..]);
        else if (text.StartsWith("$HOME/")) text = Path.Combine(home, text[6..]);

        string full;
        try { full = Path.GetFullPath(text, current); } catch (ArgumentException) { return new(current, null, "That is not a path."); }
        // A terminal writes "My\ Files"; only when the name as written is not there.
        if (Path.DirectorySeparatorChar == '/' && full.Contains('\\') && !Path.Exists(full)) full = full.Replace("\\", "");

        if (Directory.Exists(full)) return new(full, null, null);
        if (System.IO.File.Exists(full)) return new(Path.GetDirectoryName(full)!, full, null);
        var closest = Path.GetDirectoryName(full);
        while (closest is not null && !Directory.Exists(closest)) closest = Path.GetDirectoryName(closest);
        return new(closest ?? current, null, $"“{(closest is null ? full : Path.GetRelativePath(closest, full))}” is not there. This is the closest folder.");
    }
}
