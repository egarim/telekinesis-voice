using System.Text.Json;
using System.Text.RegularExpressions;

namespace TelekinesisVoice.Core;

/// <summary>One thing a screen reader or an agent can find: what it is, what it is called, and where it is on the screen.</summary>
public sealed record XRayItem(string Role, string Name, string? Value, double X, double Y, double Width, double Height, bool Control, bool NeedsYes, bool Selected)
{
    public bool Picture => Role == "Picture";

    /// <summary>A control nobody can ask for, or a picture nobody can be told about. The X-ray shows the gap instead of hiding it.</summary>
    public bool Nameless => (Control || Picture) && Name.Length == 0 && Role != "Writing";
}

/// <summary>
/// An application as its accessibility tree tells it, and nothing else: built only from what Telekinesis read, so what
/// is missing from the picture is missing for a blind person and for an agent too.
/// </summary>
public sealed record XRayPicture(string Title, double X, double Y, double Width, double Height, IReadOnlyList<XRayItem> Items)
{
    private const long Visible = 1 << 1, Selected = 1 << 4, Editable = 1 << 9, Offscreen = 1 << 11;

    private static readonly Dictionary<string, string> Controls = new()
    {
        ["push button"] = "Button", ["button"] = "Button", ["toggle button"] = "Switch", ["entry"] = "Text box", ["password text"] = "Password", ["list item"] = "Row",
        ["check box"] = "Check box", ["radio button"] = "Choice", ["combo box"] = "List", ["link"] = "Link", ["slider"] = "Slider", ["page tab"] = "Tab", ["menu"] = "Menu", ["menu item"] = "Menu item",
    };

