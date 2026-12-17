using MODELZONE.Domain.Entities;

namespace MODELZONE.Application.Interfaces.Repositories;

public interface IBrandRepository
{
    Task<Brand?> GetByIdAsync(int id);
    Task<IEnumerable<Brand>> GetAllAsync();
    Task AddAsync(Brand brand);
    void Update(Brand brand);
    void Delete(Brand brand);
}
