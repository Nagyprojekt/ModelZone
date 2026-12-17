using System.Windows;
using LegoMakettApp.Data;
using LegoMakettApp.Services;
using LegoMakettApp.ViewModels;
using LegoMakettApp.Windows;

namespace LegoMakettApp;

public partial class App : Application
{
    private readonly AuthorizationService _authorization = new();
    private readonly UserSessionService _session = new();
    private AuthenticationService? _authentication;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        try
        {
            _authentication = new AuthenticationService(new AppDbContextFactory(), _authorization);
            await _authentication.InitializeAsync();

            if (await _authentication.IsInitialAdministratorRequiredAsync())
            {
                var setupWindow = new AdminSetupWindow(new InitialAdminSetupViewModel(_authentication));
                if (setupWindow.ShowDialog() != true)
                {
                    Shutdown();
                    return;
                }
            }
            else if (await _authentication.IsLegacyAdministratorMigrationRequiredAsync())
            {
                var migrationWindow = new LegacyAdminEmailWindow(
                    new LegacyAdminEmailViewModel(_authentication));
                if (migrationWindow.ShowDialog() != true)
                {
                    Shutdown();
                    return;
                }
            }

            ShowLoginWindow();
        }
        catch (Exception exception)
        {
            MessageBox.Show(
                $"Az alkalmazás hitelesítési adatbázisa nem indítható el:\n{exception.Message}",
                "Indítási hiba",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown();
        }
    }

    private void ShowLoginWindow()
    {
        var authentication = _authentication
            ?? throw new InvalidOperationException("A hitelesítési szolgáltatás nincs inicializálva.");
        var loginWindow = new LoginWindow(new LoginViewModel(authentication));
        loginWindow.Authenticated += user =>
        {
            _session.SignIn(user);
            var mainWindow = new MainWindow(authentication, _session, _authorization);
            mainWindow.LogoutRequested += () =>
            {
                mainWindow.Close();
                ShowLoginWindow();
            };
            mainWindow.Closed += (_, _) =>
            {
                if (_session.CurrentUser != null)
                    Shutdown();
            };

            MainWindow = mainWindow;
            mainWindow.Show();
            loginWindow.Close();
        };

        MainWindow = loginWindow;
        loginWindow.Closed += (_, _) =>
        {
            if (_session.CurrentUser == null)
                Shutdown();
        };
        loginWindow.Show();
    }
}
