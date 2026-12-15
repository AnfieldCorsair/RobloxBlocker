using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;

namespace RobloxBlocker;

public partial class RestoreRulesDialog : Window
{
    public RestoreRulesDialog() : this("English") { }

    public RestoreRulesDialog(string language)
    {
        AvaloniaXamlLoader.Load(this);
        Title = Localization.Get(language, "RestoreWindowTitle");
        this.FindControl<TextBlock>("RestoreTitle")!.Text = Localization.Get(language, "RestoreTitle");
        this.FindControl<TextBlock>("RestoreDescription")!.Text = Localization.Get(language, "RestoreDescription");
        this.FindControl<TextBlock>("RestoreKeep")!.Text = Localization.Get(language, "RestoreKeep");
        this.FindControl<TextBlock>("RestoreFailure")!.Text = Localization.Get(language, "RestoreFailure");
        this.FindControl<Button>("CancelButton")!.Content = Localization.Get(language, "Cancel");
        this.FindControl<Button>("RestoreAllButton")!.Content = Localization.Get(language, "RestoreAll");
    }

    private void CancelClicked(object? sender, RoutedEventArgs e) => Close(false);
    private void ConfirmClicked(object? sender, RoutedEventArgs e) => Close(true);
}
