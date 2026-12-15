using System.Collections;
using System.Diagnostics;
using System.Security.Principal;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Threading;

namespace RobloxBlocker;

public partial class MainWindow : Window
{
    private const int MaxLogLines = 300;

    private readonly Config _config;
    private readonly Enforcer _enforcer;
    private readonly Action<bool> _onStateChanged;
    private bool _loading;
    private bool _allowClose;

    public MainWindow()
    {
        InitializeComponent();
        _config = null!;
        _enforcer = null!;
        _onStateChanged = _ => { };
    }

    public MainWindow(Config config, Enforcer enforcer, Action<bool> onStateChanged) : this()
    {
        _config = config;
        _enforcer = enforcer;
        _onStateChanged = onStateChanged;

        ProtectionToggle.IsCheckedChanged += (_, _) => { if (!_loading) SetProtectionEnabled(ProtectionToggle.IsChecked == true); };
        AutostartToggle.IsCheckedChanged += (_, _) => { if (!_loading) SetAutostart(AutostartToggle.IsChecked == true); };
        ChangePasswordButton.Click += async (_, _) => await ChangePasswordAsync();
        RestoreRulesButton.Click += async (_, _) => await RestoreAllRulesAsync();
        AddTargetButton.Click += (_, _) => AddTypedName();
        RefreshTreeButton.Click += async (_, _) => await RebuildTreeAsync();
        AddCheckedButton.Click += (_, _) => AddCheckedFromTree();
        ClearLogButton.Click += (_, _) => LogLines.Children.Clear();
        NewTargetBox.KeyDown += (_, e) =>
        {
            if (e.Key == Avalonia.Input.Key.Enter)
                AddTypedName();
        };

        Closing += (_, e) =>
        {
            // Hide only for the user's window-close request. Allow application/OS shutdown to close cleanly.
            if (_allowClose || e.CloseReason != WindowCloseReason.WindowClosing)
                return;

            e.Cancel = true;
            var timer = Stopwatch.StartNew();
            Hide();
            timer.Stop();
            Log($"Timing: close-to-tray completed in {timer.Elapsed.TotalMilliseconds:F1} ms.");
        };
        PropertyChanged += (_, e) =>
        {
            if (e.Property == WindowStateProperty && WindowState == WindowState.Minimized)
            {
                var timer = Stopwatch.StartNew();
                Hide();
                timer.Stop();
                Log($"Timing: minimize-to-tray completed in {timer.Elapsed.TotalMilliseconds:F1} ms.");
            }
        };

        _enforcer.Logged += Log;
        ReloadState();
        _ = RebuildTreeAsync();
    }

    private void InitializeComponent() => Avalonia.Markup.Xaml.AvaloniaXamlLoader.Load(this);

    public void ReloadState()
    {
        _loading = true;
        try
        {
            ProtectionToggle.IsChecked = _config.Enabled;
            AutostartToggle.IsChecked = Autostart.IsEnabled();
        }
        finally
        {
            _loading = false;
        }

        bool admin = IsAdmin();
        AdminStatus.Text = admin
            ? "Administrator privileges are available."
            : "Administrator privileges are not available; firewall and launch restrictions may fail.";
        AdminStatus.Foreground = admin ? Avalonia.Media.Brushes.SeaGreen : Avalonia.Media.Brushes.Firebrick;
        if (!_config.HasPassword)
            AdminStatus.Text += "  No settings password is set.";

        RenderTargets();
    }

    public void Log(string message)
    {
        if (Dispatcher.UIThread.CheckAccess())
            AppendLog(message);
        else
            Dispatcher.UIThread.Post(() => AppendLog(message));
    }

    public void CloseForExit()
    {
        _allowClose = true;
        Close();
    }

    private void AppendLog(string message)
    {
        if (!Dispatcher.UIThread.CheckAccess())
        {
            Dispatcher.UIThread.Post(() => AppendLog(message));
            return;
        }

        LogLines.Children.Add(new TextBlock
        {
            Text = $"{DateTime.Now:HH:mm:ss}  {message}",
            FontSize = 12,
            Foreground = Avalonia.Media.Brushes.DimGray,
        });

        while (LogLines.Children.Count > MaxLogLines)
            LogLines.Children.RemoveAt(0);

        LogScroll.Offset = new Vector(0, LogScroll.Extent.Height);
    }

