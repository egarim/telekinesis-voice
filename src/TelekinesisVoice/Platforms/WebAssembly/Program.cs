using Uno.UI.Hosting;

namespace TelekinesisVoice;

public class Program
{
    public static async Task Main(string[] args)
    {
        App.InitializeLogging();
        TelekinesisEyes.InPage = WebTree.Read;
        await UnoPlatformHostBuilder.Create().App(() => new App()).UseWebAssembly().Build().RunAsync();
    }
}
