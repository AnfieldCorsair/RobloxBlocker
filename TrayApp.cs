using System.Drawing;
using System.Windows.Forms;

namespace RobloxBlocker;

/// <summary>
/// Приложение живёт в трее. Из меню можно открыть или скрыть окно и завершить приложение;
/// все настройки находятся в главном окне, которое открывается по паролю.
/// </summary>
public sealed class TrayApp : ApplicationContext
{
    private readonly Config _config = new();
    private readonly Enforcer _enforcer;
    private readonly MainForm _form;
    private readonly NotifyIcon _tray;
    private Icon? _icon;
    private bool _unlocked;

    public TrayApp(bool showWindow)
    {
        _enforcer = new Enforcer(_config);
        _form = new MainForm(_config, _enforcer, UpdateIcon);
        _enforcer.Logged += _form.Log;

        try
        {
            string? migrated = Autostart.SyncOnStartup();
            if (migrated != null)
                _form.Log(migrated);
        }
        catch (Exception ex)
        {
            _form.Log("Could not update startup settings: " + ex.Message);
        }

        var menu = new ContextMenuStrip();
        var openItem = new ToolStripMenuItem("Open");
        openItem.Click += (_, _) => ShowWindow();
        var hideItem = new ToolStripMenuItem("Hide to tray");
        hideItem.Click += (_, _) => _form.Hide();
        var exitItem = new ToolStripMenuItem("Exit");
        exitItem.Click += (_, _) => ExitApplication();
        menu.Items.Add(openItem);
        menu.Items.Add(hideItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(exitItem);

        _tray = new NotifyIcon
        {
            ContextMenuStrip = menu,
            Text = "Roblox Blocker",
        };
        _tray.MouseClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left) ShowWindow();
        };
        _tray.DoubleClick += (_, _) => ShowWindow();

        UpdateIcon();
        _tray.Visible = true;

        _enforcer.Start();

        if (showWindow)
            ShowWindow();

        ThreadExit += (_, _) => Cleanup();
    }

    private void UpdateIcon()
    {
        var icon = ShieldIcon.Create(_config.Enabled);
        _tray.Icon = icon;
        _icon?.Dispose();
        _icon = icon;
        _tray.Text = _config.Enabled ? "Roblox Blocker: protection enabled" : "Roblox Blocker: protection disabled";
    }

    /// <summary>Окно открывается только после ввода пароля (один раз за сеанс программы).</summary>
    private bool EnsureUnlocked()
    {
        if (_unlocked)
            return true;

        if (!_config.HasPassword)
        {
            // первый запуск: предлагаем задать пароль; если отказались, окно открывается без защиты
            if (PasswordDialog.SetNew(_config, "Roblox Blocker: first run"))
                _form.Log("Settings password has been set");
            else
                _form.Log("No password set: settings are unprotected");
            _unlocked = true;
            return true;
        }

        if (!PasswordDialog.Ask(_config, "Roblox Blocker"))
            return false;

        _unlocked = true;
        return true;
    }

    private void ShowWindow()
    {
        if (!EnsureUnlocked())
            return;

        if (_form.WindowState == FormWindowState.Minimized)
            _form.WindowState = FormWindowState.Normal;
        _form.Show();
        _form.Activate();
    }

    private void ExitApplication()
    {
        if (_config.HasPassword && !PasswordDialog.Ask(_config, "Roblox Blocker: exit"))
            return;

        _enforcer.Stop();
        _form.ExitApplication();
        // правила брандмауэра и запреты остаются: они действуют и без запущенной программы
        ExitThread();
    }

    private void Cleanup()
    {
        _tray.Visible = false;
        _tray.Dispose();
        _icon?.Dispose();
        if (!_form.IsDisposed)
            _form.Dispose();
    }
}