    private void RenderTargets()
    {
        TargetRows.Children.Clear();
        foreach (var rule in _config.GetLiveTargets())
            TargetRows.Children.Add(CreateTargetRow(rule));
    }

    private Control CreateTargetRow(TargetRule rule)
    {
        var row = new Grid { ColumnDefinitions = new ColumnDefinitions("2*,Auto,Auto,Auto,Auto"), MinHeight = 48 };
        var name = new TextBlock
        {
            Text = rule.Name,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
            FontWeight = Avalonia.Media.FontWeight.SemiBold,
            Foreground = Avalonia.Media.Brushes.DarkSlateGray,
            Margin = new Thickness(4, 0, 8, 0),
        };
        row.Children.Add(name);

        var kill = CreateRuleToggle("On", rule.Kill, value => rule.Kill = value);
        var network = CreateRuleToggle("On", rule.Network, value => rule.Network = value);
        var ban = CreateRuleToggle("On", rule.Ban, value => rule.Ban = value);
        Grid.SetColumn(kill, 1);
        Grid.SetColumn(network, 2);
        Grid.SetColumn(ban, 3);
        row.Children.Add(kill);
        row.Children.Add(network);
        row.Children.Add(ban);

        var remove = new Button
        {
            Content = "Remove",
            Padding = new Thickness(8, 4),
            Margin = new Thickness(6, 0, 0, 0),
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
        };
        remove.Click += (_, _) => RemoveTarget(rule);
        Grid.SetColumn(remove, 4);
        row.Children.Add(remove);

        return new Border
        {
            Background = Avalonia.Media.Brushes.WhiteSmoke,
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(8, 4),
            Child = row,
        };

        CheckBox CreateRuleToggle(string label, bool initial, Action<bool> setter)
        {
            var check = new CheckBox
            {
                Content = label,
                IsChecked = initial,
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
                Margin = new Thickness(6, 0),
            };
            check.IsCheckedChanged += (_, _) => UpdateRule(check.IsChecked == true);
            return check;

            void UpdateRule(bool value)
            {
                setter(value);
                _config.Save();
                _enforcer.MarkDirty();
                Log($"Updated {rule.Name}: terminate={Yes(rule.Kill)}, network={Yes(rule.Network)}, block launch={Yes(rule.Ban)}");
                _onStateChanged(_config.Enabled);
            }
        }
    }

    private void AddTypedName()
    {
        string input = NewTargetBox.Text?.Trim() ?? string.Empty;
        if (input.Length == 0)
            return;

        AddName(input);
        NewTargetBox.Text = string.Empty;
        RenderTargets();
    }

    private void AddName(string input)
    {
        var result = _config.AddTarget(input, out string name);
        switch (result)
        {
            case AddResult.Added:
                Log($"Added: {name}");
                _enforcer.MarkDirty();
                RenderTargets();
                break;
            case AddResult.Exists:
                Log($"Already in the list: {name}");
                break;
            case AddResult.Protected:
                Log($"Cannot add a protected system process: {name}");
                break;
            default:
                Log($"Invalid process name: {input}");
                break;
        }
    }

    private void RemoveTarget(TargetRule rule)
    {
        _config.RemoveTarget(rule);
        _enforcer.MarkDirty();
        Log($"Removed from target list: {rule.Name}");
        RenderTargets();
    }

    private async Task RebuildTreeAsync()
    {
        var timer = Stopwatch.StartNew();
        RefreshTreeButton.IsEnabled = false;
        ProcessTreeView.Items.Clear();
        ProcessTreeView.Items.Add(new TextBlock { Text = "Reading the process list…", Margin = new Thickness(8) });

        try
        {
            var keys = new HashSet<string>(_config.GetLiveTargets().Select(t => Config.KeyOf(t.Name)), StringComparer.OrdinalIgnoreCase);
            var forest = await Task.Run(() => RobloxBlocker.ProcessTree.BuildForest(RobloxBlocker.ProcessTree.Snapshot(), info => keys.Contains(Config.KeyOf(info.Name))));
            ProcessTreeView.Items.Clear();

            if (forest.Count == 0)
            {
                ProcessTreeView.Items.Add(new TextBlock { Text = "No target processes are currently running.", Margin = new Thickness(8) });
                timer.Stop();
                Log($"Timing: process tree refresh completed in {timer.ElapsedMilliseconds} ms (no running targets).");
                return;
            }

            foreach (var root in forest)
                ProcessTreeView.Items.Add(CreateTreeItem(root));
            timer.Stop();
            Log($"Timing: process tree refresh completed in {timer.ElapsedMilliseconds} ms ({forest.Count} target roots).");
        }
        catch (Exception ex)
        {
            timer.Stop();
            ProcessTreeView.Items.Clear();
            ProcessTreeView.Items.Add(new TextBlock { Text = $"Could not read the process list: {ex.Message}", TextWrapping = Avalonia.Media.TextWrapping.Wrap, Margin = new Thickness(8) });
            Log($"Process tree refresh failed after {timer.ElapsedMilliseconds} ms: {ex.Message}");
        }
        finally
        {
            RefreshTreeButton.IsEnabled = true;
        }
    }

