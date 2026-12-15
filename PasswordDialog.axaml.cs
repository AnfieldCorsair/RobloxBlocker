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
    private TextBlock _passwordLabel = null!;
    private TextBlock _confirmPasswordLabel = null!;
    private Button _cancelButton = null!;
    private Button _continueButton = null!;
    private string _language = "English";

    public string Password => _passwordEntry.Text ?? string.Empty;

    public PasswordDialog() : this("Roblox Blocker", confirmNew: false)
    {
    }

    public PasswordDialog(string title, bool confirmNew, string? initialError = null, string language = "English")
    {
        InitializeComponent();
        _confirmNew = confirmNew;
        _language = language;
        Title = Localization.TranslateTitle(language, title);
        _dialogTitle.Text = Localization.TranslateTitle(language, title);
        _promptText.Text = Localization.Get(language, confirmNew ? "PromptNew" : "PromptExisting");
        _passwordLabel.Text = Localization.Get(language, "PasswordLabel");
        _confirmPasswordLabel.Text = Localization.Get(language, "ConfirmPassword");
        _cancelButton.Content = Localization.Get(language, "Cancel");
        _continueButton.Content = Localization.Get(language, "Continue");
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
        _passwordLabel = RequireControl<TextBlock>("PasswordLabel");
        _confirmPasswordLabel = RequireControl<TextBlock>("ConfirmPasswordLabel");
        _cancelButton = RequireControl<Button>("CancelButton");
        _continueButton = RequireControl<Button>("ContinueButton");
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
                ShowError(Localization.Get(_language, "MinLengthError"));
                return;
            }

            if (Password != _confirmationEntry.Text)
            {
                ShowError(Localization.Get(_language, "MismatchError"));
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
            var dialog = new PasswordDialog(title, confirmNew: false, error, config.Language);
            bool accepted = await dialog.ShowDialog<bool>(owner);
            if (!accepted)
                return false;

            if (config.VerifyPassword(dialog.Password))
                return true;

            error = Localization.Get(config.Language, "WrongPassword");
        }
    }

    public static async Task<bool> SetNewAsync(Config config, Window owner, string title)
    {
        string? error = null;
        while (true)
        {
            var dialog = new PasswordDialog(title, confirmNew: true, initialError: error, language: config.Language);
            bool accepted = await dialog.ShowDialog<bool>(owner);
            if (!accepted)
                return false;

            try
            {
                config.SetPassword(dialog.Password);
                return true;
            }
            catch (Exception ex)
            {
                error = $"{Localization.Get(config.Language, "PasswordSaveFailed")}: {ex.Message}";
            }
        }
    }
}