    /// <summary>Reads the output of <c>telekinesis tree</c>; null when it holds no window with a place on the screen.</summary>
    public static XRayPicture? Read(string json)
    {
        using var doc = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = 1024 });
        if (!doc.RootElement.TryGetProperty("NativeRole", out _)) return null;
        var items = new List<XRayItem>();
        (string Name, double X, double Y, double W, double H)? window = null;

        void Walk(JsonElement e, bool inside, (double X, double Y, double W, double H)? view)
        {
            var native = Text(e, "NativeRole") ?? "";
            var states = e.TryGetProperty("States", out var s) ? s.GetInt64() : 0;
            var box = Box(e);
            // A list shows only its rows inside it; the one half scrolled away ends at the list's edge.
            if (view is { } v && box is { } whole)
            {
                double left = Math.Max(whole.X, v.X), top = Math.Max(whole.Y, v.Y), right = Math.Min(whole.X + whole.W, v.X + v.W), bottom = Math.Min(whole.Y + whole.H, v.Y + v.H);
                if (right - left < 2 || bottom - top < 2) return;
                box = (left, top, right - left, bottom - top);
            }
            if (native is "frame" or "window" or "dialog" && box is { } b) window ??= (Text(e, "Name") ?? "", b.X, b.Y, b.W, b.H);
            if (native != "application" && (states & Visible) == 0 || native == "scroll bar") return;

            var name = (Text(e, "Name") ?? "").Trim();
            var value = Text(e, "Text");
            var writing = native is "paragraph" or "text" && (states & Editable) != 0;
            var control = writing || Controls.ContainsKey(native);
            var children = e.TryGetProperty("Children", out var c) && c.ValueKind == JsonValueKind.Array ? c.EnumerateArray().ToList() : new();
            if (box is { } at && (states & Offscreen) == 0)
            {
                if (control)
                    items.Add(new(writing ? "Writing" : Controls[native], name, value, at.X, at.Y, at.W, at.H, true, e.TryGetProperty("RequiresConfirmation", out var yes) && yes.ValueKind == JsonValueKind.True, (states & Selected) != 0));
                else if (native == "image" && !inside && at is { W: >= 24, H: >= 24 })
                    items.Add(new("Picture", name, null, at.X, at.Y, at.W, at.H, false, false, false));
                // The words inside a button are the button's name already.
                else if (!inside && children.Count == 0 && native is "label" or "heading" or "paragraph" or "static" && (value ?? name).Trim() is { Length: > 0 } words && !inside)
                    items.Add(new(native == "heading" ? "Heading" : "Text", words, null, at.X, at.Y, at.W, at.H, false, false, false));
            }
            foreach (var child in children) Walk(child, inside || control, native is "list" or "scroll pane" or "viewport" && box is { W: > 0, H: > 0 } ? box : view);
        }

        Walk(doc.RootElement, false, null);
        if (window is not { } w) return null;
        // What is scrolled or laid out beyond the window's edge is not on the screen.
        var seen = items.Select(i =>
        {
            double left = Math.Max(i.X, w.X), top = Math.Max(i.Y, w.Y), right = Math.Min(i.X + i.Width, w.X + w.W), bottom = Math.Min(i.Y + i.Height, w.Y + w.H);
            return i with { X = left, Y = top, Width = right - left, Height = bottom - top };
        }).Where(i => i is { Width: > 3, Height: > 3 }).ToList();
        return new(w.Name, w.X, w.Y, w.W, w.H, seen);
    }

    /// <summary>The control that stands for an action of the mail, if it is in the picture.</summary>
    public XRayItem? For(ActionRequest r, Email? email) => r.Action switch
    {
        "select" or "next" or "previous" => email is null ? null : Named("Row", $"From {email.Sender}: {email.Subject}"),
        "open" => Named("Button", "Open message") ?? (email is null ? null : Named("Row", $"From {email.Sender}: {email.Subject}")),
        "search" => Named("Text box", "Search messages"), "compose" => Named("Button", "New message"),
        "reply" => Named("Button", "Reply"), "read" => Named("Button", "Read aloud"), "saveAttachment" => Named("Button", "Save attachment"), "archive" => Named("Button", "Archive"), "back" => Named("Button", "Back to inbox"),
        "setRecipient" => Named("Text box", "To"), "setBody" => Named("Text box", "Message text"),
        "saveDraft" => Named("Button", "Save as draft"), "requestSend" => Named("Button", "Send…"), "confirm" => Named("Button", "Confirm send"), "cancel" => Named("Button", "Discard draft"),
        _ => null,
    };

    private XRayItem? Named(string role, string name) => Items.FirstOrDefault(i => i.Role == role && (i.Name == name || i.Name == name + ", unread"));

    private static string? Text(JsonElement e, string property) => e.TryGetProperty(property, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    private static (double X, double Y, double W, double H)? Box(JsonElement e) =>
        e.TryGetProperty("Bounds", out var b) && b.ValueKind == JsonValueKind.Object
            ? (b.GetProperty("X").GetDouble(), b.GetProperty("Y").GetDouble(), b.GetProperty("Width").GetDouble(), b.GetProperty("Height").GetDouble()) : null;
}

/// <summary>What a phrase asks of the X-ray. Only whole phrases count, so dictated text is never one.</summary>
public static partial class XRayPhrases
{
    public sealed record Request(bool On, string? App);

    public static Request? Resolve(string phrase)
    {
        var m = Pattern().Match(EverydayPhrases.Unwrap(phrase).TrimEnd('.', '!', '?').ToLowerInvariant());
        if (!m.Success) return null;
        if (m.Groups["off"].Success) return new(false, null);
        var app = m.Groups["app"].Value;
        return new(true, app is "" or "mail" or "my mail" or "the mail" or "email" or "my email" ? null : app is "writer" or "word" or "the letter" or "the document" or "libreoffice" or "calc" ? "soffice" : app);
    }

    [GeneratedRegex(@"^(?:(?<off>(?:hide|close|stop|end|turn off)(?: the)? (?:x[- ]?ray|tree)|(?:x[- ]?ray|tree) off|(?:show|go back to)(?: me)? the (?:normal|real) (?:screen|window))|(?:(?:show|open|start|turn on)(?: me)? )?(?:the |an? )?(?:x[- ]?ray|accessibility tree|visual tree)(?: vision| view| on)?(?: (?:of|in|for) (?<app>[\p{L} ]{3,30}))?|(?:show me )?what (?:do you|you|does an agent|an agent|the agent)(?: can)? sees?(?: in (?<app>[\p{L} ]{3,30}))?)$")]
    private static partial Regex Pattern();
}
