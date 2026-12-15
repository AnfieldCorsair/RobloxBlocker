using System.Diagnostics;

namespace RobloxBlocker;

/// <summary>
/// Уровень 2: блокировка сети через брандмауэр Windows.
/// Правило привязано к пути exe, в обе стороны (входящий и исходящий трафик).
/// </summary>
public static class Firewall
{
    private const string RulePrefix = "RBlk: ";
    private static readonly string NetshPath = Path.Combine(Environment.SystemDirectory, "netsh.exe");

    public static bool AddBlock(string exePath, out string error)
    {
        if (!RemoveBlock(exePath, out error))
            return false;

        string name = RulePrefix + exePath;
        foreach (string dir in new[] { "out", "in" })
        {
            if (!Netsh($"advfirewall firewall add rule name=\"{name}\" dir={dir} action=block program=\"{exePath}\" enable=yes profile=any", out error))
                return false;
        }

        error = "";
        return true;
    }

    public static bool RemoveBlock(string exePath, out string error)
    {
        string name = RulePrefix + exePath;
        if (!File.Exists(NetshPath))
        {
            error = "netsh.exe was not found in the Windows system directory";
            return false;
        }

        // netsh reports a non-zero exit code when no matching rule exists; treat that as already clean.
        if (!Netsh($"advfirewall firewall show rule name=\"{name}\"", out _))
        {
            error = "";
            return true;
        }

        return Netsh($"advfirewall firewall delete rule name=\"{name}\" program=\"{exePath}\"", out error);
    }

    private static bool Netsh(string arguments, out string error)
    {
        try
        {
            var psi = new ProcessStartInfo(NetshPath, arguments)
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
