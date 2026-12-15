using Avalonia;
using Avalonia.Controls;

namespace RobloxBlocker;

internal static class Program
{
    public static bool StartInTray { get; private set; }

    [STAThread]
    public static int Main(string[] args)
    {
        using var mutex = new Mutex(true, @"Local\RobloxBlocker_SingleInstance", out bool isFirst);
        if (!isFirst)
            return 0;

        StartInTray = args.Any(a => a.Equals("--tray", StringComparison.OrdinalIgnoreCase));
        return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args, ShutdownMode.OnExplicitShutdown);
    }

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>().UsePlatformDetect().LogToTrace();
}
