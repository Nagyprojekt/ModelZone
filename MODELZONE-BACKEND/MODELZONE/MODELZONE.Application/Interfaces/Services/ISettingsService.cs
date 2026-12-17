using MODELZONE.Application.DTOs;

namespace MODELZONE.Application.Interfaces.Services;

public interface ISettingsService
{
    Task<ShopSettingsDto> GetSettingsAsync();
    Task<ShopSettingsDto> UpdateSettingsAsync(ShopSettingsDto dto);
}
