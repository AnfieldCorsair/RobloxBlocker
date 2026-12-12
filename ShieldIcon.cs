using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace RobloxBlocker;

/// <summary>Рисует иконку-щиток: синий с галочкой (работает) или серый с минусом (выключено).</summary>
public static class ShieldIcon
{
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyIcon(IntPtr hIcon);

    public static Icon Create(bool enabled)
    {
        using var bmp = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);

            Color color = enabled ? Color.FromArgb(30, 120, 255) : Color.FromArgb(120, 120, 120);
            PointF[] shield =
            {
                new PointF(16, 1), new PointF(29, 5), new PointF(29, 17), new PointF(25, 24),
                new PointF(16, 31), new PointF(7, 24), new PointF(3, 17), new PointF(3, 5),
            };

            using (var brush = new SolidBrush(color))
                g.FillPolygon(brush, shield);

            using var pen = new Pen(Color.White, 3f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            if (enabled)
                g.DrawLines(pen, new[] { new PointF(9, 16), new PointF(14, 21), new PointF(23, 11) });
            else
                g.DrawLine(pen, 9, 16, 23, 16);
        }

        // GetHicon создаёт нативный хэндл; копируем в управляемый Icon и освобождаем хэндл
        IntPtr hIcon = bmp.GetHicon();
        try
        {
            return (Icon)Icon.FromHandle(hIcon).Clone();
        }
        finally
        {
            DestroyIcon(hIcon);
        }
    }
}
