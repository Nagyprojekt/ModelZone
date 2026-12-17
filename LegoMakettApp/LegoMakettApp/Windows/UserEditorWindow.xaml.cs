using System.Windows;
using LegoMakettApp.Models;

namespace LegoMakettApp.Windows;

public partial class UserEditorWindow : Window
{
    private sealed record RoleChoice(UserRole Role, string Label);
    private string _password = string.Empty;

    public string Email => EmailBox.Text.Trim();
    public string DisplayName => DisplayNameBox.Text.Trim();
    public UserRole Role => (UserRole)RoleCombo.SelectedValue;
    public string Password => _password;

    public UserEditorWindow(UserSummary? user = null)
    {
        InitializeComponent();

        RoleCombo.ItemsSource = new[]
        {
            new RoleChoice(UserRole.Administrator, "Adminisztrátor"),
            new RoleChoice(UserRole.Clerk, "Ügyintéző"),
            new RoleChoice(UserRole.Stockkeeper, "Raktáros")
        };

        if (user == null)
        {
            RoleCombo.SelectedValue = UserRole.Clerk;
            return;
        }

        Title = $"Felhasználó módosítása — {user.Email ?? "E-mail-cím megadása"}";
        HeadingText.Text = "Felhasználó módosítása";
        PasswordLabel.Text = "Új jelszó (üresen hagyva változatlan)";
        EmailBox.Text = user.Email ?? string.Empty;
        DisplayNameBox.Text = user.DisplayName;
        RoleCombo.SelectedValue = user.Role;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        ValidationErrorText.Text = string.Empty;
        if (PasswordBox.Password.Length > 0 &&
            !string.Equals(PasswordBox.Password, ConfirmPasswordBox.Password, StringComparison.Ordinal))
        {
            ValidationErrorText.Text = "A megadott jelszavak nem egyeznek.";
            return;
        }

        _password = PasswordBox.Password;
        PasswordBox.Clear();
        ConfirmPasswordBox.Clear();
        DialogResult = true;
    }
}
