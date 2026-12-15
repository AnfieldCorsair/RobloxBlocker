namespace RobloxBlocker;

internal static class Localization
{
    private static readonly Dictionary<string, (string En, string Ru)> Text = new(StringComparer.Ordinal)
    {
        ["Subtitle"] = ("Manage process, network, and launch restrictions", "Управление процессами, сетью и запретом запуска"),
        ["Protection"] = ("Protection enabled", "Защита включена"),
        ["Autostart"] = ("Start with Windows", "Запускать вместе с Windows"),
        ["ChangePassword"] = ("Change password", "Изменить пароль"),
        ["RestoreRules"] = ("Restore all rules", "Снять все правила"),
        ["BlockedTitle"] = ("Blocked processes", "Блокируемые процессы"),
        ["BlockedHint"] = ("Choose what Roblox processes should be restricted.", "Выберите ограничения для процессов Roblox."),
        ["Process"] = ("Process", "Процесс"),
        ["Terminate"] = ("Terminate", "Завершать"),
        ["Network"] = ("Network", "Сеть"),
        ["Launch"] = ("Block launch", "Запрет запуска"),
        ["TargetPlaceholder"] = ("Process name, e.g. Example.exe", "Имя процесса, например Example.exe"),
        ["AddProcess"] = ("Add process", "Добавить процесс"),
        ["TreeTitle"] = ("Process tree", "Дерево процессов"),
        ["TreeHint"] = ("Select child processes to add them as targets.", "Отметьте дочерние процессы, чтобы добавить их в список."),
        ["Refresh"] = ("Refresh", "Обновить"),
        ["AddChecked"] = ("Add checked", "Добавить отмеченные"),
        ["ActivityLog"] = ("Activity log", "Журнал событий"),
        ["Clear"] = ("Clear", "Очистить"),
        ["Theme"] = ("Theme", "Тема"),
        ["Language"] = ("Language", "Язык"),
        ["Light"] = ("Light", "Светлая"),
        ["Dark"] = ("Dark", "Тёмная"),
        ["English"] = ("English", "Английский"),
        ["Russian"] = ("Russian", "Русский"),
        ["AdminYes"] = ("Administrator privileges are available.", "Права администратора доступны."),
        ["AdminNo"] = ("Administrator privileges are not available; firewall and launch restrictions may fail.", "Нет прав администратора; правила брандмауэра и запрета запуска могут не примениться."),
        ["NoPassword"] = ("No settings password is set.", "Пароль настроек не задан."),
        ["On"] = ("On", "Вкл."),
        ["Remove"] = ("Remove", "Удалить"),
        ["PasswordLabel"] = ("Password", "Пароль"),
        ["ConfirmPassword"] = ("Confirm password", "Подтвердите пароль"),
        ["Cancel"] = ("Cancel", "Отмена"),
        ["Continue"] = ("Continue", "Продолжить"),
        ["RestoreTitle"] = ("Restore all managed restrictions?", "Снять все управляемые ограничения?"),
        ["RestoreDescription"] = ("This disables protection and removes Roblox Blocker firewall and launch-block rules for every tracked application.", "Защита будет отключена, а правила брандмауэра и запрета запуска Roblox Blocker удалены для всех отслеживаемых приложений."),
        ["RestoreKeep"] = ("Your target list and settings password will be kept. You can enable protection again later.", "Список целей и пароль настроек сохранятся. Защиту можно включить снова позже."),
        ["RestoreFailure"] = ("If Windows refuses to remove a rule, the app will report it and keep the failed entry for another cleanup attempt.", "Если Windows не позволит удалить правило, приложение сообщит об этом и сохранит запись для повторной очистки."),
        ["RestoreAll"] = ("Restore all", "Снять все"),
        ["RestoreWindowTitle"] = ("Restore all app rules", "Снять все правила приложений"),
        ["FirstRun"] = ("First run: set a settings password", "Первый запуск: задайте пароль настроек"),
        ["Unlock"] = ("Unlock settings", "Разблокировать настройки"),
        ["ChangeSettings"] = ("Change settings password", "Изменить пароль настроек"),
        ["SetNew"] = ("Set a new settings password", "Задать новый пароль настроек"),
        ["ConfirmExit"] = ("Confirm exit", "Подтвердите выход"),
        ["PromptNew"] = ("Create a password to protect settings.", "Создайте пароль для защиты настроек."),
        ["PromptExisting"] = ("Enter your settings password.", "Введите пароль настроек."),
        ["MinLengthError"] = ("Password must be at least 6 characters long.", "Пароль должен содержать не менее 6 символов."),
        ["MismatchError"] = ("The passwords do not match.", "Пароли не совпадают."),
        ["WrongPassword"] = ("Incorrect password. Please try again.", "Неверный пароль. Попробуйте ещё раз."),
        ["SavedPassword"] = ("Settings password saved and verified.", "Пароль настроек сохранён и проверен."),
        ["PasswordSaveFailed"] = ("Could not save the password", "Не удалось сохранить пароль"),
        ["RestoreTooltip"] = ("Disable protection and remove Roblox Blocker firewall and launch rules.", "Отключить защиту и удалить правила брандмауэра и запрета запуска Roblox Blocker."),
        ["TreeLoading"] = ("Reading the process list…", "Чтение списка процессов…"),
        ["NoProcesses"] = ("No target processes are currently running.", "Целевые процессы сейчас не запущены."),
        ["TreeError"] = ("Could not read the process list", "Не удалось прочитать список процессов"),
        ["LanguageChanged"] = ("Language preference saved.", "Язык интерфейса сохранён."),
        ["TrayEnabled"] = ("Roblox Blocker — protection enabled", "Roblox Blocker — защита включена"),
        ["TrayDisabled"] = ("Roblox Blocker — protection disabled", "Roblox Blocker — защита выключена"),
        ["TrayOpen"] = ("Open", "Открыть"),
        ["TrayHide"] = ("Hide window", "Скрыть окно"),
        ["TrayExit"] = ("Exit", "Выход")
    };

    public static string Get(string language, string key)
    {
        if (!Text.TryGetValue(key, out var value)) return key;
        return language == "Russian" ? value.Ru : value.En;
    }

    public static string TranslateTitle(string language, string title) => title switch
    {
        "First run: set a settings password" => Get(language, "FirstRun"),
        "Unlock settings" => Get(language, "Unlock"),
        "Change settings password" => Get(language, "ChangeSettings"),
        "Set a new settings password" => Get(language, "SetNew"),
        "Confirm exit" => Get(language, "ConfirmExit"),
        _ => title,
    };
}
