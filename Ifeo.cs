using Microsoft.Win32;

namespace RobloxBlocker;

/// <summary>
/// Уровень 3: запрет запуска (мой вариант третьего уровня).
/// Через Image File Execution Options в HKLM: у exe ставится отладчик
/// "cmd.exe /c rem". Система запускает его вместо программы, и тот сразу
/// завершается, не выполнив ничего. Действует при любом пути запуска,
/// в том числе через лаунчер, и переживает перезагрузку.
/// </summary>
public static class Ifeo
{
    private const string BaseKey = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options";
    private const string ValueName = "Debugger";

    /// <summary>Наша метка: по ней отличаем свои записи от чужих отладчиков.</summary>
    public static readonly string Marker = $"\"{Path.Combine(Environment.SystemDirectory, "cmd.exe")}\" /c rem";

    public static bool Set(string exeName, bool ban, out string error)
    {
        error = "";
        string subKey = BaseKey + "\\" + exeName;

        try
        {
            if (ban)
            {
                using var key = Registry.LocalMachine.CreateSubKey(subKey);
                string? current = key.GetValue(ValueName) as string;
                if (current != null && !string.Equals(current, Marker, StringComparison.OrdinalIgnoreCase))
                {
                    error = $"A different debugger is already configured for this file: {current}";
                    return false;
                }

                key.SetValue(ValueName, Marker, RegistryValueKind.String);
                return true;
            }

            // снятие: удаляем только свою запись, чужие не трогаем
            bool empty;
            using (var key = Registry.LocalMachine.OpenSubKey(subKey, writable: true))
            {
                if (key == null) return true;

                if (key.GetValue(ValueName) is string current &&
                    string.Equals(current, Marker, StringComparison.OrdinalIgnoreCase))
                {
                    key.DeleteValue(ValueName, throwOnMissingValue: false);
                }

                empty = key.ValueCount == 0 && key.SubKeyCount == 0;
            }

            if (empty)
                Registry.LocalMachine.DeleteSubKey(subKey, throwOnMissingSubKey: false);

            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }
}
