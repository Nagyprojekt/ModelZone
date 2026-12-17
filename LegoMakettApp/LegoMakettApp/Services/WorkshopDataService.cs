using System.Data;
using LegoMakettApp.Data;
using LegoMakettApp.Models;
using Microsoft.EntityFrameworkCore;

namespace LegoMakettApp.Services;

public sealed class WorkshopDataService(AppDbContextFactory contextFactory)
{
    private readonly SemaphoreSlim _initializationLock = new(1, 1);
    private bool _initialized;

    public async Task InitializeAsync()
    {
        if (_initialized)
            return;

        await _initializationLock.WaitAsync();
        try
        {
            if (_initialized)
                return;

            await using var db = contextFactory.CreateDbContext([]);
            await db.Database.MigrateAsync();

            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            if (!await db.Products.AnyAsync() &&
                !await db.Orders.AnyAsync() &&
                !await db.Customers.AnyAsync())
            {
                var products = ApiDataService.GetSeedProducts();
                var productBySku = products.ToDictionary(product => product.Sku, StringComparer.OrdinalIgnoreCase);
                var orders = ApiDataService.GetSeedOrders();

                foreach (var order in orders)
                {
                    var state = GetInventoryStateForStatus(order.Status);
                    order.InventoryState = state;
                    if (state == OrderInventoryState.None)
                        continue;

                    if (!productBySku.TryGetValue(order.SetCode, out var product))
                        throw new InvalidOperationException($"A(z) '{order.SetCode}' termék hiányzik a mintaadatokból.");

                    if (state == OrderInventoryState.Reserved)
                    {
                        if (product.Stock - product.ReservedStock < order.Quantity)
                            throw new InvalidOperationException($"Nincs elegendő készlet a(z) '{order.SetCode}' minta-rendeléshez.");
                        product.ReservedStock += order.Quantity;
                    }
                    else
                    {
                        if (product.Stock - product.ReservedStock < order.Quantity)
                            throw new InvalidOperationException($"Nincs elegendő készlet a(z) '{order.SetCode}' teljesített minta-rendeléshez.");
                        product.Stock -= order.Quantity;
                    }
                }

                db.Products.AddRange(products);
                db.Orders.AddRange(orders);
                db.Customers.AddRange(ApiDataService.GetSeedCustomers());
                await db.SaveChangesAsync();
            }
            await transaction.CommitAsync();

            _initialized = true;
        }
        finally
        {
            _initializationLock.Release();
        }
    }

    public async Task<List<ProductItem>> GetProductsAsync()
    {
        await using var db = contextFactory.CreateDbContext([]);
        return await db.Products.AsNoTracking().ToListAsync();
    }

    public async Task<List<OrderItem>> GetOrdersAsync()
    {
        await using var db = contextFactory.CreateDbContext([]);
        return await db.Orders.AsNoTracking().ToListAsync();
    }

    public async Task<List<CustomerItem>> GetCustomersAsync()
    {
        await using var db = contextFactory.CreateDbContext([]);
        return await db.Customers.AsNoTracking().ToListAsync();
    }

    public async Task<ProductItem> AddProductAsync(ProductItem product)
    {
        await using var db = contextFactory.CreateDbContext([]);
        var created = product.Clone();
        created.ReservedStock = 0;
        db.Products.Add(created);
        await db.SaveChangesAsync();
        return created.Clone();
    }

    public async Task<ProductItem> UpdateProductAsync(ProductItem product)
    {
        await using var db = contextFactory.CreateDbContext([]);
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var existing = await db.Products.SingleOrDefaultAsync(item => item.Sku == product.Sku)
            ?? throw new KeyNotFoundException($"A(z) '{product.Sku}' cikkszámú termék nem található.");

        if (product.Stock < existing.ReservedStock)
        {
            throw new InvalidOperationException(
                $"A készlet nem csökkenthető {existing.ReservedStock} db alá, mert ennyi termék már foglalt.");
        }

        existing.Name = product.Name;
        existing.Brand = product.Brand;
        existing.Category = product.Category;
        existing.SpecLabel = product.SpecLabel;
        existing.Description = product.Description;
        existing.PriceHuf = product.PriceHuf;
        existing.MinStock = product.MinStock;
        existing.MaxStock = product.MaxStock;
        existing.AccentHex = product.AccentHex;
        existing.Stock = product.Stock;

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return existing.Clone();
    }

