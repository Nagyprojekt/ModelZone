using MODELZONE.Application.DTOs;

namespace MODELZONE.Application.Interfaces.Services;

public interface IProductService
{
    // includeUnavailable = true: az admin a kikapcsolt termékeket is látja.
    Task<IEnumerable<ProductDto>> GetAllProductsAsync(bool includeUnavailable = false);
    Task<ProductDto?> GetProductByIdAsync(int id, bool includeUnavailable = false);
    Task<ProductDto> CreateProductAsync(ProductDto productDto);
    Task UpdateProductAsync(int id, ProductDto productDto);
    Task DeleteProductAsync(int id);
}
