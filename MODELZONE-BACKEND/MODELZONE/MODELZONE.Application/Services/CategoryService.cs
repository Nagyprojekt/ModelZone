
using MODELZONE.Application.DTOs;
using MODELZONE.Application.Interfaces.Repositories;
using MODELZONE.Application.Interfaces.Services;
using MODELZONE.Domain.Entities;

namespace MODELZONE.Application.Services;

public class CategoryService : ICategoryService
{
    // Ennyi kategória jelenhet meg a főoldal "Legnépszerűbb kategóriák" részében.
    public const int MaxFeaturedCategories = 2;

    private readonly ICategoryRepository _categoryRepository;

    public CategoryService(ICategoryRepository categoryRepository)
    {
        _categoryRepository = categoryRepository;
    }

    public async Task<IEnumerable<CategoryDto>> GetAllCategoriesAsync()
    {
        var categories = await _categoryRepository.GetAllAsync();

        return categories.Select(MapToDto);
    }

    public async Task<CategoryDto?> GetCategoryByIdAsync(int id)
    {
        var category = await _categoryRepository.GetByIdAsync(id);

        return category == null ? null : MapToDto(category);
    }

    public async Task<CategoryDto> CreateCategoryAsync(CategoryDto categoryDto)
    {
        await EnsureFeaturedLimitAsync(categoryDto.IsFeatured, null);

        var category = new Category
        {
            Name = categoryDto.Name,
            Description = categoryDto.Description ?? string.Empty,
            IsFeatured = categoryDto.IsFeatured
        };

        await _categoryRepository.AddAsync(category);

        return MapToDto(category);
    }

    public async Task UpdateCategoryAsync(int id, CategoryDto categoryDto)
    {
        var category = await _categoryRepository.GetByIdAsync(id);

        if (category == null)
        {
            throw new KeyNotFoundException(
                $"Category with ID {id} was not found.");
        }

        await EnsureFeaturedLimitAsync(categoryDto.IsFeatured, id);

        category.Name = categoryDto.Name;
        category.Description = categoryDto.Description ?? string.Empty;
        category.IsFeatured = categoryDto.IsFeatured;

        _categoryRepository.Update(category);
    }

    public async Task DeleteCategoryAsync(int id)
    {
        var category = await _categoryRepository.GetByIdAsync(id);

        if (category == null)
        {
            throw new KeyNotFoundException(
                $"Category with ID {id} was not found.");
        }

        _categoryRepository.Delete(category);
    }

    // Legfeljebb MaxFeaturedCategories kategória lehet kiemelve a főoldalon.
    private async Task EnsureFeaturedLimitAsync(bool wantsFeatured, int? currentCategoryId)
    {
        if (!wantsFeatured)
        {
            return;
        }

        var categories = await _categoryRepository.GetAllAsync();

        var otherFeatured = categories.Count(c => c.IsFeatured && c.Id != currentCategoryId);

        if (otherFeatured >= MaxFeaturedCategories)
        {
            throw new InvalidOperationException(
                $"A főoldalon legfeljebb {MaxFeaturedCategories} kategória emelhető ki. " +
                "Vedd le az egyiket a főoldalról, mielőtt újat választasz.");
        }
    }

    private static CategoryDto MapToDto(Category category)
    {
        return new CategoryDto
        {
            Id = category.Id,
            Name = category.Name,
            Description = category.Description,
            IsFeatured = category.IsFeatured
        };
    }
}
