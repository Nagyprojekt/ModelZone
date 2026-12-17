using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using LegoMakettApp.Models;

namespace LegoMakettApp.Services;

public sealed class ApiDataService : IApiDataService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    private BackendSettings _settings;
    private readonly List<ProductItem> _mockProducts = SeedMockProducts();
    private readonly List<OrderItem> _mockOrders = SeedMockOrders();
    private readonly List<CustomerItem> _mockCustomers = SeedMockCustomers();

    public ApiDataService(BackendSettings settings)
    {
        _settings = settings;
    }

    public void UpdateSettings(BackendSettings settings)
    {
        _settings = settings;
    }

    private HttpClient CreateClient(BackendSettings? overrideSettings = null)
    {
        var cfg = overrideSettings ?? _settings;
        var baseUrl = cfg.BaseUrl.TrimEnd('/') + "/";
        var client = new HttpClient
        {
            BaseAddress = new Uri(baseUrl),
            Timeout = TimeSpan.FromSeconds(Math.Max(3, cfg.TimeoutSeconds))
        };

        if (!string.IsNullOrWhiteSpace(cfg.ApiKey))
            client.DefaultRequestHeaders.Add("X-API-Key", cfg.ApiKey.Trim());

        if (!string.IsNullOrWhiteSpace(cfg.BearerToken))
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", cfg.BearerToken.Trim());

        return client;
    }

    private static string CombineEndpoint(string endpoint, string id)
        => $"{endpoint.TrimStart('/')}/{Uri.EscapeDataString(id)}";

    public async Task<(bool Success, string Message)> TestConnectionAsync(BackendSettings settings)
    {
        if (settings.UseMockData)
            return (true, "Helyi SQLite-adatbázis mód aktív (offline tesztüzem).");

        try
        {
            using var client = CreateClient(settings);
            var healthPath = settings.Endpoints.Health.TrimStart('/');
            using var response = await client.GetAsync(healthPath);

            if (response.IsSuccessStatusCode)
                return (true, $"Sikeres kapcsolat! HTTP {(int)response.StatusCode} ({response.ReasonPhrase})");

            return (false, $"A szerver válaszolt, de hibát jelzett: HTTP {(int)response.StatusCode}");
        }
        catch (Exception ex)
        {
            return (false, $"Nem sikerült csatlakozni: {ex.Message}");
        }
    }

    // ==================== ORDERS CRUD ====================

    public async Task<List<OrderItem>> GetOrdersAsync()
    {
        if (_settings.UseMockData)
            return _mockOrders.Select(o => o.Clone()).ToList();

        using var client = CreateClient();
        var result = await client.GetFromJsonAsync<List<OrderItem>>(
            _settings.Endpoints.Orders.TrimStart('/'), JsonOptions);
        return result ?? [];
    }

    public async Task<OrderItem> CreateOrderAsync(OrderItem order)
    {
        if (_settings.UseMockData)
        {
            var copy = order.Clone();
            _mockOrders.Insert(0, copy);
            return copy.Clone();
        }

        using var client = CreateClient();
        using var response = await client.PostAsJsonAsync(
            _settings.Endpoints.Orders.TrimStart('/'), order, JsonOptions);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<OrderItem>(JsonOptions) ?? order;
    }

    public async Task<OrderItem> UpdateOrderAsync(OrderItem order)
    {
        if (_settings.UseMockData)
        {
            var idx = _mockOrders.FindIndex(o => o.OrderId == order.OrderId);
            if (idx >= 0)
                _mockOrders[idx] = order.Clone();
            return order.Clone();
        }

        using var client = CreateClient();
        using var response = await client.PutAsJsonAsync(
            CombineEndpoint(_settings.Endpoints.Orders, order.OrderId), order, JsonOptions);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<OrderItem>(JsonOptions) ?? order;
    }

    public async Task DeleteOrderAsync(string orderId)
    {
        if (_settings.UseMockData)
        {
            _mockOrders.RemoveAll(o => o.OrderId == orderId);
            return;
        }

        using var client = CreateClient();
        using var response = await client.DeleteAsync(
            CombineEndpoint(_settings.Endpoints.Orders, orderId));
        response.EnsureSuccessStatusCode();
    }

    // ==================== PRODUCTS CRUD ====================

    public async Task<List<ProductItem>> GetProductsAsync()
    {
        if (_settings.UseMockData)
            return _mockProducts.Select(p => p.Clone()).ToList();

        using var client = CreateClient();
        var result = await client.GetFromJsonAsync<List<ProductItem>>(
            _settings.Endpoints.Products.TrimStart('/'), JsonOptions);
        return result ?? [];
    }

    public async Task<ProductItem?> GetProductBySkuAsync(string sku)
    {
        if (_settings.UseMockData)
        {
            var match = _mockProducts.FirstOrDefault(p =>
                string.Equals(p.Sku, sku, StringComparison.OrdinalIgnoreCase));
            return match?.Clone();
        }

        using var client = CreateClient();
        using var response = await client.GetAsync(
            CombineEndpoint(_settings.Endpoints.Products, sku));
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ProductItem>(JsonOptions);
    }

    public async Task<ProductItem> CreateProductAsync(ProductItem product)
    {
        if (_settings.UseMockData)
        {
            if (_mockProducts.Any(p => string.Equals(p.Sku, product.Sku, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException($"A(z) '{product.Sku}' cikkszámú termék már létezik.");

            var copy = product.Clone();
            _mockProducts.Insert(0, copy);
            return copy.Clone();
        }

        using var client = CreateClient();
        using var response = await client.PostAsJsonAsync(
            _settings.Endpoints.Products.TrimStart('/'), product, JsonOptions);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ProductItem>(JsonOptions) ?? product;
    }

    public async Task<ProductItem> UpdateProductAsync(ProductItem product)
    {
        if (_settings.UseMockData)
        {
            var idx = _mockProducts.FindIndex(p =>
                string.Equals(p.Sku, product.Sku, StringComparison.OrdinalIgnoreCase));
            if (idx < 0)
                throw new KeyNotFoundException($"A(z) '{product.Sku}' cikkszámú termék nem található.");

            var copy = product.Clone();
            _mockProducts[idx] = copy;
            return copy.Clone();
        }

        using var client = CreateClient();
        using var response = await client.PutAsJsonAsync(
            CombineEndpoint(_settings.Endpoints.Products, product.Sku), product, JsonOptions);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ProductItem>(JsonOptions) ?? product;
    }

    public async Task DeleteProductAsync(string sku)
    {
        if (_settings.UseMockData)
        {
            var removed = _mockProducts.RemoveAll(p =>
                string.Equals(p.Sku, sku, StringComparison.OrdinalIgnoreCase));
            if (removed == 0)
                throw new KeyNotFoundException($"A(z) '{sku}' cikkszámú termék nem található.");
            return;
        }

        using var client = CreateClient();
        using var response = await client.DeleteAsync(
            CombineEndpoint(_settings.Endpoints.Products, sku));
        response.EnsureSuccessStatusCode();
    }

    // ==================== CUSTOMERS CRUD ====================

    public async Task<List<CustomerItem>> GetCustomersAsync()
    {
        if (_settings.UseMockData)
            return _mockCustomers.Select(c => c.Clone()).ToList();

        using var client = CreateClient();
        var result = await client.GetFromJsonAsync<List<CustomerItem>>(
            _settings.Endpoints.Customers.TrimStart('/'), JsonOptions);
        return result ?? [];
    }

    public async Task<CustomerItem> CreateCustomerAsync(CustomerItem customer)
    {
        if (_settings.UseMockData)
        {
            var copy = customer.Clone();
            _mockCustomers.Insert(0, copy);
            return copy.Clone();
        }

        using var client = CreateClient();
        using var response = await client.PostAsJsonAsync(
            _settings.Endpoints.Customers.TrimStart('/'), customer, JsonOptions);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<CustomerItem>(JsonOptions) ?? customer;
    }

    public async Task<CustomerItem> UpdateCustomerAsync(CustomerItem customer)
    {
        if (_settings.UseMockData)
        {
            var idx = _mockCustomers.FindIndex(c => c.CustomerId == customer.CustomerId);
            if (idx >= 0)
                _mockCustomers[idx] = customer.Clone();
            return customer.Clone();
        }

        using var client = CreateClient();
        using var response = await client.PutAsJsonAsync(
            CombineEndpoint(_settings.Endpoints.Customers, customer.CustomerId), customer, JsonOptions);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<CustomerItem>(JsonOptions) ?? customer;
    }

    public async Task DeleteCustomerAsync(string customerId)
    {
        if (_settings.UseMockData)
        {
            _mockCustomers.RemoveAll(c => c.CustomerId == customerId);
            return;
        }

        using var client = CreateClient();
        using var response = await client.DeleteAsync(
            CombineEndpoint(_settings.Endpoints.Customers, customerId));
        response.EnsureSuccessStatusCode();
    }

    // ==================== OFFLINE MINTAADATOK ====================

    private static List<ProductItem> SeedMockProducts() =>
    [
        new() { Sku = "42172", Name = "LEGO Technic McLaren P1", Brand = "LEGO® Technic", Category = "LEGO", SpecLabel = "3 893 db • 18+ • 1:8 szuperautó", Description = "1:8 méretarányú LEGO Technic szuperautó működő 7-sebességes váltóval, V8-as motorral és nyitható pillangóajtókkal.", PriceHuf = 169990, Stock = 6, MinStock = 3, MaxStock = 15, AccentHex = "#F59E0B" },
        new() { Sku = "75375", Name = "LEGO Star Wars Millennium Falcon", Brand = "LEGO® Star Wars", Category = "LEGO", SpecLabel = "921 db • 18+ • Gyűjtői sorozat", Description = "25. évfordulós közepes méretű kiállítható Millennium Falcon állvánnyal és adattáblával.", PriceHuf = 32990, Stock = 11, MinStock = 4, MaxStock = 20, AccentHex = "#D62828" },
        new() { Sku = "10307", Name = "LEGO Icons Eiffel-torony", Brand = "LEGO® Icons", Category = "LEGO", SpecLabel = "10 001 db • 18+ • 149 cm magas", Description = "Monumentális, 149 cm magas Eiffel-torony készlet részletes rácsszerkezettel és párizsi parkosított talapzattal.", PriceHuf = 249990, Stock = 2, MinStock = 3, MaxStock = 10, AccentHex = "#1D63B8" },
        new() { Sku = "60422", Name = "LEGO City Tengerparti kikötő", Brand = "LEGO® City", Category = "LEGO", SpecLabel = "1 226 db • 8+ • Daruval és hajóval", Description = "Részletgazdag kikötői játékszett konténerhajóval, működő rakodódaruval, étteremmel és 8 minifigurával.", PriceHuf = 41990, Stock = 9, MinStock = 4, MaxStock = 20, AccentHex = "#0284C7" },
        new() { Sku = "RV-03861", Name = "Revell Messerschmitt Bf 109 G-6", Brand = "Revell", Category = "Makett", SpecLabel = "1:32 méretarány • 182 alkatrész • 5. szint", Description = "Részletgazdag 1:32-es műanyag repülőgép makett nyitható motorburkolattal, DB 605 motorral és matricakészlettel.", PriceHuf = 18490, Stock = 8, MinStock = 4, MaxStock = 20, AccentHex = "#23865F" },
        new() { Sku = "TM-35374", Name = "Tamiya Sd.Kfz. 251/1 Ausf.D", Brand = "Tamiya", Category = "Makett", SpecLabel = "1:35 méretarány • Páncélos + figurák", Description = "1:35 méretarányú féllánctalpas harcjármű makett részletes belső térrel és 4 katona figurával.", PriceHuf = 14990, Stock = 3, MinStock = 4, MaxStock = 18, AccentHex = "#15803D" },
        new() { Sku = "RV-05715", Name = "Revell R.M.S. Titanic Centenary", Brand = "Revell", Category = "Makett", SpecLabel = "1:400 méretarány • 262 alkatrész • Ajándékszett", Description = "Centenáriumi Titanic makett díszdobozban, 1:400 méretarányban, alapfestékekkel, ecsettel és ragasztóval.", PriceHuf = 27990, Stock = 14, MinStock = 4, MaxStock = 22, AccentHex = "#0F766E" },
        new() { Sku = "TM-87038", Name = "Tamiya Extra Thin Cement + Ecsetkészlet", Brand = "Tamiya Tools", Category = "Kiegészítő", SpecLabel = "40 ml makettragasztó + 3 finom ecset", Description = "Gyorsan száradó, hajszálvékony ecsetes makettragasztó precíziós illesztésekhez és 3 db szintetikus finomecset.", PriceHuf = 5490, Stock = 15, MinStock = 5, MaxStock = 30, AccentHex = "#6366F1" }
    ];

    private static List<OrderItem> SeedMockOrders() =>
    [
        new() { OrderId = "REN-001", Customer = "Kovács Anna", Product = "LEGO Technic McLaren P1", Category = "LEGO", SetCode = "42172", Quantity = 1, TotalPriceHuf = 169990, Date = "2026.12.01.", Status = "Feldolgozás alatt", ShippingMethod = "GLS Futár" },
        new() { OrderId = "REN-002", Customer = "Nagy Péter", Product = "LEGO City Tengerparti kikötő", Category = "LEGO", SetCode = "60422", Quantity = 1, TotalPriceHuf = 41990, Date = "2026.12.02.", Status = "Fizetésre vár", ShippingMethod = "Foxpost Automata" },
        new() { OrderId = "REN-003", Customer = "Szabó Dániel", Product = "Revell Messerschmitt Bf 109 G-6", Category = "Makett", SetCode = "RV-03861", Quantity = 1, TotalPriceHuf = 18490, Date = "2026.12.03.", Status = "Teljesítve", ShippingMethod = "Személyes átvétel" },
        new() { OrderId = "REN-004", Customer = "Tóth Eszter", Product = "LEGO Star Wars Millennium Falcon", Category = "LEGO", SetCode = "75375", Quantity = 1, TotalPriceHuf = 32990, Date = "2026.12.06.", Status = "Csomagolás", ShippingMethod = "GLS Futár" },
        new() { OrderId = "REN-005", Customer = "Horváth Márton", Product = "Revell R.M.S. Titanic Centenary", Category = "Makett", SetCode = "RV-05715", Quantity = 1, TotalPriceHuf = 27990, Date = "2026.12.08.", Status = "Teljesítve", ShippingMethod = "GLS Futár" },
        new() { OrderId = "REN-006", Customer = "Varga Balázs", Product = "Tamiya Sd.Kfz. 251/1 Ausf.D", Category = "Makett", SetCode = "TM-35374", Quantity = 1, TotalPriceHuf = 14990, Date = "2026.12.09.", Status = "Feldolgozás alatt", ShippingMethod = "Foxpost Automata" }
    ];

    private static List<CustomerItem> SeedMockCustomers() =>
    [
        new() { CustomerId = "VAS-101", Name = "Kovács Anna", Email = "anna.kovacs@brickmail.hu", City = "Budapest", FavoriteTheme = "LEGO Technic & Icons", Tier = "VIP Építő", OrderCount = 9, TotalSpentHuf = 486500, LastOrderDate = "2026.12.01." },
        new() { CustomerId = "VAS-102", Name = "Szabó Dániel", Email = "szabo.daniel@makettklub.hu", City = "Győr", FavoriteTheme = "1:32 Repülő makettek", Tier = "VIP Építő", OrderCount = 12, TotalSpentHuf = 319400, LastOrderDate = "2026.12.03." },
        new() { CustomerId = "VAS-103", Name = "Tóth Eszter", Email = "eszter.toth@example.hu", City = "Szeged", FavoriteTheme = "LEGO Star Wars", Tier = "Gyűjtő", OrderCount = 5, TotalSpentHuf = 164900, LastOrderDate = "2026.12.06." },
        new() { CustomerId = "VAS-104", Name = "Horváth Márton", Email = "marton.horvath@example.hu", City = "Debrecen", FavoriteTheme = "Hajó & történelmi makettek", Tier = "Gyűjtő", OrderCount = 4, TotalSpentHuf = 128700, LastOrderDate = "2026.12.08." },
        new() { CustomerId = "VAS-105", Name = "Nagy Péter", Email = "peter.nagy@example.hu", City = "Pécs", FavoriteTheme = "LEGO City", Tier = "Új vásárló", OrderCount = 2, TotalSpentHuf = 83000, LastOrderDate = "2026.12.02." }
    ];

    internal static List<ProductItem> GetSeedProducts() => SeedMockProducts();
    internal static List<OrderItem> GetSeedOrders() => SeedMockOrders();
    internal static List<CustomerItem> GetSeedCustomers() => SeedMockCustomers();
}
