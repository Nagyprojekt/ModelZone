using System.Windows;
using System.Windows.Media;
using LegoMakettApp.Models;
using LegoMakettApp.Services;

namespace LegoMakettApp.Windows;

public partial class BackendSettingsWindow : Window
{
    private readonly WorkshopStore _store;

    public BackendSettings? UpdatedSettings { get; private set; }

    public BackendSettingsWindow(WorkshopStore store)
    {
        InitializeComponent();
        _store = store;

        ConfigPathText.Text = $"Konfigurációs fájl: {store.ConfigFilePath}";
        var s = store.Settings;

        UseMockCheck.IsChecked = s.UseMockData;
        BaseUrlBox.Text = s.BaseUrl;
        TimeoutBox.Text = s.TimeoutSeconds.ToString();
        ApiKeyBox.Text = s.ApiKey;
        BearerTokenBox.Text = s.BearerToken;

        HealthEndpointBox.Text = s.Endpoints.Health;
        OrdersEndpointBox.Text = s.Endpoints.Orders;
        ProductsEndpointBox.Text = s.Endpoints.Products;
        CustomersEndpointBox.Text = s.Endpoints.Customers;
    }

    private BackendSettings? BuildSettingsFromForm()
    {
        var baseUrl = BaseUrlBox.Text.Trim();
        if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out _))
        {
            MessageBox.Show("Érvényes URL-t adj meg (pl. https://localhost:5001)!", "Hibás URL", MessageBoxButton.OK, MessageBoxImage.Warning);
            return null;
        }

        if (!int.TryParse(TimeoutBox.Text.Trim(), out var timeout) || timeout < 3)
            timeout = 15;

        return new BackendSettings
        {
            UseMockData = UseMockCheck.IsChecked == true,
            BaseUrl = baseUrl,
            TimeoutSeconds = timeout,
            ApiKey = ApiKeyBox.Text.Trim(),
            BearerToken = BearerTokenBox.Text.Trim(),
            Endpoints = new BackendEndpoints
            {
                Health = string.IsNullOrWhiteSpace(HealthEndpointBox.Text) ? "/api/health" : HealthEndpointBox.Text.Trim(),
                Orders = string.IsNullOrWhiteSpace(OrdersEndpointBox.Text) ? "/api/orders" : OrdersEndpointBox.Text.Trim(),
                Products = string.IsNullOrWhiteSpace(ProductsEndpointBox.Text) ? "/api/products" : ProductsEndpointBox.Text.Trim(),
                Customers = string.IsNullOrWhiteSpace(CustomersEndpointBox.Text) ? "/api/customers" : CustomersEndpointBox.Text.Trim()
            }
        };
    }

    private async void TestConnection_Click(object sender, RoutedEventArgs e)
    {
        var candidate = BuildSettingsFromForm();
        if (candidate == null) return;

        TestResultBorder.Visibility = Visibility.Visible;
        TestResultBorder.Background = new SolidColorBrush(Color.FromRgb(241, 245, 249));
        TestResultText.Foreground = new SolidColorBrush(Color.FromRgb(51, 65, 85));
        TestResultText.Text = "Kapcsolat ellenőrzése folyamatban...";

        var (success, message) = await _store.TestConnectionAsync(candidate);
        TestResultBorder.Background = new SolidColorBrush(success ? Color.FromRgb(220, 252, 231) : Color.FromRgb(254, 226, 226));
        TestResultText.Foreground = new SolidColorBrush(success ? Color.FromRgb(22, 101, 52) : Color.FromRgb(153, 27, 27));
        TestResultText.Text = message;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var settings = BuildSettingsFromForm();
        if (settings == null) return;

        UpdatedSettings = settings;
        DialogResult = true;
    }
}
