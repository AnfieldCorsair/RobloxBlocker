namespace RobloxBlocker;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        // Одна копия приложения на пользователя
        using var mutex = new Mutex(true, @"Local\RobloxBlocker_SingleInstance", out bool isFirst);
        if (!isFirst)
            return;

        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        // При автозапуске (ключ --tray) окно не показываем, живём только в трее
        bool startHidden = args.Any(a => a.Equals("--tray", StringComparison.OrdinalIgnoreCase));
        Application.Run(new TrayApp(showWindow: !startHidden));
    }
}
