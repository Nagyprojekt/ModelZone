
using MODELZONE.Application.DTOs;
using MODELZONE.Application.Interfaces.Repositories;
using MODELZONE.Application.Interfaces.Services;
using MODELZONE.Domain.Entities;

namespace MODELZONE.Application.Services;

public class BrandService : IBrandService
{
    private readonly IBrandRepository _brandRepository;

    public BrandService(IBrandRepository brandRepository)
    {
        _brandRepository = brandRepository;
    }

    public async Task<IEnumerable<BrandDto>> GetAllBrandsAsync()
    {
        var brands = await _brandRepository.GetAllAsync();

        return brands.Select(MapToDto);
    }

    public async Task<BrandDto?> GetBrandByIdAsync(int id)
    {
        var brand = await _brandRepository.GetByIdAsync(id);

        return brand == null ? null : MapToDto(brand);
    }

    public async Task<BrandDto> CreateBrandAsync(BrandDto brandDto)
    {
        var brand = new Brand
        {
            Name = brandDto.Name,
            Description = brandDto.Description ?? string.Empty
        };

        await _brandRepository.AddAsync(brand);

        return MapToDto(brand);
    }

    public async Task UpdateBrandAsync(int id, BrandDto brandDto)
    {
        var brand = await _brandRepository.GetByIdAsync(id);

        if (brand == null)
        {
            throw new KeyNotFoundException(
                $"Brand with ID {id} was not found.");
        }

        brand.Name = brandDto.Name;
        brand.Description = brandDto.Description ?? string.Empty;

        _brandRepository.Update(brand);
    }

    public async Task DeleteBrandAsync(int id)
    {
        var brand = await _brandRepository.GetByIdAsync(id);

        if (brand == null)
        {
            throw new KeyNotFoundException(
                $"Brand with ID {id} was not found.");
        }

        _brandRepository.Delete(brand);
    }

    private static BrandDto MapToDto(Brand brand)
    {
        return new BrandDto
        {
            Id = brand.Id,
            Name = brand.Name,
            Description = brand.Description
        };
    }
}
