
using MODELZONE.Domain.Entities;

namespace MODELZONE.Application.Repositories
{
    public interface IOrderRepository
    {
        Task<Order?> GetByIdAsync(int id);
        Task<List<Order>> GetByUserIdAsync(int userId);
        Task<List<Order>> GetAllAsync();
        Task AddAsync(Order order);
        Task UpdateAsync(Order order);
        Task DeleteAsync(Order order);
        Task SaveChangesAsync();

        // Adatbázis-tranzakció végrehajtása
        Task ExecuteInTransactionAsync(Func<Task> action);
    }
}
