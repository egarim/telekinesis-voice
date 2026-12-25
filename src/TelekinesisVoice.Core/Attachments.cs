using System.Text;
using System.Text.RegularExpressions;

namespace TelekinesisVoice.Core;

/// <summary>A file that came with a message: words, or a file packed into this library.</summary>
public sealed record Attachment(string Name, string? Words = null, string? Packed = null)
{
    public byte[] Bytes()
    {
        if (Packed is null) return Encoding.UTF8.GetBytes(Words ?? "");
        using var from = typeof(Attachment).Assembly.GetManifestResourceStream(Packed) ?? throw new InvalidOperationException($"{Packed} is not in this build.");
        using var to = new MemoryStream();
        from.CopyTo(to);
        return to.ToArray();
    }
}

/// <summary>Where saved attachments go.</summary>
public interface IFileStore
{
    /// <summary>Writes a new file and returns its path, or null when it could not be written.</summary>
    string? Add(string name, byte[] content);
}

public sealed class NoFiles : IFileStore { public string? Add(string name, byte[] content) => null; }

/// <summary>
/// One folder. The name comes from whoever wrote the message, so it is only ever a name: it cannot point somewhere else,
/// hide the file, or replace one that is there.
/// </summary>
public sealed class FolderFileStore(string folder) : IFileStore
{
    public string? Add(string name, byte[] content)
    {
        name = SafeName(name);
        try
        {
            Directory.CreateDirectory(folder);
            for (var n = 1; n < 1000; n++)
            {
                var path = Path.Combine(folder, n == 1 ? name : $"{Path.GetFileNameWithoutExtension(name)} ({n}){Path.GetExtension(name)}");
                try
                {
                    using (var f = new FileStream(path, FileMode.CreateNew, FileAccess.Write)) f.Write(content);
                }
                catch (IOException) when (File.Exists(path))
                {
                    if (File.ReadAllBytes(path).AsSpan().SequenceEqual(content)) return path; // saved before: the same file, not a second one
                    continue;
                }
                return File.ReadAllBytes(path).AsSpan().SequenceEqual(content) ? path : null; // read back, not assumed
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        return null;
    }

    public static string SafeName(string name)
    {
        name = name.Replace('\\', '/').Split('/')[^1];
        name = new string(name.Select(c => char.IsControl(c) || "<>:\"|?*".Contains(c) ? '_' : c).ToArray()).Trim().TrimStart('.').TrimEnd('.', ' ');
        if (name.Length > 120) name = name[..100] + (Path.GetExtension(name) is { Length: < 12 } end ? end : "");
        return name.Length == 0 ? "attachment" : name;
    }
}

/// <summary>
/// "Save the photo and show me where it is." Showing a file is not a mail action: it opens the file explorer, so it is
/// taken off here and the rest goes the usual way. Whole phrases only.
/// </summary>
public static partial class ShowPhrases
{
    /// <summary>Null when nothing is to be shown. <c>First</c> is what to do before that, empty when there is nothing.</summary>
    public static string? Resolve(string phrase)
    {
        var said = phrase.Trim().TrimEnd('.', '!', '?');
        if (Only().IsMatch(said)) return "";
        return Then().Match(said) is { Success: true } m ? m.Groups["first"].Value.TrimEnd(',', ' ') : null;
    }

    private const string What = @"(?:it|me|that|them|(?:the|that|this|my)\s+(?:file|files|folder|photo|picture|attachment|document|downloads))";
    private const string Where = @"\s+(?:in|with|on)\s+(?:the\s+|my\s+)?(?:file\s+)?(?:explorer|pathfinder|folder|files|file\s+manager)";

    [GeneratedRegex(@"^(?:(?:please|now|and|can you|could you)\s+)*(?:(?:show|open)\s+(?:me\s+)?" + What + Where + @"|(?:show me |tell me )?where\s+(?:is|did you put)\s+" + What + @"|(?:show me )?where\s+" + What + @"\s+is|open\s+(?:the\s+|my\s+)?(?:file\s+)?(?:explorer|pathfinder|downloads|files)|show\s+(?:me\s+)?(?:the\s+)?(?:file|folder|downloads))$", RegexOptions.IgnoreCase)]
    private static partial Regex Only();

    [GeneratedRegex(@"^(?<first>(?:(?:please|now|can you|could you)\s+)*(?:save|download|keep|store|get)\b.*?),?\s+(?:and|then|and then)\s+(?:show|open|tell)\s+(?:(?:me\s+)?" + What + @"(?:" + Where + @")?|me(?:\s+where(?:\s+it\s+is)?)?|where\s+it\s+is)(?:\s+to\s+me)?$", RegexOptions.IgnoreCase)]
    private static partial Regex Then();
}
