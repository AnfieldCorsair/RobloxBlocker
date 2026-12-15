using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;

namespace RobloxBlocker;

public partial class PasswordDialog : Window
{
    private const int MinLength = 6;
    private readonly bool _confirmNew;
    private TextBox _passwordEntry = null!;
    private TextBox _confirmationEntry = null!;
    private TextBlock _dialogTitle = null!;
    private TextBlock _promptText = null!;
    private StackPanel _confirmationPanel = null!;
    private TextBlock _errorText = null!;

    public string Password => _passwordEntry.Text ?? string.Empty;

    public PasswordDialog() : this("Roblox Blocker", confirmNew: false)
    {
    }

    public PasswordDialog(string title, bool confirmNew, string? initialError = null)
    {
        InitializeComponent();
        _confirmNew = confirmNew;
        Title = title;
        _dialogTitle.Text = title;
        _promptText.Text = confirmNew ? "Create a password to protect settings." : "Enter your settings password.";
        _confirmationPanel.IsVisible = confirmNew;

        if (!string.IsNullOrWhiteSpace(initialError))
            ShowError(initialError);

        Opened += (_, _) => _passwordEntry.Focus();
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
        _passwordEntry = RequireControl<TextBox>("PasswordEntry");
        _confirmationEntry = RequireControl<TextBox>("ConfirmationEntry");
        _dialogTitle = RequireControl<TextBlock>("DialogTitle");
        _promptText = RequireControl<TextBlock>("PromptText");
        _confirmationPanel = RequireControl<StackPanel>("ConfirmationPanel");
        _errorText = RequireControl<TextBlock>("ErrorText");
    }

    private T RequireControl<T>(string name) where T : Control =>
        this.FindControl<T>(name)
        ?? throw new InvalidOperationException($"Could not locate Avalonia control '{name}' in PasswordDialog.axaml.");

    private void OnConfirm(object? sender, RoutedEventArgs e)
    {
        if (_confirmNew)
        {
            if (Password.Length < MinLength)
            {
                ShowError($"Password must be at least {MinLength} characters long.");
                return;
            }

            if (Password != _confirmationEntry.Text)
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
        _errorText.Text = message;
        _errorText.IsVisible = true;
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
