using System.Diagnostics;
using System.Globalization;
using System.Text;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using TelekinesisVoice;
using TelekinesisVoice.Core;
using Windows.ApplicationModel.DataTransfer;
using Windows.System;

namespace Pathfinder;

public sealed record FileRow(string Name, string Glyph, Brush Tint, string Size, string When);

/// <summary>A folder, a place to paste a path, and a look at the chosen file. It changes nothing on the disk.</summary>
public sealed partial class MainPage : Page
{
    private const int Most = 2000;
    private static readonly string Home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    private static readonly HashSet<string> Pictures = new(StringComparer.OrdinalIgnoreCase) { ".png", ".jpg", ".jpeg", ".gif", ".bmp", ".webp" };

    private readonly OnScreen _onScreen;
    private readonly Stack<string> _back = new();
    private readonly DispatcherTimer _changed = new() { Interval = TimeSpan.FromMilliseconds(250) };
    private readonly Dictionary<string, FileSystemInfo> _entries = new();
    private MovingList _list = null!;
    private FileSystemWatcher? _watch;
    private string _folder = "";
    private string? _chosen;
    private bool _listing;

    public MainPage(string? start)
    {
        InitializeComponent();
        if (Environment.GetCommandLineArgs().Contains("--theme=light")) RequestedTheme = ElementTheme.Light;
        if (Environment.GetCommandLineArgs().Contains("--theme=dark")) RequestedTheme = ElementTheme.Dark;
        _onScreen = new OnScreen(NoneChosen, Details, WordsView, Picture, OpenButton);
        _list = new MovingList(Files, NewRow, rowHeight: 50);
        _changed.Tick += (_, _) => { _changed.Stop(); List(); };
        FillPlaces();
        Go(start ?? Home, remember: false);
    }

    // ---- Where ----

