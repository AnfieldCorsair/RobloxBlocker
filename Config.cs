using System.Text.Json;
using System.Text.Json.Serialization;

namespace RobloxBlocker;

/// <summary>Одна цель и выбранные для неё уровни.</summary>
public sealed class TargetRule
{
    public string Name { get; set; } = "";

    /// <summary>Уровень 1: завершать процесс.</summary>
    public bool Kill { get; set; } = true;

    /// <summary>Уровень 2: блокировать сеть (правило брандмауэра на exe).</summary>
    public bool Network { get; set; }

    /// <summary>Уровень 3: запрещать запуск (Image File Execution Options).</summary>
    public bool Ban { get; set; }

    public TargetRule Clone() => (TargetRule)MemberwiseClone();
}

public enum AddResult { Added, Exists, Protected, Invalid }

public sealed record ConfigSnapshot(bool Enabled, List<TargetRule> Targets);

/// <summary>
/// Настройки в %ProgramData%\RobloxBlocker\config.json (пишет только администратор),
/// потокобезопасный доступ. Хеш пароля хранится там же.
/// </summary>
public sealed class Config
{
    public static readonly string[] DefaultNames =
    {
        "RobloxPlayerBeta.exe",
        "RobloxPlayerLauncher.exe",
        "RobloxStudioBeta.exe",
        "RobloxStudioLauncherBeta.exe",
    };

