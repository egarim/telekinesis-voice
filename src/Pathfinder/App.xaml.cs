namespace Pathfinder;

public partial class App : Application
{
    private Window? _window;

    public App() => InitializeComponent();

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        // The first argument that is not an option is where to start.
        var start = Environment.GetCommandLineArgs().Skip(1).FirstOrDefault(a => !a.StartsWith("--"));
        _window = new Window { Title = "Pathfinder" };
        _window.AppWindow.Resize(new Windows.Graphics.SizeInt32 { Width = 1180, Height = 760 });
        _window.Content = new MainPage(start);
        _window.SetWindowIcon();
        _window.Activate();
    }
}
