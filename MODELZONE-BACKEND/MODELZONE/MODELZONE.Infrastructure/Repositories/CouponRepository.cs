using Microsoft.EntityFrameworkCore;
using MODELZONE.Application.Interfaces.Repositories;
using MODELZONE.Domain.Entities;
using MODELZONE.Infrastructure.Persistence;

namespace MODELZONE.Infrastructure.Repositories;

public class CouponRepository : ICouponRepository
{
    private readonly AppDbContext _context;

    public CouponRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<Coupon>> GetAllAsync()
    {
        return await _context.Coupons
            .ToListAsync();
    }

    public async Task<Coupon?> GetByIdAsync(int id)
    {
        return await _context.Coupons
            .FirstOrDefaultAsync(c => c.Id == id);
    }

    public async Task<Coupon?> GetByCodeAsync(string code)
    {
        return await _context.Coupons
            .FirstOrDefaultAsync(c => c.Code == code);
    }

    public async Task AddAsync(Coupon coupon)
    {
        await _context.Coupons.AddAsync(coupon);
        await _context.SaveChangesAsync();
    }

    public void Update(Coupon coupon)
    {
        _context.Coupons.Update(coupon);
        _context.SaveChanges();
    }

    public void Delete(Coupon coupon)
    {
        _context.Coupons.Remove(coupon);
        _context.SaveChanges();
    }
}
