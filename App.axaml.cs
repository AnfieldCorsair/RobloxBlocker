using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Platform;

namespace RobloxBlocker;

public partial class App : Application
{
    private TrayApp? _trayApp;
    private WindowIcon? _trayWindowIcon;

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;

            var iconStream = AssetLoader.Open(new Uri("avares://RobloxBlocker/Assets/robloxblocker.ico"));
            _trayWindowIcon = new WindowIcon(iconStream);
            var trayIcon = new TrayIcon { Icon = _trayWindowIcon, ToolTipText = "Roblox Blocker" };
            _trayApp = new TrayApp(desktop, trayIcon);
            TrayIcon.SetIcons(this, new TrayIcons { trayIcon });
            _trayApp.Start(showWindow: !Program.StartInTray);
        }

        base.OnFrameworkInitializationCompleted();
    }
}
