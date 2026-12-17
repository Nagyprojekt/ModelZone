
using Microsoft.EntityFrameworkCore;
using MODELZONE.Application.Interfaces.Repositories;
using MODELZONE.Domain.Entities;
using MODELZONE.Infrastructure.Persistence;

namespace MODELZONE.Infrastructure.Repositories;

public class BrandRepository : IBrandRepository
{
    private readonly AppDbContext _context;

    public BrandRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Brand?> GetByIdAsync(int id)
    {
        return await _context.Brands
            .FirstOrDefaultAsync(b => b.Id == id);
    }

    public async Task<IEnumerable<Brand>> GetAllAsync()
    {
        return await _context.Brands
            .ToListAsync();
    }

    public async Task AddAsync(Brand brand)
    {
        await _context.Brands.AddAsync(brand);
        await _context.SaveChangesAsync();
    }

    public void Update(Brand brand)
    {
        _context.Brands.Update(brand);
        _context.SaveChanges();
    }

    public void Delete(Brand brand)
    {
        _context.Brands.Remove(brand);
        _context.SaveChanges();
    }
}
