using Microsoft.EntityFrameworkCore;
using MODELZONE.Application.Interfaces.Repositories;
using MODELZONE.Domain.Entities;
using MODELZONE.Infrastructure.Persistence;

namespace MODELZONE.Infrastructure.Repositories;

public class SettingsRepository : ISettingsRepository
{
    private readonly AppDbContext _context;

    public SettingsRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<ShopSettings> GetAsync()
    {
        var settings = await _context.ShopSettings
            .FirstOrDefaultAsync();

        if (settings == null)
        {
            settings = new ShopSettings { Id = 1 };

            await _context.ShopSettings.AddAsync(settings);
            await _context.SaveChangesAsync();
        }

        return settings;
    }

    public void Update(ShopSettings settings)
    {
        _context.ShopSettings.Update(settings);
        _context.SaveChanges();
    }
}
