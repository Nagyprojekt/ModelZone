namespace LegoMakettApp.Models;

public sealed class AppSettingsRoot
{
    public BackendSettings Backend { get; set; } = new();
}

public sealed class BackendSettings
{
    public bool UseMockData { get; set; } = true;
    public string BaseUrl { get; set; } = "https://localhost:5001";
    public int TimeoutSeconds { get; set; } = 15;
    public string ApiKey { get; set; } = string.Empty;
    public string BearerToken { get; set; } = string.Empty;
    public BackendEndpoints Endpoints { get; set; } = new();
}

public sealed class BackendEndpoints
{
    public string Health { get; set; } = "/api/health";
    public string Orders { get; set; } = "/api/orders";
    public string Products { get; set; } = "/api/products";
    public string Customers { get; set; } = "/api/customers";
}
