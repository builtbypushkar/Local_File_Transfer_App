using LanShareApp.Forms;
using LanShareApp.Server;
using LanShareApp.Services;

namespace LanShareApp;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        using var sharedFolderService = new SharedFolderService();
        var serverHost = new LanServerHost(sharedFolderService, LanServerHost.DefaultPort);

        using var mainForm = new MainForm(sharedFolderService, serverHost);
        Application.Run(mainForm);

        // Ensure asynchronous server resources are disposed cleanly if not already stopped.
        serverHost.DisposeAsync().AsTask().GetAwaiter().GetResult();
    }
}