    /// <summary>Системные и служебные процессы, которые нельзя добавить: иначе система сломается.</summary>
    private static readonly HashSet<string> ProtectedKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        "system", "idle", "smss", "csrss", "wininit", "winlogon", "services", "lsass", "svchost",
        "explorer", "dwm", "fontdrvhost", "sihost", "conhost", "taskhostw", "ctfmon", "audiodg",
        "wmiprvse", "cmd", "powershell", "pwsh", "netsh", "registry", "dllhost", "runtimebroker",
        "shellexperiencehost", "startmenuexperiencehost", "searchhost", "robloxblocker",
    };

    private static readonly string Dir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "RobloxBlocker");
    private static readonly string FilePath = Path.Combine(Dir, "config.json");

    // старое расположение (версии 2.x): читаем один раз для миграции
    private static readonly string LegacyFilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "RobloxBlocker", "config.json");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    private readonly object _lock = new();
    private bool _enabled = true;
    private string? _passwordHash;
    private string _theme = "Light";
    private string _language = "English";
    private List<TargetRule> _targets = new();
    private List<string> _appliedFirewall = new();
    private List<string> _appliedBans = new();

    public Config() => Load();

    /// <summary>Ключ для сравнения имён: "RobloxPlayerBeta.exe" → "robloxplayerbeta".</summary>
    public static string KeyOf(string name) =>
        Path.GetFileNameWithoutExtension(name.Trim()).ToLowerInvariant();

    public bool Enabled
    {
        get { lock (_lock) return _enabled; }
    }

    public bool HasPassword
    {
        get { lock (_lock) return !string.IsNullOrEmpty(_passwordHash); }
    }

    public string Theme
    {
        get { lock (_lock) return _theme; }
        set
        {
            string normalized = value is "Dark" ? "Dark" : "Light";
            lock (_lock)
            {
                if (_theme == normalized) return;
                string previous = _theme;
                _theme = normalized;
                try { Save(); }
                catch { _theme = previous; throw; }
            }
        }
    }

    public string Language
    {
        get { lock (_lock) return _language; }
        set
        {
            string normalized = value is "Русский" or "Russian" ? "Russian" : "English";
            lock (_lock)
            {
                if (_language == normalized) return;
                string previous = _language;
                _language = normalized;
                try { Save(); }
                catch { _language = previous; throw; }
            }
        }
    }

    public bool VerifyPassword(string password)
    {
        lock (_lock)
            return _passwordHash != null && PasswordHasher.Verify(password, _passwordHash);
    }

    public void SetPassword(string password)
    {
        lock (_lock)
        {
            string? previous = _passwordHash;
            _passwordHash = PasswordHasher.Hash(password);
            try
            {
                Save();
                if (!File.Exists(FilePath) || !TryReadPasswordHash(FilePath, out string? persisted) || persisted != _passwordHash)
                    throw new IOException("The password hash could not be verified in the settings file.");
            }
            catch
            {
                _passwordHash = previous;
                throw;
            }
        }
    }

    /// <summary>Копии настроек для фонового движка.</summary>
    public ConfigSnapshot Snapshot()
    {
        lock (_lock)
            return new ConfigSnapshot(_enabled, _targets.Select(t => t.Clone()).ToList());
    }

    /// <summary>Живые объекты для редактирования в UI.</summary>
    public List<TargetRule> GetLiveTargets()
    {
        lock (_lock) return new List<TargetRule>(_targets);
    }

    public void SetEnabled(bool value)
    {
        lock (_lock)
        {
            _enabled = value;
            Save();
        }
    }

    public AddResult AddTarget(string input, out string name)
    {
        name = (input ?? "").Trim();
        if (name.Length == 0 || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            return AddResult.Invalid;

        if (!Path.HasExtension(name))
            name += ".exe";

        string key = KeyOf(name);
        if (key.Length == 0)
            return AddResult.Invalid;
        if (ProtectedKeys.Contains(key))
            return AddResult.Protected;

        lock (_lock)
        {
            if (_targets.Any(t => KeyOf(t.Name) == key))
                return AddResult.Exists;

            _targets.Add(new TargetRule { Name = name });
            Save();
            return AddResult.Added;
        }
    }

    public void RemoveTarget(TargetRule rule)
    {
        lock (_lock)
        {
            _targets.Remove(rule);
            Save();
        }
    }

    public List<string> GetAppliedFirewall()
    {
        lock (_lock) return new List<string>(_appliedFirewall);
    }

    public void SetAppliedFirewall(List<string> paths)
    {
        lock (_lock)
        {
            _appliedFirewall = new List<string>(paths);
            Save();
        }
    }

    public List<string> GetAppliedBans()
    {
        lock (_lock) return new List<string>(_appliedBans);
    }

    public void SetAppliedBans(List<string> names)
    {
        lock (_lock)
        {
            _appliedBans = new List<string>(names);
            Save();
        }
    }

    public void Save()
    {
        lock (_lock)
        {
            Directory.CreateDirectory(Dir);
            var data = new ConfigData
            {
                Enabled = _enabled,
                PasswordHash = _passwordHash,
                Theme = _theme,
                Language = _language,
                Targets = _targets,
                AppliedFirewall = _appliedFirewall,
                AppliedBans = _appliedBans,
            };
            string temporaryPath = FilePath + ".tmp";
            try
            {
                File.WriteAllText(temporaryPath, JsonSerializer.Serialize(data, JsonOptions));
                File.Move(temporaryPath, FilePath, overwrite: true);
            }
            finally
            {
                if (File.Exists(temporaryPath))
                    File.Delete(temporaryPath);
            }
        }
    }

    private void Load()
    {
        string? source = File.Exists(FilePath) ? FilePath
            : File.Exists(LegacyFilePath) ? LegacyFilePath
            : null;

        if (source != null && TryLoad(source))
        {
            // миграция со старого места: сохраняем уже в %ProgramData%
            if (source != FilePath)
                Save();
            return;
        }

        _targets = DefaultTargets();
        Save();
    }

    private static bool TryReadPasswordHash(string path, out string? hash)
    {
        try
        {
            hash = JsonSerializer.Deserialize<ConfigData>(File.ReadAllText(path))?.PasswordHash;
            return true;
        }
        catch
        {
            hash = null;
            return false;
        }
    }

    private bool TryLoad(string path)
    {
        try
        {
            var data = JsonSerializer.Deserialize<ConfigData>(File.ReadAllText(path));
            if (data == null)
                return false;

            _enabled = data.Enabled;
            _passwordHash = string.IsNullOrEmpty(data.PasswordHash) ? null : data.PasswordHash;
            _theme = data.Theme == "Dark" ? "Dark" : "Light";
            _language = data.Language is "Russian" or "Русский" ? "Russian" : "English";

            List<TargetRule> targets;
            if (data.Targets != null)
            {
                targets = data.Targets.Where(t => t != null && !string.IsNullOrWhiteSpace(t.Name)).ToList();
            }
            else if (data.Processes != null)
            {
                // миграция с версии 1: простой список, все цели только с «убить»
                targets = data.Processes
                    .Where(p => !string.IsNullOrWhiteSpace(p))
                    .Select(p => new TargetRule { Name = p.Trim() })
                    .ToList();
            }
            else
            {
                targets = DefaultTargets();
            }

            _targets = targets.GroupBy(t => KeyOf(t.Name)).Select(g => g.First()).ToList();
            _appliedFirewall = data.AppliedFirewall ?? new List<string>();
            _appliedBans = data.AppliedBans ?? new List<string>();
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static List<TargetRule> DefaultTargets() =>
        DefaultNames.Select(n => new TargetRule { Name = n }).ToList();

    private sealed class ConfigData
    {
        public bool Enabled { get; set; } = true;
        public string? PasswordHash { get; set; }
        public string? Theme { get; set; }
        public string? Language { get; set; }
        public List<TargetRule>? Targets { get; set; }
        public List<string>? Processes { get; set; }          // только для чтения старого формата
        public List<string>? AppliedFirewall { get; set; }
        public List<string>? AppliedBans { get; set; }
    }
}
