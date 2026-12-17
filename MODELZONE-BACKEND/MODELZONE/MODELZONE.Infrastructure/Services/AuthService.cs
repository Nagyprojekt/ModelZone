
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using MODELZONE.Application.DTOs;
using MODELZONE.Application.Interfaces.Services;
using MODELZONE.Infrastructure.Identity;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace MODELZONE.Infrastructure.Services
{
    public class AuthService : IAuthService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IConfiguration _configuration;

        public AuthService(
            UserManager<ApplicationUser> userManager,
            IConfiguration configuration)
        {
            _userManager = userManager;
            _configuration = configuration;
        }

        public async Task<string> RegisterAsync(RegisterDto registerDto)
        {
            var email = registerDto.Email.Trim();

            var existingUser = await _userManager.FindByEmailAsync(email);

            if (existingUser != null)
            {
                throw new InvalidOperationException("Ez az email cím már regisztrálva van.");
            }

            // A bejelentkezéshez az e-mail-cím a felhasználónév. A teljes név külön
            // mezőben van, így két vásárlónak lehet ugyanaz a neve, és szóköz,
            // ékezet is lehet benne.
            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = registerDto.FullName.Trim(),
                CreatedAt = DateTime.UtcNow
            };

            var result = await _userManager.CreateAsync(user, registerDto.Password);

            if (!result.Succeeded)
            {
                throw new InvalidOperationException(DescribeErrors(result));
            }

            // Assign the User role
            var roleResult = await _userManager.AddToRoleAsync(user, "User");

            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException(DescribeErrors(roleResult));
            }

            return await GenerateJwtToken(user);
        }

        public async Task<string> LoginAsync(LoginDto loginDto)
        {
            var user = await _userManager.FindByEmailAsync(loginDto.Email.Trim());

            if (user == null)
            {
                throw new InvalidOperationException("Hibás email cím vagy jelszó.");
            }

            var passwordIsValid = await _userManager.CheckPasswordAsync(
                user,
                loginDto.Password
            );

            if (!passwordIsValid)
            {
                throw new InvalidOperationException("Hibás email cím vagy jelszó.");
            }

            // A tiltott fiók (lásd: admin / Felhasználók) nem tud belépni.
            if (await _userManager.IsLockedOutAsync(user))
            {
                throw new InvalidOperationException(
                    "Ez a fiók le van tiltva. Írj nekünk a kapcsolati e-mail-címen.");
            }

            return await GenerateJwtToken(user);
        }

        public async Task<UserInfoDto> GetUserInfoAsync(int userId)
        {
            var user = await FindActiveUserAsync(userId);

            var roles = await _userManager.GetRolesAsync(user);

            return new UserInfoDto
            {
                Id = user.Id,
                Name = GetDisplayName(user),
                Email = user.Email ?? string.Empty,
                Roles = roles.ToList()
            };
        }

        public async Task ChangePasswordAsync(int userId, ChangePasswordDto dto)
        {
            var user = await FindActiveUserAsync(userId);

            var result = await _userManager.ChangePasswordAsync(
                user,
                dto.CurrentPassword,
                dto.NewPassword);

            if (!result.Succeeded)
            {
                throw new InvalidOperationException(DescribeErrors(result));
            }
        }

        public async Task<string> ChangeEmailAsync(int userId, ChangeEmailDto dto)
        {
            var user = await FindActiveUserAsync(userId);

            if (!await _userManager.CheckPasswordAsync(user, dto.CurrentPassword))
            {
                throw new InvalidOperationException("A jelenlegi jelszó hibás.");
            }

            var newEmail = dto.NewEmail.Trim();

            var other = await _userManager.FindByEmailAsync(newEmail);

            if (other != null && other.Id != user.Id)
            {
                throw new InvalidOperationException("Ez az email cím már regisztrálva van.");
            }

            var oldEmail = user.Email;

            var emailResult = await _userManager.SetEmailAsync(user, newEmail);

            if (!emailResult.Succeeded)
            {
                throw new InvalidOperationException(DescribeErrors(emailResult));
            }

            // Ha a felhasználónév az e-mail-cím volt, azt is frissítjük.
            if (string.Equals(user.UserName, oldEmail, StringComparison.OrdinalIgnoreCase))
            {
                var nameResult = await _userManager.SetUserNameAsync(user, newEmail);

                if (!nameResult.Succeeded)
                {
                    throw new InvalidOperationException(DescribeErrors(nameResult));
                }
            }

            return await GenerateJwtToken(user);
        }

        private async Task<ApplicationUser> FindActiveUserAsync(int userId)
        {
            var user = await _userManager.FindByIdAsync(userId.ToString());

            if (user == null)
            {
                throw new KeyNotFoundException("A felhasználó nem található.");
            }

            if (await _userManager.IsLockedOutAsync(user))
            {
                throw new InvalidOperationException("Ez a fiók le van tiltva.");
            }

            return user;
        }

        private static string GetDisplayName(ApplicationUser user)
        {
            return string.IsNullOrWhiteSpace(user.FullName)
                ? user.UserName ?? string.Empty
                : user.FullName;
        }

        private static string DescribeErrors(IdentityResult result)
        {
            return string.Join(" ", result.Errors.Select(error => error.Description));
        }

        private async Task<string> GenerateJwtToken(ApplicationUser user)
        {
            var jwtKey = _configuration["Jwt:Key"]
                ?? throw new InvalidOperationException("JWT Key is missing.");

            var key = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtKey)
            );

            var credentials = new SigningCredentials(
                key,
                SecurityAlgorithms.HmacSha256
            );

            // Get the user's roles
            var roles = await _userManager.GetRolesAsync(user);

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, GetDisplayName(user)),
                new Claim(ClaimTypes.Email, user.Email ?? "")
            };

            // Add each role to the JWT token
            foreach (var role in roles)
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
            }

            var token = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"],
                audience: _configuration["Jwt:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(
                    Convert.ToDouble(_configuration["Jwt:ExpiresInMinutes"] ?? "60")
                ),
                signingCredentials: credentials
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
