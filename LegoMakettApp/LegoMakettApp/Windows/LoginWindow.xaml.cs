using System.Windows;
using System.Windows.Input;
using LegoMakettApp.Models;
using LegoMakettApp.ViewModels;

namespace LegoMakettApp.Windows;

public partial class LoginWindow : Window
{
    private readonly LoginViewModel _viewModel;

    public event Action<AuthenticatedUser>? Authenticated;

    public LoginWindow(LoginViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = _viewModel;
        Loaded += (_, _) => EmailBox.Focus();
    }

    private async void SignIn_Click(object sender, RoutedEventArgs e)
    {
        SignInButton.IsEnabled = false;
        try
        {
            var user = await _viewModel.SignInAsync(EmailBox.Text, PasswordBox.Password);
            if (user == null)
                return;

            Authenticated?.Invoke(user);
            Close();
        }
        catch (Exception exception)
        {
            MessageBox.Show(
                $"A bejelentkezés során adatbázishiba történt:\n{exception.Message}",
                "Bejelentkezési hiba",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        finally
        {
            PasswordBox.Clear();
            SignInButton.IsEnabled = true;
        }
    }

    private void Input_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            SignIn_Click(sender, e);
        }
    }
}
