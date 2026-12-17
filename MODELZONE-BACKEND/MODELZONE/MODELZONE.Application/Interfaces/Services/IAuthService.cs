using MODELZONE.Application.DTOs;

namespace MODELZONE.Application.Interfaces.Services
{
    public interface IAuthService
    {
        Task<string> RegisterAsync(RegisterDto registerDto);

        Task<string> LoginAsync(LoginDto loginDto);

        Task<UserInfoDto> GetUserInfoAsync(int userId);

        Task ChangePasswordAsync(int userId, ChangePasswordDto dto);

        // Visszaadja az új JWT tokent (az e-mail-cím a tokenben is benne van).
        Task<string> ChangeEmailAsync(int userId, ChangeEmailDto dto);
    }
}
