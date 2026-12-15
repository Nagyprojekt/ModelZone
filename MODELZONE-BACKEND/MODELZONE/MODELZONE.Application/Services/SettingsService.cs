using MODELZONE.Application.DTOs;
using MODELZONE.Application.Interfaces.Repositories;
using MODELZONE.Application.Interfaces.Services;
using MODELZONE.Domain.Entities;

namespace MODELZONE.Application.Services;

public class SettingsService : ISettingsService
{
    private readonly ISettingsRepository _settingsRepository;

    public SettingsService(ISettingsRepository settingsRepository)
    {
        _settingsRepository = settingsRepository;
    }

    public async Task<ShopSettingsDto> GetSettingsAsync()
    {
        var settings = await _settingsRepository.GetAsync();

        return MapToDto(settings);
    }

    public async Task<ShopSettingsDto> UpdateSettingsAsync(ShopSettingsDto dto)
    {
        var settings = await _settingsRepository.GetAsync();

        settings.ShopName = dto.ShopName.Trim();
        settings.ContactEmail = dto.ContactEmail.Trim();
        settings.ShippingFee = dto.ShippingFee;
        settings.FreeShippingFrom = dto.FreeShippingFrom;

        _settingsRepository.Update(settings);

        return MapToDto(settings);
    }

    private static ShopSettingsDto MapToDto(ShopSettings settings)
    {
        return new ShopSettingsDto
        {
            ShopName = settings.ShopName,
            ContactEmail = settings.ContactEmail,
            ShippingFee = settings.ShippingFee,
            FreeShippingFrom = settings.FreeShippingFrom
        };
    }
}
