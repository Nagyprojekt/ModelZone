
using MODELZONE.Application.DTOs;
using MODELZONE.Application.Interfaces.Repositories;
using MODELZONE.Application.Interfaces.Services;
using MODELZONE.Domain.Entities;

namespace MODELZONE.Application.Services;

public class ProductService : IProductService
{
    private readonly IProductRepository _productRepository;

    public ProductService(IProductRepository productRepository)
    {
        _productRepository = productRepository;
    }

    public async Task<IEnumerable<ProductDto>> GetAllProductsAsync(bool includeUnavailable = false)
    {
        var products = await _productRepository.GetAllAsync();

        return products
            .Where(p => includeUnavailable || !p.IsDisabled)
            .Select(MapToDto)
            .ToList();
    }

    public async Task<ProductDto?> GetProductByIdAsync(int id, bool includeUnavailable = false)
    {
        var product = await _productRepository.GetByIdAsync(id);

        if (product == null || (product.IsDisabled && !includeUnavailable))
        {
            return null;
        }

        return MapToDto(product);
    }

    public async Task<ProductDto> CreateProductAsync(ProductDto productDto)
    {
        var product = new Product();

        ApplyDto(product, productDto);

        await _productRepository.AddAsync(product);

        return MapToDto(product);
    }

    public async Task UpdateProductAsync(int id, ProductDto productDto)
    {
        var product = await _productRepository.GetByIdAsync(id);

        if (product == null)
        {
            throw new KeyNotFoundException(
                $"Product with ID {id} was not found.");
        }

        ApplyDto(product, productDto);

        _productRepository.Update(product);
    }

    public async Task DeleteProductAsync(int id)
    {
        var product = await _productRepository.GetByIdAsync(id);

        if (product == null)
        {
            throw new KeyNotFoundException(
                $"Product with ID {id} was not found.");
        }

        _productRepository.Delete(product);
    }

    private static void ApplyDto(Product product, ProductDto dto)
    {
        product.Name = dto.Name.Trim();
        product.Description = dto.Description?.Trim() ?? string.Empty;
        product.Price = dto.Price;
        product.OldPrice = dto.OldPrice;
        product.Stock = dto.Stock;
        product.ImageUrl = dto.ImageUrl?.Trim() ?? string.Empty;
        product.Badge = dto.Badge?.Trim() ?? string.Empty;
        product.Pieces = dto.Pieces?.Trim() ?? string.Empty;
        product.Age = dto.Age?.Trim() ?? string.Empty;
        product.IsDisabled = !dto.IsAvailable;
        product.CategoryId = dto.CategoryId;
        product.BrandId = dto.BrandId;
    }

    private static ProductDto MapToDto(Product product)
    {
        return new ProductDto
        {
            Id = product.Id,
            Name = product.Name,
            Description = product.Description,
            Price = product.Price,
            OldPrice = product.OldPrice,
            Stock = product.Stock,
            ImageUrl = product.ImageUrl,
            Badge = product.Badge,
            Pieces = product.Pieces,
            Age = product.Age,
            IsAvailable = !product.IsDisabled,
            CategoryId = product.CategoryId,
            CategoryName = product.Category?.Name,
            BrandId = product.BrandId,
            BrandName = product.Brand?.Name
        };
    }
}
