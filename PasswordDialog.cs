using System.Drawing;
using System.Windows.Forms;

namespace RobloxBlocker;

/// <summary>Диалог ввода и установки пароля настроек.</summary>
public sealed class PasswordDialog : Form
{
    private const int MinLength = 6;
    private const int WrongPasswordDelayMs = 2000;

    private readonly TextBox _first;
    private readonly TextBox? _second;

    private PasswordDialog(string title, string prompt, bool confirmNew)
    {
        Text = title;
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = true;
        TopMost = true;
        ClientSize = new Size(360, confirmNew ? 190 : 140);
        Font = new Font("Segoe UI", 9f);

        var label = new Label { Text = prompt, AutoSize = true, Location = new Point(12, 12) };
        Controls.Add(label);

        _first = new TextBox { UseSystemPasswordChar = true, Location = new Point(12, 36), Width = 336 };
        Controls.Add(_first);

        if (confirmNew)
        {
            var label2 = new Label { Text = "Confirm password:", AutoSize = true, Location = new Point(12, 68) };
            Controls.Add(label2);

            _second = new TextBox { UseSystemPasswordChar = true, Location = new Point(12, 92), Width = 336 };
            Controls.Add(_second);
        }

        int buttonsTop = confirmNew ? 130 : 80;
        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Location = new Point(180, buttonsTop), Width = 80 };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Location = new Point(268, buttonsTop), Width = 80 };
        Controls.Add(ok);
        Controls.Add(cancel);
        AcceptButton = ok;
        CancelButton = cancel;
    }

    private string Password => _first.Text;

    /// <summary>Запрашивает существующий пароль. Возвращает true только при верном пароле.</summary>
    public static bool Ask(Config config, string title)
    {
        while (true)
        {
            using var dlg = new PasswordDialog(title, "Enter password:", confirmNew: false);
            if (dlg.ShowDialog() != DialogResult.OK)
                return false;

            if (config.VerifyPassword(dlg.Password))
                return true;

            MessageBox.Show("Incorrect password", title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            // задержка против перебора
            Thread.Sleep(WrongPasswordDelayMs);
        }
    }

    /// <summary>Просит ввести новый пароль дважды. Возвращает true, если пароль сохранён.</summary>
    public static bool SetNew(Config config, string title)
    {
        while (true)
        {
            using var dlg = new PasswordDialog(title, "Create a settings password:", confirmNew: true);
            if (dlg.ShowDialog() != DialogResult.OK)
                return false;

            if (dlg.Password.Length < MinLength)
            {
                MessageBox.Show($"Password must be at least {MinLength} characters long", title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                continue;
            }

            if (dlg.Password != dlg._second!.Text)
            {
                MessageBox.Show("Passwords do not match", title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                continue;
            }

            config.SetPassword(dlg.Password);
            return true;
        }
    }
}
