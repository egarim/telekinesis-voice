using System.Runtime.InteropServices.JavaScript;
using System.Text.Json;

namespace TelekinesisVoice;

/// <summary>
/// In a browser there is no other program to look from outside. But Uno builds real page elements for screen readers,
/// and the X-ray reads those, not the app's own objects.
/// </summary>
internal static partial class WebTree
{
    private static readonly string NeedYes = Names();

    public static string? Read() => Tree(NeedYes);

    [JSImport("globalThis.telekinesisTree")]
    private static partial string? Tree(string needYes);

    /// <summary>The buttons that need a person, from the same file that Telekinesis reads on a desktop.</summary>
    private static string Names()
    {
        using var file = typeof(WebTree).Assembly.GetManifestResourceStream("telekinesis.medium.json");
        if (file is null) return "[]";
        using var doc = JsonDocument.Parse(file);
        var names = doc.RootElement.GetProperty("views").EnumerateObject().SelectMany(v => v.Value.GetProperty("elements").EnumerateArray())
            .Where(e => e.TryGetProperty("requiresConfirmation", out var yes) && yes.GetBoolean()).Select(e => e.GetProperty("name").GetString() ?? "");
        return $"[{string.Join(',', names.Select(n => $"\"{JsonEncodedText.Encode(n)}\""))}]";
    }
}
