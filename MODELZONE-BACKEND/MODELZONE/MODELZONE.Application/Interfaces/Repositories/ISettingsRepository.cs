using MODELZONE.Domain.Entities;

namespace MODELZONE.Application.Interfaces.Repositories;

public interface ISettingsRepository
{
    // Visszaadja a webshop beállításait; ha még nincs, létrehozza az alapértékekkel.
    Task<ShopSettings> GetAsync();

    void Update(ShopSettings settings);
}