    public async Task DeleteProductAsync(string sku)
    {
        await using var db = contextFactory.CreateDbContext([]);
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var product = await db.Products.SingleOrDefaultAsync(item => item.Sku == sku)
            ?? throw new KeyNotFoundException($"A(z) '{sku}' cikkszámú termék nem található.");

        if (product.ReservedStock > 0)
            throw new InvalidOperationException("A termék nem törölhető, mert aktív rendelésben lefoglalt készlet szerepel.");

        db.Products.Remove(product);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    public async Task<OrderItem> AddOrderAsync(OrderItem order)
    {
        ValidateOrder(order);
        await using var db = contextFactory.CreateDbContext([]);
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var created = order.Clone();
        created.InventoryState = GetInventoryStateForStatus(created.Status);

        await ApplyInventoryChangeAsync(db, created.SetCode, created.Quantity, created.InventoryState, reserve: true);
        db.Orders.Add(created);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return created.Clone();
    }

    public async Task<OrderItem> UpdateOrderAsync(OrderItem order)
    {
        ValidateOrder(order);
        await using var db = contextFactory.CreateDbContext([]);
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var existing = await db.Orders.SingleOrDefaultAsync(item => item.OrderId == order.OrderId)
            ?? throw new KeyNotFoundException($"A(z) '{order.OrderId}' rendelés nem található.");

        var newState = GetInventoryStateForStatus(order.Status);
        var sameInventory = existing.SetCode.Equals(order.SetCode, StringComparison.OrdinalIgnoreCase) &&
            existing.Quantity == order.Quantity &&
            existing.InventoryState == newState;

        if (!sameInventory)
        {
            await ApplyInventoryChangeAsync(
                db,
                existing.SetCode,
                existing.Quantity,
                existing.InventoryState,
                reserve: false);
            await ApplyInventoryChangeAsync(db, order.SetCode, order.Quantity, newState, reserve: true);
        }

        existing.Customer = order.Customer;
        existing.Product = order.Product;
        existing.Category = order.Category;
        existing.SetCode = order.SetCode;
        existing.Quantity = order.Quantity;
        existing.TotalPriceHuf = order.TotalPriceHuf;
        existing.Date = order.Date;
        existing.ShippingMethod = order.ShippingMethod;
        existing.Status = order.Status;
        existing.InventoryState = newState;

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return existing.Clone();
    }

    public async Task DeleteOrderAsync(string orderId)
    {
        await using var db = contextFactory.CreateDbContext([]);
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var order = await db.Orders.SingleOrDefaultAsync(item => item.OrderId == orderId)
            ?? throw new KeyNotFoundException($"A(z) '{orderId}' rendelés nem található.");

        if (order.InventoryState == OrderInventoryState.Reserved)
        {
            await ApplyInventoryChangeAsync(
                db,
                order.SetCode,
                order.Quantity,
                order.InventoryState,
                reserve: false);
        }

        db.Orders.Remove(order);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    public async Task<CustomerItem> AddCustomerAsync(CustomerItem customer)
    {
        await using var db = contextFactory.CreateDbContext([]);
        var created = customer.Clone();
        db.Customers.Add(created);
        await db.SaveChangesAsync();
        return created.Clone();
    }

    public async Task<CustomerItem> UpdateCustomerAsync(CustomerItem customer)
    {
        await using var db = contextFactory.CreateDbContext([]);
        var existing = await db.Customers.SingleOrDefaultAsync(item => item.CustomerId == customer.CustomerId)
            ?? throw new KeyNotFoundException($"A(z) '{customer.CustomerId}' vásárló nem található.");

        existing.Name = customer.Name;
        existing.Email = customer.Email;
        existing.City = customer.City;
        existing.FavoriteTheme = customer.FavoriteTheme;
        existing.Tier = customer.Tier;
        existing.OrderCount = customer.OrderCount;
        existing.TotalSpentHuf = customer.TotalSpentHuf;
        existing.LastOrderDate = customer.LastOrderDate;

        await db.SaveChangesAsync();
        return existing.Clone();
    }

    public async Task DeleteCustomerAsync(string customerId)
    {
        await using var db = contextFactory.CreateDbContext([]);
        var customer = await db.Customers.SingleOrDefaultAsync(item => item.CustomerId == customerId)
            ?? throw new KeyNotFoundException($"A(z) '{customerId}' vásárló nem található.");

        db.Customers.Remove(customer);
        await db.SaveChangesAsync();
    }

    private static void ValidateOrder(OrderItem order)
    {
        if (string.IsNullOrWhiteSpace(order.OrderId))
            throw new ArgumentException("A rendelésazonosító nem lehet üres.", nameof(order));
        if (string.IsNullOrWhiteSpace(order.SetCode))
            throw new ArgumentException("A termék cikkszáma nem lehet üres.", nameof(order));
        if (order.Quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(order), "A rendelési mennyiségnek pozitívnak kell lennie.");
    }

    private static OrderInventoryState GetInventoryStateForStatus(string status) => status switch
    {
        "Fizetésre vár" => OrderInventoryState.None,
        "Feldolgozás alatt" or "Csomagolás" => OrderInventoryState.Reserved,
        "Teljesítve" => OrderInventoryState.Deducted,
        _ => throw new InvalidOperationException($"Ismeretlen rendelési állapot: {status}")
    };

    private static async Task ApplyInventoryChangeAsync(
        AppDbContext db,
        string sku,
        int quantity,
        OrderInventoryState state,
        bool reserve)
    {
        if (state == OrderInventoryState.None)
            return;

        var product = db.Products.Where(item => item.Sku == sku);
        int affected;

        if (state == OrderInventoryState.Reserved)
        {
            affected = reserve
                ? await product
                    .Where(item => item.Stock - item.ReservedStock >= quantity)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(
                        item => item.ReservedStock,
                        item => item.ReservedStock + quantity))
                : await product
                    .Where(item => item.ReservedStock >= quantity)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(
                        item => item.ReservedStock,
                        item => item.ReservedStock - quantity));
        }
        else
        {
            affected = reserve
                ? await product
                    .Where(item => item.Stock - item.ReservedStock >= quantity)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(
                        item => item.Stock,
                        item => item.Stock - quantity))
                : await product
                    .ExecuteUpdateAsync(setters => setters.SetProperty(
                        item => item.Stock,
                        item => item.Stock + quantity));
        }

        if (affected != 1)
        {
            var message = reserve
                ? $"Nincs elegendő szabad készlet a(z) '{sku}' termékből ({quantity} db szükséges)."
                : $"A(z) '{sku}' termék készletfoglalása nem oldható fel; ellenőrizd az adatbázis állapotát.";
            throw new InvalidOperationException(message);
        }
    }
}
