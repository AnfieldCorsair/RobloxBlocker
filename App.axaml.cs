using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Platform;
using Avalonia.Media;
using Avalonia.Styling;

namespace RobloxBlocker;

public partial class App : Application
{
    private TrayApp? _trayApp;
    private WindowIcon? _trayWindowIcon;

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public void ApplyTheme(string theme)
    {
        bool dark = theme == "Dark";
        RequestedThemeVariant = dark ? ThemeVariant.Dark : ThemeVariant.Light;
        SetBrush("AppWindowBrush", dark ? "#111827" : "#F1F5F9");
        SetBrush("AppSurfaceBrush", dark ? "#1F2937" : "#FFFFFF");
        SetBrush("AppTextBrush", dark ? "#F8FAFC" : "#172033");
        SetBrush("AppMutedTextBrush", dark ? "#CBD5E1" : "#475569");
        SetBrush("AppBorderBrush", dark ? "#475569" : "#CBD5E1");
        SetBrush("AppRowBrush", dark ? "#273449" : "#F1F5F9");
        SetBrush("AppLogTextBrush", dark ? "#E2E8F0" : "#334155");
        SetBrush("AppErrorBrush", dark ? "#FDA4AF" : "#B42318");
        SetBrush("AppWarningBrush", dark ? "#FDBA74" : "#9A3412");
    }

    private void SetBrush(string key, string hex) =>
        Resources[key] = new SolidColorBrush(Color.Parse(hex));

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
