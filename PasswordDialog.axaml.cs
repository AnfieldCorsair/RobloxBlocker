using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;

namespace RobloxBlocker;

public partial class PasswordDialog : Window
{
    private const int MinLength = 6;
    private readonly bool _confirmNew;

    public string Password => PasswordEntry.Text ?? string.Empty;

    public PasswordDialog() : this("Roblox Blocker", confirmNew: false)
    {
    }

    public PasswordDialog(string title, bool confirmNew, string? initialError = null)
    {
        InitializeComponent();
        _confirmNew = confirmNew;
        Title = title;
        DialogTitle.Text = title;
        PromptText.Text = confirmNew ? "Create a password to protect settings." : "Enter your settings password.";
        ConfirmationPanel.IsVisible = confirmNew;

        if (!string.IsNullOrWhiteSpace(initialError))
            ShowError(initialError);

        Opened += (_, _) => PasswordEntry.Focus();
    }

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    private void OnConfirm(object? sender, RoutedEventArgs e)
    {
        if (_confirmNew)
        {
            if (Password.Length < MinLength)
            {
                ShowError($"Password must be at least {MinLength} characters long.");
                return;
            }

            if (Password != ConfirmationEntry.Text)
            {
                ShowError("The passwords do not match.");
                return;
            }
        }

        Close(true);
    }

    private void OnCancel(object? sender, RoutedEventArgs e) => Close(false);

    private void ShowError(string message)
    {
        ErrorText.Text = message;
        ErrorText.IsVisible = true;
    }

    public static async Task<bool> AskAsync(Config config, Window owner, string title)
    {
        string? error = null;
        while (true)
        {
            var dialog = new PasswordDialog(title, confirmNew: false, error);
            bool accepted = await dialog.ShowDialog<bool>(owner);
            if (!accepted)
                return false;

            if (config.VerifyPassword(dialog.Password))
                return true;

            error = "Incorrect password. Please try again.";
        }
    }

    public static async Task<bool> SetNewAsync(Config config, Window owner, string title)
    {
        var dialog = new PasswordDialog(title, confirmNew: true);
        bool accepted = await dialog.ShowDialog<bool>(owner);
        if (!accepted)
            return false;

        config.SetPassword(dialog.Password);
        return true;
    }
}
