using LegoMakettApp.Data;
using LegoMakettApp.Models;
using LegoMakettApp.Services;
using Microsoft.Data.Sqlite;

namespace LegoMakettApp.Tests;

public sealed class WorkshopDataServiceTests : IAsyncLifetime
{
    private readonly string _databaseDirectory = Path.Combine(
        Path.GetTempPath(),
        "LegoMakettApp.Tests",
        Guid.NewGuid().ToString("N"));
    private string DatabasePath => Path.Combine(_databaseDirectory, "test.db");
    private WorkshopDataService _service = null!;

    public async Task InitializeAsync()
    {
        var factory = new AppDbContextFactory(DatabasePath);
        _service = new WorkshopDataService(factory);
        await _service.InitializeAsync();
    }

    public Task DisposeAsync()
    {
        SqliteConnection.ClearAllPools();
        if (Directory.Exists(_databaseDirectory))
            Directory.Delete(_databaseDirectory, recursive: true);
        return Task.CompletedTask;
    }

    [Fact]
    public async Task SeedsOnlyWhenAllDataTablesAreEmpty()
    {
        var products = await _service.GetProductsAsync();
        Assert.Equal(8, products.Count);
        Assert.Equal(6, (await _service.GetOrdersAsync()).Count);
        Assert.Equal(5, (await _service.GetCustomersAsync()).Count);

        await _service.InitializeAsync();
        await _service.AddProductAsync(new ProductItem
        {
            Sku = "TEST-SEED",
            Name = "Teszttermék",
            Stock = 1
        });
        await _service.InitializeAsync();

        Assert.Equal(9, (await _service.GetProductsAsync()).Count);
        Assert.Equal(6, (await _service.GetOrdersAsync()).Count);

        var restartedService = new WorkshopDataService(new AppDbContextFactory(DatabasePath));
        await restartedService.InitializeAsync();
        Assert.Equal(9, (await restartedService.GetProductsAsync()).Count);
    }

    [Fact]
    public async Task PaymentDoesNotReserveAndCompletionFinalizesReservedStock()
    {
        var before = await GetProductAsync("42172");

        var order = await _service.AddOrderAsync(CreateOrder("TEST-PAYMENT", "Fizetésre vár", 2));
        var afterPayment = await GetProductAsync("42172");
        Assert.Equal(before.Stock, afterPayment.Stock);
        Assert.Equal(before.ReservedStock, afterPayment.ReservedStock);
        Assert.Equal(before.AvailableStock, afterPayment.AvailableStock);

        order.Status = "Feldolgozás alatt";
        var processing = await _service.UpdateOrderAsync(order);
        var afterReservation = await GetProductAsync("42172");
        Assert.Equal(before.Stock, afterReservation.Stock);
        Assert.Equal(before.ReservedStock + 2, afterReservation.ReservedStock);
        Assert.Equal(before.AvailableStock - 2, afterReservation.AvailableStock);

        processing.Status = "Teljesítve";
        await _service.UpdateOrderAsync(processing);
        var afterCompletion = await GetProductAsync("42172");
        Assert.Equal(before.Stock - 2, afterCompletion.Stock);
        Assert.Equal(before.ReservedStock, afterCompletion.ReservedStock);
        Assert.Equal(before.AvailableStock - 2, afterCompletion.AvailableStock);
    }

    [Fact]
    public async Task DeletingReservedOrderReleasesItsReservation()
    {
        var before = await GetProductAsync("42172");
        var order = await _service.AddOrderAsync(CreateOrder("TEST-DELETE", "Feldolgozás alatt", 2));

        await _service.DeleteOrderAsync(order.OrderId);

        var after = await GetProductAsync("42172");
        Assert.Equal(before.Stock, after.Stock);
        Assert.Equal(before.ReservedStock, after.ReservedStock);
    }

    [Fact]
    public async Task ConcurrentReservationsCannotOversellAvailableStock()
    {
        var before = await GetProductAsync("42172");
        var outcomes = await Task.WhenAll(
            TryReserveAsync("TEST-CONCURRENT-1"),
            TryReserveAsync("TEST-CONCURRENT-2"));

        Assert.Single(outcomes, succeeded => succeeded);

        var after = await GetProductAsync("42172");
        Assert.Equal(before.ReservedStock + 3, after.ReservedStock);
        Assert.Equal(before.Stock, after.Stock);
        Assert.Equal(7, (await _service.GetOrdersAsync()).Count);
    }

    [Fact]
    public async Task ProductAndCustomerChangesArePersisted()
    {
        var product = await _service.AddProductAsync(new ProductItem
        {
            Sku = "TEST-CRUD",
            Name = "Teszttermék",
            Stock = 2
        });
        product.Name = "Módosított termék";
        product.Stock = 3;
        await _service.UpdateProductAsync(product);

        Assert.Equal("Módosított termék", (await GetProductAsync(product.Sku)).Name);
        Assert.Equal(3, (await GetProductAsync(product.Sku)).Stock);
        await _service.DeleteProductAsync(product.Sku);
        Assert.DoesNotContain(await _service.GetProductsAsync(), item => item.Sku == product.Sku);

        var customer = await _service.AddCustomerAsync(new CustomerItem
        {
            CustomerId = "TEST-CUSTOMER",
            Name = "Teszt Vásárló",
            Email = "test@example.hu"
        });
        customer.City = "Budapest";
        await _service.UpdateCustomerAsync(customer);

        Assert.Equal("Budapest", (await _service.GetCustomersAsync())
            .Single(item => item.CustomerId == customer.CustomerId).City);
        await _service.DeleteCustomerAsync(customer.CustomerId);
        Assert.DoesNotContain(await _service.GetCustomersAsync(), item => item.CustomerId == customer.CustomerId);
    }

    private async Task<ProductItem> GetProductAsync(string sku) =>
        (await _service.GetProductsAsync()).Single(product => product.Sku == sku);

    private async Task<bool> TryReserveAsync(string orderId)
    {
        try
        {
            await _service.AddOrderAsync(CreateOrder(orderId, "Feldolgozás alatt", 3));
            return true;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }

    private static OrderItem CreateOrder(string orderId, string status, int quantity) => new()
    {
        OrderId = orderId,
        Customer = "Teszt vásárló",
        Product = "LEGO Technic McLaren P1",
        Category = "LEGO",
        SetCode = "42172",
        Quantity = quantity,
        TotalPriceHuf = 169990 * quantity,
        Date = "2026.12.16.",
        ShippingMethod = "GLS Futár",
        Status = status
    };
}
