using System.Windows;
using System.Windows.Controls;
using LegoMakettApp.Models;
using LegoMakettApp.Services;
using LegoMakettApp.ViewModels;

namespace LegoMakettApp.Windows;

public partial class UserManagementWindow : Window
{
    private readonly UserManagementViewModel _viewModel;

    public UserManagementWindow(
        AuthenticationService authenticationService,
        AuthenticatedUser actor)
    {
        InitializeComponent();
        _viewModel = new UserManagementViewModel(authenticationService, actor);
        DataContext = _viewModel;
        Loaded += Window_Loaded;
    }

    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            await _viewModel.LoadAsync();
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
    }

    private async void Create_Click(object sender, RoutedEventArgs e)
    {
        var editor = new UserEditorWindow()
        {
            Owner = this
        };
        if (editor.ShowDialog() != true)
            return;

        try
        {
            await _viewModel.CreateAsync(
                editor.Email,
                editor.DisplayName,
                editor.Password,
                editor.Role);
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
    }

    private async void Edit_Click(object sender, RoutedEventArgs e)
    {
        if (UsersGrid.SelectedItem is not UserSummary selected)
            return;

        var editor = new UserEditorWindow(selected)
        {
            Owner = this
        };
        if (editor.ShowDialog() != true)
            return;

        try
        {
            await _viewModel.UpdateAsync(
                selected,
                editor.Email,
                editor.DisplayName,
                editor.Role,
                selected.IsEnabled,
                editor.Password.Length == 0 ? null : editor.Password);
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
    }

    private async void ToggleEnabled_Click(object sender, RoutedEventArgs e)
    {
        if (UsersGrid.SelectedItem is not UserSummary selected)
            return;

        try
        {
            await _viewModel.SetEnabledAsync(selected, !selected.IsEnabled);
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
    }

    private void UsersGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        var selected = UsersGrid.SelectedItem as UserSummary;
        EditButton.IsEnabled = selected != null;
        ToggleEnabledButton.IsEnabled = selected != null;
        ToggleEnabledButton.Content = selected?.IsEnabled == true ? "Letiltás" : "Engedélyezés";
    }

    private void ShowError(Exception exception)
    {
        MessageBox.Show(
            exception.Message,
            "Felhasználókezelési hiba",
            MessageBoxButton.OK,
            MessageBoxImage.Warning);
    }
}
