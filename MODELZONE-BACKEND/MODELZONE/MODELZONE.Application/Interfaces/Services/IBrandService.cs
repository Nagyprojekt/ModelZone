using MODELZONE.Application.DTOs;

namespace MODELZONE.Application.Interfaces.Services;

public interface IBrandService
{
    Task<IEnumerable<BrandDto>> GetAllBrandsAsync();
    Task<BrandDto?> GetBrandByIdAsync(int id);
    Task<BrandDto> CreateBrandAsync(BrandDto brandDto);
    Task UpdateBrandAsync(int id, BrandDto brandDto);
    Task DeleteBrandAsync(int id);
}
