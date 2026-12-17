using System.Windows;
using LegoMakettApp.ViewModels;

namespace LegoMakettApp.Windows;

public partial class LegacyAdminEmailWindow : Window
{
    private readonly LegacyAdminEmailViewModel _viewModel;

    public LegacyAdminEmailWindow(LegacyAdminEmailViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        Loaded += (_, _) => LegacyUserNameBox.Focus();
    }

    private async void Migrate_Click(object sender, RoutedEventArgs e)
    {
        MigrateButton.IsEnabled = false;
        ErrorText.Text = string.Empty;
        try
        {
            await _viewModel.MigrateAsync(
                LegacyUserNameBox.Text,
                PasswordBox.Password,
                EmailBox.Text);
            DialogResult = true;
        }
        catch (Exception exception)
        {
            ErrorText.Text = exception.Message;
        }
        finally
        {
            PasswordBox.Clear();
            MigrateButton.IsEnabled = true;
        }
    }
}
