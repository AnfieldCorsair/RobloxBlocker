using System.Diagnostics;

namespace RobloxBlocker;

/// <summary>
/// Уровень 2: блокировка сети через брандмауэр Windows.
/// Правило привязано к пути exe, в обе стороны (входящий и исходящий трафик).
/// </summary>
public static class Firewall
{
    private const string RulePrefix = "RBlk: ";

    public static bool AddBlock(string exePath, out string error)
    {
        RemoveBlock(exePath); // на случай старых дублей

        string name = RulePrefix + exePath;
        foreach (string dir in new[] { "out", "in" })
        {
            if (!Netsh($"advfirewall firewall add rule name=\"{name}\" dir={dir} action=block program=\"{exePath}\" enable=yes profile=any", out error))
                return false;
        }

        error = "";
        return true;
    }

    public static void RemoveBlock(string exePath)
    {
        // если правила нет, netsh вернёт ошибку - это нормально
        Netsh($"advfirewall firewall delete rule name=\"{RulePrefix}{exePath}\" program=\"{exePath}\"", out _);
    }

    private static bool Netsh(string arguments, out string error)
    {
        try
        {
            var psi = new ProcessStartInfo("netsh.exe", arguments)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
            };

            using var proc = Process.Start(psi);
            if (proc == null)
            {
                error = "Could not start netsh";
                return false;
            }

            proc.WaitForExit();
            if (proc.ExitCode == 0)
            {
                error = "";
                return true;
            }

            error = $"netsh returned exit code {proc.ExitCode}";
            return false;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }
}
