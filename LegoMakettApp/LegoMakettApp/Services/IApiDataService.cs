using LegoMakettApp.Models;

namespace LegoMakettApp.Services;

public interface IApiDataService
{
    Task<(bool Success, string Message)> TestConnectionAsync(BackendSettings settings);

    // Orders (GET, POST, PUT, DELETE)
    Task<List<OrderItem>> GetOrdersAsync();
    Task<OrderItem> CreateOrderAsync(OrderItem order);
    Task<OrderItem> UpdateOrderAsync(OrderItem order);
    Task DeleteOrderAsync(string orderId);

    // Products (GET, GET by SKU, POST, PUT, DELETE)
    Task<List<ProductItem>> GetProductsAsync();
    Task<ProductItem?> GetProductBySkuAsync(string sku);
    Task<ProductItem> CreateProductAsync(ProductItem product);
    Task<ProductItem> UpdateProductAsync(ProductItem product);
    Task DeleteProductAsync(string sku);

    // Customers (GET, POST, PUT, DELETE)
    Task<List<CustomerItem>> GetCustomersAsync();
    Task<CustomerItem> CreateCustomerAsync(CustomerItem customer);
    Task<CustomerItem> UpdateCustomerAsync(CustomerItem customer);
    Task DeleteCustomerAsync(string customerId);
}