    private static TreeViewItem CreateTreeItem(ProcTreeNode node)
    {
        var check = new CheckBox
        {
            Content = $"{node.Info.Name}  (PID {node.Info.Pid})",
            Tag = node.Info,
            Margin = new Thickness(2),
        };
        var item = new TreeViewItem { Header = check, Tag = node.Info, IsExpanded = true };
        foreach (var child in node.Children)
            item.Items.Add(CreateTreeItem(child));
        return item;
    }

    private void AddCheckedFromTree()
    {
        var names = new List<string>();
        CollectChecked(ProcessTreeView.Items, names);
        if (names.Count == 0)
        {
            Log("No processes are checked in the tree.");
            return;
        }

        foreach (string name in names.Distinct(StringComparer.OrdinalIgnoreCase))
            AddName(name);
        RenderTargets();
    }

    private static void CollectChecked(IEnumerable items, List<string> names)
    {
        foreach (object? value in items)
        {
            if (value is not TreeViewItem item)
                continue;
            if (item.Tag is ProcInfo info && item.Header is CheckBox check && check.IsChecked == true)
                names.Add(info.Name);
            CollectChecked(item.Items, names);
        }
    }

    private async Task RestoreAllRulesAsync()
    {
        var dialog = new RestoreRulesDialog();
        if (!await dialog.ShowDialog<bool>(this))
            return;

        RestoreRulesButton.IsEnabled = false;
        try
        {
            var result = await Task.Run(_enforcer.RestoreAllManagedRules);
            _loading = true;
            try
            {
                ProtectionToggle.IsChecked = _config.Enabled;
            }
            finally
            {
                _loading = false;
            }
            _onStateChanged(_config.Enabled);

            Log($"Restore completed in {result.ElapsedMilliseconds} ms: {result.FirewallPathsRestored} firewall executable paths and {result.LaunchEntriesCleared} launch restrictions cleared. Protection is disabled; targets and password were kept.");
            foreach (string failure in result.Failures)
                Log("Restore failed: " + failure);
        }
        catch (Exception ex)
        {
            Log("Restore-all operation failed: " + ex.Message);
        }
        finally
        {
            RestoreRulesButton.IsEnabled = true;
        }
    }

    private void SetProtectionEnabled(bool value)
    {
        _config.SetEnabled(value);
        _enforcer.MarkDirty();
        _onStateChanged(value);
        Log(value ? "Protection enabled." : "Protection disabled; network and launch rules will be removed.");
    }

    private void SetAutostart(bool value)
    {
        var timer = Stopwatch.StartNew();
        try
        {
            Autostart.SetEnabled(value);
            timer.Stop();
            Log(value ? "Startup enabled through Task Scheduler." : "Startup disabled.");
            Log($"Timing: startup setting updated in {timer.ElapsedMilliseconds} ms.");
        }
        catch (Exception ex)
        {
            timer.Stop();
            Log($"Could not update startup settings after {timer.ElapsedMilliseconds} ms: {ex.Message}");
            _loading = true;
            AutostartToggle.IsChecked = !value;
            _loading = false;
        }
    }

    private async Task ChangePasswordAsync()
    {
        if (_config.HasPassword && !await PasswordDialog.AskAsync(_config, this, "Change settings password"))
            return;

        if (await PasswordDialog.SetNewAsync(_config, this, "Set a new settings password"))
        {
            Log("Settings password changed.");
            ReloadState();
        }
    }

    private static bool IsAdmin()
    {
        using var identity = WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
    }

    private static string Yes(bool value) => value ? "yes" : "no";
}
