using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using LegoMakettApp.Models;
using LegoMakettApp.Services;
using LegoMakettApp.Views;
using LegoMakettApp.Windows;

namespace LegoMakettApp;

public partial class MainWindow : Window
{
    private readonly AuthenticationService _authenticationService;
    private readonly UserSessionService _session;
    private readonly AuthorizationService _authorization;
    private readonly AuthenticatedUser _currentUser;
    private readonly WorkshopStore _store;
    private readonly DashboardView _dashboardView;
    private readonly OrdersView _ordersView;
    private readonly ProductsView _productsView;
    private readonly CustomersView _customersView;
    private readonly InventoryView _inventoryView;

    public event Action? LogoutRequested;

    public MainWindow(
        AuthenticationService authenticationService,
        UserSessionService session,
        AuthorizationService authorization)
    {
        InitializeComponent();

        _authenticationService = authenticationService;
        _session = session;
        _authorization = authorization;
        _currentUser = session.CurrentUser
            ?? throw new InvalidOperationException("Bejelentkezett felhasználó nélkül a főablak nem nyitható meg.");
        _store = new WorkshopStore(
            _currentUser,
            authorization,
            authenticationService: authenticationService);

        _dashboardView = new DashboardView(_store);
        _ordersView = new OrdersView(_store);
        _productsView = new ProductsView(_store);
        _customersView = new CustomersView(_store);
        _inventoryView = new InventoryView(_store);

        _dashboardView.NavigateToOrdersRequested += () => NavOrders.IsChecked = true;
        _dashboardView.NavigateToInventoryRequested += () => NavInventory.IsChecked = true;
        _store.DataChanged += UpdateShellIndicators;

        SidebarDateText.Text = DateTime.Now.ToString("yyyy.MM.dd.");
        CurrentUserText.Text = $"{_currentUser.DisplayName} · {_currentUser.RoleLabel}";
        ApplyPermissions();
        SelectInitialView();
        UpdateShellIndicators();

        Loaded += MainWindow_Loaded;
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        await LoadDataSafelyAsync();
    }

