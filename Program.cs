using Velopack;

namespace DynamicIsland;

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        // Must run first: handles install/uninstall/update hooks for Velopack.
        VelopackApp.Build()
            .OnAfterInstallFastCallback(_ => Startup.Enable())
            .OnBeforeUninstallFastCallback(_ => Startup.Disable())
            .Run();

        using var mutex = new Mutex(true, "DynamicIsland.SingleInstance", out bool first);
        if (!first) return;

        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm(args.Contains("--minimized")));
    }
}