    private void FillPlaces()
    {
        void Add(string name, string glyph, string path)
        {
            if (!Directory.Exists(path)) return;
            var b = new Button
            {
                HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left, Style = (Style)Application.Current.Resources["TextButtonStyle"],
                Content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12, Children = { new FontIcon { Glyph = glyph, FontSize = 16 }, new TextBlock { Text = name, FontSize = 15 } } },
            };
            AutomationProperties.SetName(b, name);
            b.Click += (_, _) => Go(path);
            Places.Children.Add(b);
        }
        Add("Home", "\uE80F", Home);
        Add("Desktop", "\uE7F4", Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory));
        Add("Documents", "\uE8A5", Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments) is var docs && docs != Home ? docs : Path.Combine(Home, "Documents"));
        Add("Downloads", "\uE896", Path.Combine(Home, "Downloads"));
        Add("Pictures", "\uE91B", Environment.GetFolderPath(Environment.SpecialFolder.MyPictures));
        Add("Computer", "\uE977", Path.GetPathRoot(Home) ?? "/");
    }

    private void Go(string pasted, bool remember = true)
    {
        if (PathTarget.From(pasted, Home, _folder.Length > 0 ? _folder : Home) is not { } to) { PathBox.Text = PathTarget.Short(_folder, Home); return; }
        if (to.Folder != _folder)
        {
            if (remember && _folder.Length > 0) _back.Push(_folder);
            _folder = to.Folder;
            _entries.Clear();
            Files.Items.Clear();
            _list = new MovingList(Files, NewRow, rowHeight: 50); // another folder: its rows arrive together
            Watch();
        }
        _chosen = to.File;
        List(to.Notice);
    }

    private void Watch()
    {
        _watch?.Dispose();
        _watch = null;
        try
        {
            _watch = new FileSystemWatcher(_folder) { NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.Size | NotifyFilters.LastWrite };
            void Soon() => DispatcherQueue.TryEnqueue(() => { _changed.Stop(); _changed.Start(); });
            _watch.Created += (_, _) => Soon(); _watch.Deleted += (_, _) => Soon(); _watch.Renamed += (_, _) => Soon(); _watch.Changed += (_, _) => Soon();
            _watch.EnableRaisingEvents = true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException) { } // still shown, only not live
    }

    // ---- The list ----

    private void List(string? notice = null)
    {
        List<FileSystemInfo> all;
        try
        {
            all = new DirectoryInfo(_folder).EnumerateFileSystemInfos("*", new EnumerationOptions { IgnoreInaccessible = true, AttributesToSkip = System.IO.FileAttributes.System })
                .Where(f => !f.Name.StartsWith('.') || f.FullName == _chosen)
                .OrderBy(f => f is FileInfo).ThenBy(f => f.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { all = new(); notice = "This folder does not let me look inside."; }

        var shown = all.Take(Most).ToList();
        _listing = true;
        try
        {
            foreach (var f in shown)
            {
                var known = _entries.TryGetValue(f.FullName, out var old) && Same(old, f);
                _entries[f.FullName] = f;
                if (!known && _list.Row(f.FullName) is { } row) Fill(row, f);
            }
            _list.Show(shown.Select(f => f.FullName).ToList());
            var chosen = _list.Row(_chosen);
            Files.SelectedItem = chosen;
            if (chosen is null) _chosen = null;
            else Files.ScrollIntoView(chosen);
        }
        finally { _listing = false; }

        var folders = all.Count(f => f is DirectoryInfo);
        FolderName.Text = _folder == Home ? "Home" : Path.GetFileName(_folder) is { Length: > 0 } name ? name : _folder;
        Status.Text = notice ?? (all.Count == 0 ? "This folder is empty." : $"{Count(folders, "folder")}, {Count(all.Count - folders, "file")}{(all.Count > Most ? $"; the first {Most} are shown" : "")}");
        BackButton.IsEnabled = _back.Count > 0;
        UpButton.IsEnabled = Path.GetDirectoryName(_folder) is not null;
        ShowChosen();
    }

    private static bool Same(FileSystemInfo a, FileSystemInfo b) => a.LastWriteTimeUtc == b.LastWriteTimeUtc && (a as FileInfo)?.Length == (b as FileInfo)?.Length;

    private static string Count(int n, string what) => n == 1 ? $"1 {what}" : $"{n} {what}s";

    private ListViewItem NewRow(string path)
    {
        var row = new MessageItem { Tag = path, ContentTemplate = (DataTemplate)Resources["FileRow"], HorizontalContentAlignment = HorizontalAlignment.Stretch, Padding = new Thickness(0), CornerRadius = new CornerRadius(14) };
        Fill(row, _entries[path]);
        return row;
    }

    private static void Fill(ListViewItem row, FileSystemInfo f)
    {
        var (glyph, tint, kind) = Kind(f);
        row.Content = new FileRow(f.Name, glyph, tint, f is FileInfo file ? Size(file.Length) : "", When(f.LastWriteTime));
        AutomationProperties.SetName(row, $"{kind}: {f.Name}");
    }

    private static (string Glyph, Brush Tint, string Kind) Kind(FileSystemInfo f)
    {
        static Brush Rgb(byte r, byte g, byte b) => new SolidColorBrush(Windows.UI.Color.FromArgb(255, r, g, b));
        if (f is DirectoryInfo) return ("\uE8B7", Rgb(0xB9, 0xCB, 0xFF), "Folder");
        var type = f.Extension.ToLowerInvariant();
        if (Pictures.Contains(type) || type == ".svg") return ("\uE91B", Rgb(0xFF, 0xCB, 0xBD), "Picture");
        return type switch
        {
            ".mp3" or ".wav" or ".ogg" or ".m4a" or ".flac" => ("\uE8D6", Rgb(0xDC, 0xCD, 0xFA), "Sound"),
            ".mp4" or ".mkv" or ".mov" or ".webm" => ("\uE714", Rgb(0xDC, 0xCD, 0xFA), "Video"),
            ".pdf" or ".doc" or ".docx" or ".odt" or ".txt" or ".md" => ("\uE8A5", Rgb(0xC3, 0xEA, 0xC6), "Document"),
            _ => ("\uE7C3", Rgb(0xDD, 0xE3, 0xF0), "File"),
        };
    }

    private static string Size(long bytes) => bytes < 1000 ? $"{bytes} bytes" : bytes < 1_000_000 ? $"{bytes / 1000.0:0.#} KB" : bytes < 1_000_000_000 ? $"{bytes / 1e6:0.#} MB" : $"{bytes / 1e9:0.#} GB";

    private static string When(DateTime t) => t.Date == DateTime.Today ? t.ToString("HH:mm", CultureInfo.InvariantCulture) : t.Date == DateTime.Today.AddDays(-1) ? "Yesterday" : t.ToString("d MMM yyyy", CultureInfo.InvariantCulture);

    // ---- The chosen file ----

    private void ShowChosen()
    {
        var f = _chosen is null ? null : _entries.GetValueOrDefault(_chosen);
        PathBox.Text = PathTarget.Short(f?.FullName ?? _folder, Home);
        _onScreen.Show(NoneChosen, f is null);
        _onScreen.Show(Details, f is not null);
        if (f is null) return;
        var (_, _, kind) = Kind(f);
        ChosenName.Text = f.Name;
        ChosenFacts.Text = f is FileInfo file ? $"{kind}, {Size(file.Length)}, {When(f.LastWriteTime)}" : $"{kind}, {When(f.LastWriteTime)}";
        AutomationProperties.SetName(OpenButton, f is DirectoryInfo ? "Open folder" : "Open file");
        OpenButton.Content = f is DirectoryInfo ? "Open folder" : "Open";

        var picture = f is FileInfo { Length: < 40_000_000 } && Pictures.Contains(f.Extension);
        var words = !picture && f is FileInfo plain ? Beginning(plain) : null;
        _onScreen.Show(Picture, picture);
        _onScreen.Show(WordsView, words is not null);
        Words.Text = words ?? "";
        Picture.Source = picture ? new BitmapImage(new Uri(f.FullName)) : null;
        AutomationProperties.SetName(Picture, $"Preview of {f.Name}");
    }

    /// <summary>The first lines of a text file; null when it is not text.</summary>
    private static string? Beginning(FileInfo f)
    {
        try
        {
            using var s = f.Open(FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            var bytes = new byte[4000];
            var n = s.ReadAtLeast(bytes, bytes.Length, throwOnEndOfStream: false);
            if (n == 0 || bytes.AsSpan(0, n).Contains((byte)0)) return null;
            var text = Encoding.UTF8.GetString(bytes, 0, n);
            return text.Count(c => c == '\uFFFD') > 3 ? null : text.TrimEnd('\uFFFD');
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return null; }
    }

    private void Open()
    {
        if (_chosen is null || !_entries.TryGetValue(_chosen, out var f)) return;
        if (f is DirectoryInfo) { Go(f.FullName); return; }
        // Double-clicking a program must not run it: the desktop decides which application shows a file.
        try
        {
            var opener = OperatingSystem.IsMacOS() ? "open" : OperatingSystem.IsWindows() ? "explorer" : "xdg-open";
            Process.Start(new ProcessStartInfo(opener) { UseShellExecute = false, ArgumentList = { f.FullName } })?.Dispose();
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or IOException) { Status.Text = "No application opened it."; }
    }

    // ---- Hands ----

    private void OnChosen(object s, SelectionChangedEventArgs e)
    {
        if (_listing) return;
        _chosen = (Files.SelectedItem as ListViewItem)?.Tag as string;
        ShowChosen();
    }

    private void OnDoubleTapped(object s, DoubleTappedRoutedEventArgs e) => Open();
    private void OnOpen(object s, RoutedEventArgs e) => Open();
    private void OnListKey(object s, KeyRoutedEventArgs e)
    {
        if (e.Key == VirtualKey.Enter) { e.Handled = true; Open(); }
        else if (e.Key == VirtualKey.Back) { e.Handled = true; Up(); }
    }

    private void OnPathKey(object s, KeyRoutedEventArgs e)
    {
        if (e.Key == VirtualKey.Enter) { e.Handled = true; Go(PathBox.Text); }
        else if (e.Key == VirtualKey.Escape) { e.Handled = true; PathBox.Text = PathTarget.Short(_chosen ?? _folder, Home); }
    }

    // Everything is selected on arrival, so a paste replaces the old path.
    private void OnPathFocus(object s, RoutedEventArgs e) => DispatcherQueue.TryEnqueue(PathBox.SelectAll);

    public event Action? Sent;
    private void OnGo(object s, RoutedEventArgs e) { Go(PathBox.Text); Sent?.Invoke(); }
    private void OnUp(object s, RoutedEventArgs e) => Up();
    private void OnBack(object s, RoutedEventArgs e) => Back();
    private void OnPathShortcut(KeyboardAccelerator s, KeyboardAcceleratorInvokedEventArgs e) { e.Handled = true; PathBox.Focus(FocusState.Keyboard); PathBox.SelectAll(); }
    private void OnUpShortcut(KeyboardAccelerator s, KeyboardAcceleratorInvokedEventArgs e) { e.Handled = true; Up(); }
    private void OnBackShortcut(KeyboardAccelerator s, KeyboardAcceleratorInvokedEventArgs e) { e.Handled = true; Back(); }

    private void Up() { if (Path.GetDirectoryName(_folder) is { } parent) Go(parent); }
    private void Back() { if (_back.TryPop(out var before)) Go(before, remember: false); }

    private void OnCopy(object s, RoutedEventArgs e)
    {
        var data = new DataPackage();
        data.SetText(_chosen ?? _folder);
        Clipboard.SetContent(data);
        Status.Text = "Path copied.";
    }
}