    private async Task LoadDataSafelyAsync()
    {
        try
        {
            await _store.LoadAllAsync();
        }
        catch (Exception ex)
        {
            var source = _store.Settings.UseMockData
                ? $"a helyi SQLite-adatbázisból ({LegoMakettApp.Data.AppDbContextFactory.DatabasePath})"
                : $"a backendről ({_store.Settings.BaseUrl})";
            MessageBox.Show(
                $"Nem sikerült betölteni az adatokat {source}:\n{ex.Message}\n\nEllenőrizd az adatbázis elérési útját vagy az appsettings.json beállításait!",
                "Adatbetöltési hiba",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

    private void UpdateShellIndicators()
    {
        SidebarOrderBadge.Text = _store.Orders.Count.ToString();

        var lowCount = _store.Products.Count(p => p.IsLowStock);
        SidebarLowStockBadge.Text = lowCount.ToString();
        LowStockBadgeBorder.Visibility = lowCount > 0 ? Visibility.Visible : Visibility.Collapsed;

        if (_store.Settings.UseMockData)
        {
            SidebarBackendModeText.Text = "Tárolás: helyi SQLite";
            ConnectionModePillText.Text = "SQLITE HELYI";
            ConnectionModePill.Background = new SolidColorBrush(Color.FromRgb(254, 243, 199));
            ConnectionModePillText.Foreground = new SolidColorBrush(Color.FromRgb(146, 64, 14));
        }
        else
        {
            SidebarBackendModeText.Text = $"API: {_store.Settings.BaseUrl}";
            ConnectionModePillText.Text = "BACKEND API";
            ConnectionModePill.Background = new SolidColorBrush(Color.FromRgb(220, 252, 231));
            ConnectionModePillText.Foreground = new SolidColorBrush(Color.FromRgb(22, 101, 52));
        }
    }

    private void ApplyPermissions()
    {
        NavDashboard.Visibility = Can(AppPermission.ViewDashboard) ? Visibility.Visible : Visibility.Collapsed;
        NavOrders.Visibility = Can(AppPermission.ManageOrders) ? Visibility.Visible : Visibility.Collapsed;
        NavProducts.Visibility = Can(AppPermission.ManageProducts) ? Visibility.Visible : Visibility.Collapsed;
        NavCustomers.Visibility = Can(AppPermission.ManageCustomers) ? Visibility.Visible : Visibility.Collapsed;
        NavInventory.Visibility = Can(AppPermission.ManageInventory) ? Visibility.Visible : Visibility.Collapsed;
        UserManagementButton.Visibility = Can(AppPermission.ManageUsers) ? Visibility.Visible : Visibility.Collapsed;
        BackendSettingsButton.Visibility = Can(AppPermission.ManageBackend) ? Visibility.Visible : Visibility.Collapsed;
        QuickNewOrderButton.Visibility = Can(AppPermission.ManageOrders) ? Visibility.Visible : Visibility.Collapsed;
        ConnectionModePill.IsHitTestVisible = Can(AppPermission.ManageBackend);
        ConnectionModePill.Cursor = Can(AppPermission.ManageBackend) ? Cursors.Hand : Cursors.Arrow;
    }

    private void SelectInitialView()
    {
        if (Can(AppPermission.ViewDashboard))
        {
            NavDashboard.IsChecked = true;
            MainContentHost.Content = _dashboardView;
            TopBreadcrumbText.Text = "Áttekintés — Napi műhely összesítő";
        }
        else if (Can(AppPermission.ManageOrders))
        {
            NavOrders.IsChecked = true;
            MainContentHost.Content = _ordersView;
            TopBreadcrumbText.Text = "Rendelések — Vásárlói csomagok és státuszok";
        }
        else
        {
            NavProducts.IsChecked = true;
            MainContentHost.Content = _productsView;
            TopBreadcrumbText.Text = "Termékek — LEGO® és Makett katalógus";
        }
    }

    private bool Can(AppPermission permission) => _authorization.Can(_currentUser, permission);

    private bool NavigateWhenAllowed(AppPermission permission)
    {
        if (Can(permission))
            return true;

        SelectInitialView();
        return false;
    }

    private void NavDashboard_Checked(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        if (!NavigateWhenAllowed(AppPermission.ViewDashboard)) return;
        MainContentHost.Content = _dashboardView;
        TopBreadcrumbText.Text = "Áttekintés — Napi műhely összesítő";
    }

    private void NavOrders_Checked(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        if (!NavigateWhenAllowed(AppPermission.ManageOrders)) return;
        MainContentHost.Content = _ordersView;
        TopBreadcrumbText.Text = "Rendelések — Vásárlói csomagok és státuszok";
    }

    private void NavProducts_Checked(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        if (!NavigateWhenAllowed(AppPermission.ManageProducts)) return;
        MainContentHost.Content = _productsView;
        TopBreadcrumbText.Text = "Termékek — LEGO® és Makett katalógus";
    }

    private void NavCustomers_Checked(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        if (!NavigateWhenAllowed(AppPermission.ManageCustomers)) return;
        MainContentHost.Content = _customersView;
        TopBreadcrumbText.Text = "Vásárlók — Gyűjtői törzsvendégek";
    }

    private void NavInventory_Checked(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        if (!NavigateWhenAllowed(AppPermission.ManageInventory)) return;
        MainContentHost.Content = _inventoryView;
        TopBreadcrumbText.Text = "Készlet — Raktárkészlet és utánrendelés";
    }

    private void QuickNewOrder_Click(object sender, RoutedEventArgs e)
    {
        if (!Can(AppPermission.ManageOrders)) return;
        NavOrders.IsChecked = true;
        _ordersView.OpenNewOrderDialog();
    }

    private async void RefreshAll_Click(object sender, RoutedEventArgs e)
    {
        await LoadDataSafelyAsync();
    }

    private async void OpenBackendSettings_Click(object sender, RoutedEventArgs e)
    {
        await OpenSettingsWindowAsync();
    }

    private async void ConnectionModePill_Click(object sender, MouseButtonEventArgs e)
    {
        await OpenSettingsWindowAsync();
    }

    private async Task OpenSettingsWindowAsync()
    {
        if (!Can(AppPermission.ManageBackend)) return;

        var dialog = new BackendSettingsWindow(_store)
        {
            Owner = this
        };

        if (dialog.ShowDialog() == true && dialog.UpdatedSettings != null)
        {
            try
            {
                await _store.SaveSettingsAndReloadAsync(dialog.UpdatedSettings);
                UpdateShellIndicators();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"A beállítások mentésre kerültek, de az újratöltés sikertelen:\n{ex.Message}",
                    "Adatforrás hiba",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                UpdateShellIndicators();
            }
        }
    }

    private void OpenUserManagement_Click(object sender, RoutedEventArgs e)
    {
        if (!Can(AppPermission.ManageUsers)) return;

        var dialog = new UserManagementWindow(_authenticationService, _currentUser)
        {
            Owner = this
        };
        dialog.ShowDialog();
    }

    private void Logout_Click(object sender, RoutedEventArgs e)
    {
        _session.SignOut();
        LogoutRequested?.Invoke();
    }
}
