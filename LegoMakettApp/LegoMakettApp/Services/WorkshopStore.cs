using System.Collections.ObjectModel;
using LegoMakettApp.Models;
using LegoMakettApp.Data;

namespace LegoMakettApp.Services;

public sealed class WorkshopStore
{
    private readonly BackendConfigService _configService = new();
    private readonly ApiDataService _apiService;
    private readonly WorkshopDataService _localDataService;
    private readonly AuthorizationService _authorization;
    private readonly AuthenticationService? _authenticationService;

    public ObservableCollection<OrderItem> Orders { get; } = [];
    public ObservableCollection<ProductItem> Products { get; } = [];
    public ObservableCollection<CustomerItem> Customers { get; } = [];

    public AuthenticatedUser CurrentUser { get; }
    public BackendSettings Settings { get; private set; }
    public string ConfigFilePath => _configService.ConfigFilePath;

    public event Action? DataChanged;

    public WorkshopStore(
        AuthenticatedUser currentUser,
        AuthorizationService? authorization = null,
        WorkshopDataService? localDataService = null,
        AuthenticationService? authenticationService = null)
    {
        CurrentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
        _authorization = authorization ?? new AuthorizationService();
        _localDataService = localDataService ?? new WorkshopDataService(new AppDbContextFactory());
        _authenticationService = authenticationService;
        Settings = _configService.Load();
        _apiService = new ApiDataService(Settings);
    }

    public async Task LoadAllAsync()
    {
        await EnsureActiveSessionAsync();
        List<ProductItem> products;
        List<OrderItem> orders;
        List<CustomerItem> customers;
        var canViewProducts = _authorization.Can(CurrentUser, AppPermission.ViewProducts);
        var canManageOrders = _authorization.Can(CurrentUser, AppPermission.ManageOrders);
        var canManageCustomers = _authorization.Can(CurrentUser, AppPermission.ManageCustomers);
        if (Settings.UseMockData)
        {
            await _localDataService.InitializeAsync();
            products = canViewProducts ? await _localDataService.GetProductsAsync() : [];
            orders = canManageOrders ? await _localDataService.GetOrdersAsync() : [];
            customers = canManageCustomers ? await _localDataService.GetCustomersAsync() : [];
        }
        else
        {
            products = canViewProducts ? await _apiService.GetProductsAsync() : [];
            orders = canManageOrders ? await _apiService.GetOrdersAsync() : [];
            customers = canManageCustomers ? await _apiService.GetCustomersAsync() : [];
        }

        Products.Clear();
        foreach (var p in products) Products.Add(p);

        Orders.Clear();
        foreach (var o in orders) Orders.Add(o);

        Customers.Clear();
        foreach (var c in customers) Customers.Add(c);

        NotifyChanged();
    }

    public async Task<(bool Success, string Message)> TestConnectionAsync(BackendSettings candidate)
    {
        await DemandAsync(AppPermission.ManageBackend);
        return await _apiService.TestConnectionAsync(candidate);
    }

    public async Task SaveSettingsAndReloadAsync(BackendSettings newSettings)
    {
        await DemandAsync(AppPermission.ManageBackend);
        Settings = newSettings;
        _configService.Save(newSettings);
        _apiService.UpdateSettings(newSettings);
        await LoadAllAsync();
    }

    // ==================== ORDERS CRUD ====================

    public string GenerateNextOrderId()
    {
        _authorization.Demand(CurrentUser, AppPermission.ManageOrders);
        var maxNum = Orders
            .Select(o => o.OrderId.StartsWith("REN-") && int.TryParse(o.OrderId[4..], out var n) ? n : 0)
            .DefaultIfEmpty(0)
            .Max();
        return $"REN-{maxNum + 1:000}";
    }

    public async Task<OrderItem> AddOrderAsync(OrderItem newOrder)
    {
        await DemandAsync(AppPermission.ManageOrders);
        var created = Settings.UseMockData
            ? await _localDataService.AddOrderAsync(newOrder)
            : await _apiService.CreateOrderAsync(newOrder);
        Orders.Insert(0, created);

        if (Settings.UseMockData)
        {
            await ReloadProductsAsync();
        }
        else
        {
            var matchingProduct = Products.FirstOrDefault(p => p.Sku == created.SetCode);
            if (created.Status != "Fizetésre vár" &&
                matchingProduct != null &&
                matchingProduct.Stock >= created.Quantity)
            {
                matchingProduct.Stock -= created.Quantity;
                await _apiService.UpdateProductAsync(matchingProduct);
            }
        }

        NotifyChanged();
        return created;
    }

    public async Task UpdateOrderAsync(OrderItem updated)
    {
        await DemandAsync(AppPermission.ManageOrders);
        var saved = Settings.UseMockData
            ? await _localDataService.UpdateOrderAsync(updated)
            : await _apiService.UpdateOrderAsync(updated);
        if (Settings.UseMockData)
            await ReloadProductsAsync();

        var idx = IndexOfOrder(updated.OrderId);
        if (idx >= 0)
            Orders[idx] = saved;

        NotifyChanged();
    }

    public async Task DeleteOrderAsync(OrderItem order)
    {
        await DemandAsync(AppPermission.ManageOrders);
        if (Settings.UseMockData)
        {
            await _localDataService.DeleteOrderAsync(order.OrderId);
            await ReloadProductsAsync();
        }
        else
            await _apiService.DeleteOrderAsync(order.OrderId);
        Orders.Remove(order);
        NotifyChanged();
    }

