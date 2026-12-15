using MODELZONE.Domain.Entities;

namespace MODELZONE.Application.Interfaces.Repositories;

public interface ICouponRepository
{
    Task<IEnumerable<Coupon>> GetAllAsync();

    Task<Coupon?> GetByIdAsync(int id);

    Task<Coupon?> GetByCodeAsync(string code);

    Task AddAsync(Coupon coupon);

    void Update(Coupon coupon);

    void Delete(Coupon coupon);
}
