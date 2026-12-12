using System.Drawing;
using System.Security.Principal;

namespace RobloxBlocker;

/// <summary>Главное окно: список целей с уровнями, дерево дочерних процессов, журнал.</summary>
public sealed class MainForm : Form
{
    private const int MaxLogLines = 300;

    private readonly Config _config;
    private readonly Enforcer _enforcer;
    private readonly Action _onStateChanged;

    private readonly CheckBox _enabledBox;
    private readonly CheckBox _autostartBox;
    private readonly Label _adminLabel;
    private readonly DataGridView _grid;
    private readonly TextBox _newName;
    private readonly TreeView _tree;
    private readonly ListBox _log;

    private bool _loading;
    private bool _allowClose;

    public MainForm(Config config, Enforcer enforcer, Action onStateChanged)
    {
        _config = config;
        _enforcer = enforcer;
        _onStateChanged = onStateChanged;

        Text = "Roblox Blocker";
        Size = new Size(1060, 660);
        MinimumSize = new Size(900, 520);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9f);

        // ---- верхняя панель ----
        _enabledBox = new CheckBox { Text = "Protection enabled", AutoSize = true, Location = new Point(12, 10) };
        _enabledBox.CheckedChanged += (_, _) => { if (!_loading) SetProtectionEnabled(_enabledBox.Checked); };

        _autostartBox = new CheckBox { Text = "Start with Windows (no UAC prompt)", AutoSize = true, Location = new Point(12, 38) };
        _autostartBox.CheckedChanged += (_, _) => { if (!_loading) SetAutostart(_autostartBox.Checked); };

        _adminLabel = new Label { AutoSize = true, Location = new Point(260, 14) };

        var top = new Panel { Dock = DockStyle.Top, Height = 70 };
        top.Controls.Add(_enabledBox);
        top.Controls.Add(_autostartBox);
        top.Controls.Add(_adminLabel);

        var changePwdBtn = new Button { Text = "Change password", AutoSize = true, };
        changePwdBtn.Location = new Point(560, 34);
        changePwdBtn.Click += (_, _) => ChangePassword();
        top.Controls.Add(changePwdBtn);