    private int IndexOfOrder(string orderId)
    {
        for (var i = 0; i < Orders.Count; i++)
        {
            if (Orders[i].OrderId == orderId)
                return i;
        }
        return -1;
    }

    private async Task ReloadProductsAsync()
    {
        var products = await _localDataService.GetProductsAsync();
        Products.Clear();
        foreach (var product in products)
            Products.Add(product);
    }

    // ==================== PRODUCTS CRUD ====================

    public bool ProductSkuExists(string sku, string? excludeSku = null)
    {
        _authorization.Demand(CurrentUser, AppPermission.ManageProducts);
        return Products.Any(p =>
            string.Equals(p.Sku, sku, StringComparison.OrdinalIgnoreCase) &&
            (excludeSku == null || !string.Equals(p.Sku, excludeSku, StringComparison.OrdinalIgnoreCase)));
    }

    public string GenerateSuggestedSku(string category)
    {
        _authorization.Demand(CurrentUser, AppPermission.ManageProducts);
        var prefix = category switch
        {
            "Makett" => "MK-",
            "Kiegészítő" => "KG-",
            _ => "LG-"
        };

        var seq = Products.Count + 101;
        while (ProductSkuExists($"{prefix}{seq}"))
            seq++;

        return $"{prefix}{seq}";
    }

    public async Task<ProductItem> AddProductAsync(ProductItem newProduct)
    {
        await DemandAsync(AppPermission.ManageProducts);
        var created = Settings.UseMockData
            ? await _localDataService.AddProductAsync(newProduct)
            : await _apiService.CreateProductAsync(newProduct);
        Products.Insert(0, created);
        NotifyChanged();
        return created;
    }

    public async Task UpdateProductAsync(ProductItem updated)
    {
        await DemandAsync(AppPermission.ManageProducts);
        var saved = Settings.UseMockData
            ? await _localDataService.UpdateProductAsync(updated)
            : await _apiService.UpdateProductAsync(updated);
        var idx = IndexOfProduct(updated.Sku);
        if (idx >= 0)
            Products[idx] = saved;

        NotifyChanged();
    }

    public async Task UpdateStockAsync(ProductItem updated)
    {
        await DemandAsync(AppPermission.ManageInventory);
        var saved = Settings.UseMockData
            ? await _localDataService.UpdateProductAsync(updated)
            : await _apiService.UpdateProductAsync(updated);
        var idx = IndexOfProduct(updated.Sku);
        if (idx >= 0)
            Products[idx] = saved;

        NotifyChanged();
    }

    public async Task DeleteProductAsync(ProductItem product)
    {
        await DemandAsync(AppPermission.ManageProducts);
        if (Settings.UseMockData)
            await _localDataService.DeleteProductAsync(product.Sku);
        else
            await _apiService.DeleteProductAsync(product.Sku);
        Products.Remove(product);
        NotifyChanged();
    }

    private int IndexOfProduct(string sku)
    {
        for (var i = 0; i < Products.Count; i++)
        {
            if (string.Equals(Products[i].Sku, sku, StringComparison.OrdinalIgnoreCase))
                return i;
        }
        return -1;
    }

    // ==================== CUSTOMERS CRUD ====================

    public string GenerateNextCustomerId()
    {
        _authorization.Demand(CurrentUser, AppPermission.ManageCustomers);
        var maxNum = Customers
            .Select(c => c.CustomerId.StartsWith("VAS-") && int.TryParse(c.CustomerId[4..], out var n) ? n : 100)
            .DefaultIfEmpty(100)
            .Max();
        return $"VAS-{maxNum + 1:000}";
    }

    public async Task<CustomerItem> AddCustomerAsync(CustomerItem newCustomer)
    {
        await DemandAsync(AppPermission.ManageCustomers);
        var created = Settings.UseMockData
            ? await _localDataService.AddCustomerAsync(newCustomer)
            : await _apiService.CreateCustomerAsync(newCustomer);
        Customers.Insert(0, created);
        NotifyChanged();
        return created;
    }

    public async Task UpdateCustomerAsync(CustomerItem updated)
    {
        await DemandAsync(AppPermission.ManageCustomers);
        var saved = Settings.UseMockData
            ? await _localDataService.UpdateCustomerAsync(updated)
            : await _apiService.UpdateCustomerAsync(updated);
        var idx = IndexOfCustomer(updated.CustomerId);
        if (idx >= 0)
            Customers[idx] = saved;

        NotifyChanged();
    }

    public async Task DeleteCustomerAsync(CustomerItem customer)
    {
        await DemandAsync(AppPermission.ManageCustomers);
        if (Settings.UseMockData)
            await _localDataService.DeleteCustomerAsync(customer.CustomerId);
        else
            await _apiService.DeleteCustomerAsync(customer.CustomerId);
        Customers.Remove(customer);
        NotifyChanged();
    }

    private int IndexOfCustomer(string customerId)
    {
        for (var i = 0; i < Customers.Count; i++)
        {
            if (Customers[i].CustomerId == customerId)
                return i;
        }
        return -1;
    }

    public void NotifyChanged() => DataChanged?.Invoke();

    private async Task DemandAsync(AppPermission permission)
    {
        _authorization.Demand(CurrentUser, permission);
        await EnsureActiveSessionAsync();
    }

    private async Task EnsureActiveSessionAsync()
    {
        if (_authenticationService != null &&
            !await _authenticationService.IsSessionActiveAsync(CurrentUser))
        {
            throw new UnauthorizedAccessException("A bejelentkezett fiók letiltott vagy megváltozott; jelentkezz be újra.");
        }
    }
}
