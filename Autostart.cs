using System.Diagnostics;
using System.Security;
using System.Security.Principal;
using System.Text;
using Microsoft.Win32;

namespace RobloxBlocker;

/// <summary>
/// Автозапуск через планировщик задач Windows:
///   - старт при входе пользователя в систему, с наивысшими правами (без запроса UAC);
///   - работает и от батареи, и после выхода из сна;
///   - старая запись HKCU\...\Run удаляется, чтобы не было двойного запуска.
/// </summary>
public static class Autostart
{
    private const string TaskName = "RobloxBlocker";
    private const string LegacyRunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string LegacyValueName = "RobloxBlocker";

    public static bool IsEnabled() => RunSchtasks($"/Query /TN \"{TaskName}\"", out _);

    public static void SetEnabled(bool enable)
    {
        RemoveLegacyRunValue();

        if (!enable)
        {
            // отсутствие задачи - не ошибка
            RunSchtasks($"/Delete /TN \"{TaskName}\" /F", out _);
            return;
        }

        string exe = Environment.ProcessPath
            ?? throw new InvalidOperationException("Could not determine the executable path");
        string user = WindowsIdentity.GetCurrent().Name;

        // schtasks принимает XML только в UTF-16
        string file = Path.Combine(Path.GetTempPath(), "RobloxBlocker_task.xml");
        File.WriteAllText(file, BuildTaskXml(exe, user), Encoding.Unicode);
        try
        {
            if (!RunSchtasks($"/Create /TN \"{TaskName}\" /XML \"{file}\" /F", out string output))
                throw new InvalidOperationException("schtasks: " + output);
        }
        finally
        {
            try { File.Delete(file); } catch (Exception) { }
        }
    }

    /// <summary>
    /// Вызывается при старте программы. Переводит старый автозапуск (Run) на планировщик
    /// и обновляет путь к exe, если программу переместили. Возвращает текст, если что-то перенесли.
    /// </summary>
    public static string? SyncOnStartup()
    {
        bool legacy = LegacyRunExists();
        if (!legacy && !IsEnabled())
            return null;

        SetEnabled(true);
        return legacy ? "Startup entry migrated from the registry to Task Scheduler" : null;
    }

    private static string BuildTaskXml(string exe, string user)
    {
        string u = SecurityElement.Escape(user);
        string cmd = SecurityElement.Escape(exe);

        return
$"""
<?xml version="1.0" encoding="UTF-16"?>
<Task version="1.2" xmlns="http://schemas.microsoft.com/windows/2004/02/mit/task">
  <RegistrationInfo>
    <Description>Roblox Blocker: run at user logon with highest privileges</Description>
  </RegistrationInfo>
  <Triggers>
    <LogonTrigger>
      <Enabled>true</Enabled>
      <UserId>{u}</UserId>
      <Delay>PT15S</Delay>
    </LogonTrigger>
  </Triggers>
  <Principals>
    <Principal id="Author">
      <UserId>{u}</UserId>
      <LogonType>InteractiveToken</LogonType>
      <RunLevel>HighestAvailable</RunLevel>
    </Principal>
  </Principals>
  <Settings>
    <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>
    <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>
    <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>
    <AllowHardTerminate>false</AllowHardTerminate>
    <StartWhenAvailable>true</StartWhenAvailable>
    <RunOnlyIfNetworkAvailable>false</RunOnlyIfNetworkAvailable>
    <AllowStartOnDemand>true</AllowStartOnDemand>
    <Enabled>true</Enabled>
    <Hidden>false</Hidden>
    <RunOnlyIfIdle>false</RunOnlyIfIdle>
    <WakeToRun>false</WakeToRun>
    <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>
  </Settings>
  <Actions Context="Author">
    <Exec>
      <Command>{cmd}</Command>
      <Arguments>--tray</Arguments>
    </Exec>
  </Actions>
</Task>
""";
    }

    private static bool LegacyRunExists()
    {
        using var key = Registry.CurrentUser.OpenSubKey(LegacyRunKey, writable: false);
        return key?.GetValue(LegacyValueName) != null;
    }

    private static void RemoveLegacyRunValue()
    {
        using var key = Registry.CurrentUser.OpenSubKey(LegacyRunKey, writable: true);
        if (key?.GetValue(LegacyValueName) != null)
            key.DeleteValue(LegacyValueName, throwOnMissingValue: false);
    }

    private static bool RunSchtasks(string arguments, out string output)
    {
        try
        {
            var psi = new ProcessStartInfo("schtasks.exe", arguments)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };

            using var proc = Process.Start(psi)!;
            string stdout = proc.StandardOutput.ReadToEnd();
            string stderr = proc.StandardError.ReadToEnd();
            proc.WaitForExit();

            output = (stdout + stderr).Trim();
            return proc.ExitCode == 0;
        }
        catch (Exception ex)
        {
            output = ex.Message;
            return false;
        }
    }
}
