using Uno.UI.Hosting;

namespace TelekinesisVoice;

internal class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        App.InitializeLogging();

        var host = UnoPlatformHostBuilder.Create()
            .App(() => new App())
            // Not Vulkan: when another program takes the graphics card, its windows stop drawing for good (seen with a language model loading).
            .UseX11(x => x.DisableRenderingBackends(X11RenderingBackend.Vulkan))
            .UseLinuxFrameBuffer()
            .UseMacOS()
            .UseWin32()
            .Build();

        host.Run();
    }
}