        // ---- левая часть: цели и уровни ----
        _grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            RowHeadersVisible = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = true,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BackgroundColor = Color.White,
        };
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Name", HeaderText = "Process", ReadOnly = true, FillWeight = 40 });
        _grid.Columns.Add(new DataGridViewCheckBoxColumn { Name = "Kill", HeaderText = "1. Terminate", FillWeight = 20 });
        _grid.Columns.Add(new DataGridViewCheckBoxColumn { Name = "Net", HeaderText = "2. Network", FillWeight = 20 });
        _grid.Columns.Add(new DataGridViewCheckBoxColumn { Name = "Ban", HeaderText = "3. Block launch", FillWeight = 25 });
        _grid.CurrentCellDirtyStateChanged += (_, _) =>
        {
            if (_grid.IsCurrentCellDirty) _grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
        };
        _grid.CellValueChanged += (_, e) => OnGridCellChanged(e.RowIndex, e.ColumnIndex);

        _newName = new TextBox { Width = 220 };
        var addBtn = new Button { Text = "Add", AutoSize = true };
        addBtn.Click += (_, _) => AddTypedName();
        var removeBtn = new Button { Text = "Remove selected", AutoSize = true };
        removeBtn.Click += (_, _) => RemoveSelected();

        var leftBottom = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 46,
            Padding = new Padding(6, 8, 6, 6),
            WrapContents = false,
        };
        leftBottom.Controls.Add(_newName);
        leftBottom.Controls.Add(addBtn);
        leftBottom.Controls.Add(removeBtn);

        var leftPanel = new Panel { Dock = DockStyle.Fill };
        leftPanel.Controls.Add(_grid);
        leftPanel.Controls.Add(leftBottom);

        // ---- правая часть: дерево дочерних процессов ----
        _tree = new TreeView
        {
            Dock = DockStyle.Fill,
            CheckBoxes = true,
            HideSelection = false,
            ShowNodeToolTips = true,
        };

        var refreshBtn = new Button { Text = "Refresh process tree", AutoSize = true };
        refreshBtn.Click += (_, _) => RebuildTree();
        var addCheckedBtn = new Button { Text = "Add checked items", AutoSize = true };
        addCheckedBtn.Click += (_, _) => AddCheckedFromTree();

        var treeButtons = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 46,
            Padding = new Padding(6, 8, 6, 6),
            WrapContents = false,
        };
        treeButtons.Controls.Add(refreshBtn);
        treeButtons.Controls.Add(addCheckedBtn);

        var hint = new Label
        {
            Dock = DockStyle.Top,
            Height = 26,
            Padding = new Padding(6, 6, 0, 0),
            Text = "Child processes of running targets. Select the processes you want to add to the target list.",
        };

        var rightPanel = new Panel { Dock = DockStyle.Fill };
        rightPanel.Controls.Add(_tree);
        rightPanel.Controls.Add(treeButtons);
        rightPanel.Controls.Add(hint);

        var split = new SplitContainer { Dock = DockStyle.Fill, Panel1MinSize = 380 };
        split.Panel1.Controls.Add(leftPanel);
        split.Panel2.Controls.Add(rightPanel);
        Shown += (_, _) => split.SplitterDistance = 480;

        // ---- журнал ----
        _log = new ListBox { Dock = DockStyle.Bottom, Height = 130, IntegralHeight = false };

        Controls.Add(split);
        Controls.Add(_log);
        Controls.Add(top);

        // дескриптор создаём заранее, чтобы логи из фонового потока работали и при скрытом окне
        _ = Handle;

        // Минимизация прячет окно, оставляя защиту работающей в фоне и значок в трее.
        Resize += (_, _) =>
        {
            if (WindowState == FormWindowState.Minimized)
                Hide();
        };

        VisibleChanged += (_, _) => { if (Visible) ReloadAll(); };
    }

    /// <summary>Потокобезопасно добавляет строку в журнал.</summary>
    public void Log(string message)
    {
        if (IsDisposed) return;

        if (InvokeRequired)
        {
            BeginInvoke(new Action<string>(Log), message);
            return;
        }

        _log.Items.Add($"{DateTime.Now:HH:mm:ss}  {message}");
        while (_log.Items.Count > MaxLogLines)
            _log.Items.RemoveAt(0);
        _log.TopIndex = _log.Items.Count - 1;
    }

    public void ExitApplication()
    {
        _allowClose = true;
        Close();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        // крестик прячет окно в трей, а не закрывает приложение
        if (!_allowClose && e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            Hide();
            return;
        }
        base.OnFormClosing(e);
    }

    // ---------- загрузка данных ----------

    private void ReloadAll()
    {
        _loading = true;
        try
        {
            _enabledBox.Checked = _config.Enabled;
            _autostartBox.Checked = Autostart.IsEnabled();
        }
        finally
        {
            _loading = false;
        }

        bool admin = IsAdmin();
        _adminLabel.Text = admin
            ? "Administrator privileges: available"
            : "Administrator privileges: NOT available (levels 2 and 3 will not work)";
        if (!_config.HasPassword)
            _adminLabel.Text += "   |   NO PASSWORD SET";
        _adminLabel.ForeColor = admin && _config.HasPassword ? Color.DarkGreen : Color.Firebrick;

        RefreshGrid();
        RebuildTree();
    }

    private void RefreshGrid()
    {
        _loading = true;
        try
        {
            _grid.Rows.Clear();
            foreach (var rule in _config.GetLiveTargets())
            {
                int i = _grid.Rows.Add(rule.Name, rule.Kill, rule.Network, rule.Ban);
                _grid.Rows[i].Tag = rule;
            }
        }
        finally
        {
            _loading = false;
        }
    }

    // ---------- таблица целей ----------

    private void OnGridCellChanged(int rowIndex, int columnIndex)
    {
        if (_loading || rowIndex < 0 || columnIndex < 1)
            return;

        var row = _grid.Rows[rowIndex];
        if (row.Tag is not TargetRule rule)
            return;

        rule.Kill = IsChecked(row.Cells[1]);
        rule.Network = IsChecked(row.Cells[2]);
        rule.Ban = IsChecked(row.Cells[3]);

        _config.Save();
        _enforcer.MarkDirty();
        Log($"{rule.Name}: terminate={Yes(rule.Kill)}, network={Yes(rule.Network)}, block launch={Yes(rule.Ban)}");
    }

    private void AddTypedName()
    {
        if (string.IsNullOrWhiteSpace(_newName.Text))
            return;

        AddName(_newName.Text);
        _newName.Clear();
        RefreshGrid();
    }

    private void RemoveSelected()
    {
        var rules = _grid.SelectedRows.Cast<DataGridViewRow>()
            .Select(r => r.Tag)
            .OfType<TargetRule>()
            .ToList();

        if (rules.Count == 0)
            return;

        foreach (var rule in rules)
        {
            _config.RemoveTarget(rule);
            Log($"Removed from target list: {rule.Name}");
        }

        _enforcer.MarkDirty();
        RefreshGrid();
    }

    private void AddName(string input)
    {
        var result = _config.AddTarget(input, out string name);
        switch (result)
        {
            case AddResult.Added:
                Log($"Added: {name}");
                _enforcer.MarkDirty();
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

    // ---------- дерево процессов ----------

    private void RebuildTree()
    {
        _tree.BeginUpdate();
        try
        {
            _tree.Nodes.Clear();

            var keys = new HashSet<string>(
                _config.GetLiveTargets().Select(t => Config.KeyOf(t.Name)),
                StringComparer.OrdinalIgnoreCase);

            var all = ProcessTree.Snapshot();
            var forest = ProcessTree.BuildForest(all, info => keys.Contains(Config.KeyOf(info.Name)));

            if (forest.Count == 0)
            {
                _tree.Nodes.Add(new TreeNode("No target processes are currently running"));
            }

            foreach (var root in forest)
            {
                var node = MakeNode(root);
                _tree.Nodes.Add(node);
                node.ExpandAll();
            }
        }
        catch (Exception ex)
        {
            _tree.Nodes.Clear();
            _tree.Nodes.Add(new TreeNode("Could not retrieve the process list: " + ex.Message));
        }
        finally
        {
            _tree.EndUpdate();
        }
    }

    private static TreeNode MakeNode(ProcTreeNode src)
    {
        var node = new TreeNode($"{src.Info.Name}  (PID {src.Info.Pid})")
        {
            Tag = src.Info,
            ToolTipText = src.Info.CommandLine ?? src.Info.Path ?? "",
        };
        foreach (var child in src.Children)
            node.Nodes.Add(MakeNode(child));
        return node;
    }

    private void AddCheckedFromTree()
    {
        var names = new List<string>();
        CollectChecked(_tree.Nodes, names);

        if (names.Count == 0)
        {
            Log("No processes are checked in the tree");
            return;
        }

        foreach (var name in names.Distinct(StringComparer.OrdinalIgnoreCase))
            AddName(name);

        RefreshGrid();
    }

    private static void CollectChecked(TreeNodeCollection nodes, List<string> names)
    {
        foreach (TreeNode node in nodes)
        {
            if (node.Checked && node.Tag is ProcInfo info)
                names.Add(info.Name);
            CollectChecked(node.Nodes, names);
        }
    }

    // ---------- переключатели ----------

    private void SetProtectionEnabled(bool value)
    {
        _config.SetEnabled(value);
        _enforcer.MarkDirty();
        _onStateChanged();
        Log(value ? "Protection enabled" : "Protection disabled: network and launch restrictions will be removed");
    }

    private void ChangePassword()
    {
        // смена пароля требует знать старый (если он задан)
        if (_config.HasPassword && !PasswordDialog.Ask(_config, "Change password: enter the current password"))
            return;

        if (PasswordDialog.SetNew(_config, "Roblox Blocker: new password"))
        {
            Log("Settings password changed");
            ReloadAll();
        }
    }

    private void SetAutostart(bool value)
    {
        try
        {
            Autostart.SetEnabled(value);
            Log(value ? "Startup enabled (Task Scheduler)" : "Startup disabled");
        }
        catch (Exception ex)
        {
            Log("Could not update startup settings: " + ex.Message);
            _loading = true;
            _autostartBox.Checked = !value;
            _loading = false;
        }
    }

    // ---------- утилиты ----------

    private static bool IsAdmin()
    {
        using var identity = WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
    }

    private static bool IsChecked(DataGridViewCell cell) => cell.Value is bool b && b;

    private static string Yes(bool value) => value ? "yes" : "no";
}
