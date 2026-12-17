using System.Windows;
using LegoMakettApp.ViewModels;

namespace LegoMakettApp.Windows;

public partial class AdminSetupWindow : Window
{
    private readonly InitialAdminSetupViewModel _viewModel;

    public AdminSetupWindow(InitialAdminSetupViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = _viewModel;
    }

    private async void Create_Click(object sender, RoutedEventArgs e)
    {
        CreateButton.IsEnabled = false;
        try
        {
            var created = await _viewModel.CreateAsync(
                EmailBox.Text,
                DisplayNameBox.Text,
                PasswordBox.Password,
                ConfirmPasswordBox.Password);
            if (!created)
                return;

            PasswordBox.Clear();
            ConfirmPasswordBox.Clear();
            DialogResult = true;
        }
        catch (Exception exception)
        {
            MessageBox.Show(
                $"Az adminisztrátori fiók nem hozható létre:\n{exception.Message}",
                "Inicializálási hiba",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        finally
        {
            PasswordBox.Clear();
            ConfirmPasswordBox.Clear();
            CreateButton.IsEnabled = true;
        }
    }
}
