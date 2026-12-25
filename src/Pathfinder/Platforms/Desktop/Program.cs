using Uno.UI.Hosting;

namespace Pathfinder;

internal static class Program
{
    [STAThread]
    public static void Main() =>
        UnoPlatformHostBuilder.Create().App(() => new App()).UseX11(x => x.DisableRenderingBackends(X11RenderingBackend.Vulkan)).UseLinuxFrameBuffer().UseMacOS().UseWin32().Build().Run();
}
