using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MODELZONE.Application.DTOs;
using MODELZONE.Application.Interfaces.Services;

namespace MODELZONE.API.Controllers;

// Az admin felület Felhasználók oldala: lista, tiltás/engedélyezés, törlés.
[Route("api/admin/users")]
[ApiController]
[Authorize(Roles = "Admin")]
public class AdminUsersController : ControllerBase
{
    private readonly IUserAdminService _userAdminService;

    public AdminUsersController(IUserAdminService userAdminService)
    {
        _userAdminService = userAdminService;
    }

    private int GetUserId()
    {
        return int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    }

    // GET: api/admin/users
    [HttpGet]
    public async Task<ActionResult<List<AdminUserDto>>> GetUsers()
    {
        var users = await _userAdminService.GetUsersAsync();
        return Ok(users);
    }

    // PUT: api/admin/users/5/status
    [HttpPut("{id:int}/status")]
    public async Task<IActionResult> SetStatus(int id, SetUserStatusDto dto)
    {
        try
        {
            await _userAdminService.SetBannedAsync(id, dto.IsBanned, GetUserId());
            return NoContent();
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { message = "A felhasználó nem található." });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    // DELETE: api/admin/users/5
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteUser(int id)
    {
        try
        {
            await _userAdminService.DeleteUserAsync(id, GetUserId());
            return NoContent();
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { message = "A felhasználó nem található." });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
