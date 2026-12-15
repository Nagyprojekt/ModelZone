using MODELZONE.Domain.Entities;

namespace MODELZONE.Application.Interfaces.Repositories;

public interface ICategoryRepository
{
    Task<Category?> GetByIdAsync(int id);

    Task<IEnumerable<Category>> GetAllAsync();

    Task AddAsync(Category category);

    void Update(Category category);

    void Delete(Category category);
}
