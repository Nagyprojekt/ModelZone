using MODELZONE.Application.DTOs;

namespace MODELZONE.Application.Interfaces.Services;

// Felhasználók kezelése az admin felületről (az Infrastructure rétegben valósul meg).
public interface IUserAdminService
{
    Task<List<AdminUserDto>> GetUsersAsync();

    Task SetBannedAsync(int userId, bool isBanned, int actingUserId);

    Task DeleteUserAsync(int userId, int actingUserId);
}
