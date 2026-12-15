using System.Windows.Input;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;

namespace RobloxBlocker;

public sealed class TrayApp
{
    private readonly IClassicDesktopStyleApplicationLifetime _desktop;
    private readonly TrayIcon _trayIcon;
    private readonly Config _config;
    private readonly Enforcer _enforcer;
    private readonly MainWindow _window;
    private bool _unlocked;
    private bool _exiting;

    public TrayApp(IClassicDesktopStyleApplicationLifetime desktop, TrayIcon trayIcon)
    {
        _desktop = desktop;
        _trayIcon = trayIcon;
        _config = new Config();
        _enforcer = new Enforcer(_config);
        _desktop.Exit += (_, _) => _enforcer.Stop();

        string? migrated = null;
        try
        {
            migrated = Autostart.SyncOnStartup();
        }
        catch (Exception ex)
        {
            migrated = "Could not update startup settings: " + ex.Message;
        }

        _window = new MainWindow(_config, _enforcer, UpdateTrayStatus, UpdateTrayLanguage);
        if (migrated != null)
            _window.Log(migrated);

        _trayIcon.Command = new CallbackCommand(() => _ = ShowWindowAsync());
        UpdateTrayLanguage(_config.Language);
        UpdateTrayStatus(_config.Enabled);
        _desktop.MainWindow = _window;
    }

    public void Start(bool showWindow)
    {
        _enforcer.Start();
        if (showWindow)
            _ = ShowWindowAsync();
    }

    public async Task ShowWindowAsync()
    {
        bool wasVisible = _window.IsVisible;
        if (!wasVisible)
            _window.Show();

        if (!await EnsureUnlockedAsync())
        {
            if (!wasVisible)
                _window.Hide();
            return;
        }

        if (_window.WindowState == WindowState.Minimized)
            _window.WindowState = WindowState.Normal;
        _window.ReloadState();
        _window.Show();
        _window.Activate();
    }

    public void HideWindow() => _window.Hide();

    public async Task ExitAsync()
    {
        if (_exiting)
            return;

        bool wasVisible = _window.IsVisible;
        if (_config.HasPassword)
        {
            if (!wasVisible)
                _window.Show();
            if (!await PasswordDialog.AskAsync(_config, _window, "Confirm exit"))
            {
                if (!wasVisible)
                    _window.Hide();
                return;
            }
        }

        _exiting = true;
        long stopMs = _enforcer.Stop();
        _window.Log($"Timing: enforcer stopped in {stopMs} ms.");
        _window.CloseForExit();
        _desktop.Shutdown();
    }

    private async Task<bool> EnsureUnlockedAsync()
    {
        if (_unlocked)
            return true;

        if (!_config.HasPassword)
        {
            if (await PasswordDialog.SetNewAsync(_config, _window, "First run: set a settings password"))
                _window.Log(Localization.Get(_config.Language, "SavedPassword"));
            else
                _window.Log(Localization.Get(_config.Language, "NoPassword"));
            _unlocked = true;
            return true;
        }

        if (!await PasswordDialog.AskAsync(_config, _window, "Unlock settings"))
            return false;

        _unlocked = true;
        return true;
    }

    private void UpdateTrayStatus(bool enabled) =>
        _trayIcon.ToolTipText = Localization.Get(_config.Language, enabled ? "TrayEnabled" : "TrayDisabled");

    private void UpdateTrayLanguage(string language)
    {
        _trayIcon.ToolTipText = Localization.Get(language, _config.Enabled ? "TrayEnabled" : "TrayDisabled");
        _trayIcon.Menu = CreateTrayMenu(language);
    }

    private NativeMenu CreateTrayMenu(string language)
    {
        var menu = new NativeMenu();
        menu.Items.Add(new NativeMenuItem { Header = Localization.Get(language, "TrayOpen"), Command = new CallbackCommand(() => _ = ShowWindowAsync()) });
        menu.Items.Add(new NativeMenuItem { Header = Localization.Get(language, "TrayHide"), Command = new CallbackCommand(HideWindow) });
        menu.Items.Add(new NativeMenuItemSeparator());
        menu.Items.Add(new NativeMenuItem { Header = Localization.Get(language, "TrayExit"), Command = new CallbackCommand(() => _ = ExitAsync()) });
        return menu;
    }

    private sealed class CallbackCommand(Action action) : ICommand
    {
        public event EventHandler? CanExecuteChanged { add { } remove { } }
        public bool CanExecute(object? parameter) => true;
        public void Execute(object? parameter) => action();
    }
}
