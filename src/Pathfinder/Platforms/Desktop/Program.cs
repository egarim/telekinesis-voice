using Uno.UI.Hosting;

namespace Pathfinder;

internal static class Program
{
    [STAThread]
    public static void Main() =>
        UnoPlatformHostBuilder.Create().App(() => new App()).UseX11().UseLinuxFrameBuffer().UseMacOS().UseWin32().Build().Run();
}
