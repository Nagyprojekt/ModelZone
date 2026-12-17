using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MODELZONE.Application.DTOs;
using MODELZONE.Application.Interfaces.Services;

namespace MODELZONE.API.Controllers;

[Route("api/[controller]")]
[ApiController]
public class SettingsController : ControllerBase
{
    private readonly ISettingsService _settingsService;

    public SettingsController(ISettingsService settingsService)
    {
        _settingsService = settingsService;
    }

    // GET: api/settings - nyilvános (a kosár a szállítási díjat, a lábléc az e-mail-címet használja)
    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<ShopSettingsDto>> GetSettings()
    {
        var settings = await _settingsService.GetSettingsAsync();
        return Ok(settings);
    }

    // PUT: api/settings
    [HttpPut]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ShopSettingsDto>> UpdateSettings(ShopSettingsDto dto)
    {
        var settings = await _settingsService.UpdateSettingsAsync(dto);
        return Ok(settings);
    }
}
