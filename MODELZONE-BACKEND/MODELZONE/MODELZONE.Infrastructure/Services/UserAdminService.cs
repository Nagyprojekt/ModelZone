using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MODELZONE.Application.DTOs;
using MODELZONE.Application.Interfaces.Services;
using MODELZONE.Infrastructure.Identity;
using MODELZONE.Infrastructure.Persistence;

namespace MODELZONE.Infrastructure.Services;

public class UserAdminService : IUserAdminService
{
    private const string AdminRole = "Admin";

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AppDbContext _context;

    public UserAdminService(
        UserManager<ApplicationUser> userManager,
        AppDbContext context)
    {
        _userManager = userManager;
        _context = context;
    }

    public async Task<List<AdminUserDto>> GetUsersAsync()
    {
        var users = await _userManager.Users
            .OrderByDescending(u => u.Id)
            .ToListAsync();

        var admins = await _userManager.GetUsersInRoleAsync(AdminRole);
        var adminIds = admins.Select(a => a.Id).ToHashSet();

        // Rendelésszám és költés felhasználónként (a lemondott rendelések nélkül)
        var stats = await _context.Orders
            .Where(o => o.Status != "Cancelled")
            .GroupBy(o => o.UserId)
            .Select(g => new
            {
                UserId = g.Key,
                Count = g.Count(),
                Spent = g.Sum(o => o.TotalPrice)
            })
            .ToListAsync();

        var statsByUser = stats.ToDictionary(s => s.UserId);

        return users.Select(user =>
        {
            statsByUser.TryGetValue(user.Id, out var userStats);

            return new AdminUserDto
            {
                Id = user.Id,
                Name = string.IsNullOrWhiteSpace(user.FullName)
                    ? user.UserName ?? string.Empty
                    : user.FullName,
                Email = user.Email ?? string.Empty,
                CreatedAt = user.CreatedAt.HasValue
                    ? DateTime.SpecifyKind(user.CreatedAt.Value, DateTimeKind.Utc)
                    : null,
                IsBanned = IsBanned(user),
                IsAdmin = adminIds.Contains(user.Id),
                OrderCount = userStats?.Count ?? 0,
                TotalSpent = userStats?.Spent ?? 0m
            };
        }).ToList();
    }

    public async Task SetBannedAsync(int userId, bool isBanned, int actingUserId)
    {
        var user = await FindManageableUserAsync(userId, actingUserId);

        if (isBanned)
        {
            await _userManager.SetLockoutEnabledAsync(user, true);

            // Nem DateTimeOffset.MaxValue: azt a MySQL datetime mező nem tudja tárolni.
            var result = await _userManager.SetLockoutEndDateAsync(
                user,
                DateTimeOffset.UtcNow.AddYears(100));

            EnsureSucceeded(result);
        }
        else
        {
            var result = await _userManager.SetLockoutEndDateAsync(user, null);

            EnsureSucceeded(result);

            await _userManager.ResetAccessFailedCountAsync(user);
        }
    }

    public async Task DeleteUserAsync(int userId, int actingUserId)
    {
        var user = await FindManageableUserAsync(userId, actingUserId);

        // A felhasználó kosara törlődik, a korábbi rendelései megmaradnak.
        var cart = await _context.Carts
            .FirstOrDefaultAsync(c => c.UserId == user.Id);

        if (cart != null)
        {
            _context.Carts.Remove(cart);
            await _context.SaveChangesAsync();
        }

        var deleteResult = await _userManager.DeleteAsync(user);

        EnsureSucceeded(deleteResult);
    }

    private async Task<ApplicationUser> FindManageableUserAsync(int userId, int actingUserId)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());

        if (user == null)
        {
            throw new KeyNotFoundException("A felhasználó nem található.");
        }

        if (user.Id == actingUserId)
        {
            throw new InvalidOperationException("A saját fiókodat nem módosíthatod itt.");
        }

        if (await _userManager.IsInRoleAsync(user, AdminRole))
        {
            throw new InvalidOperationException("Admin felhasználó nem tiltható és nem törölhető.");
        }

        return user;
    }

    private static bool IsBanned(ApplicationUser user)
    {
        return user.LockoutEnd.HasValue && user.LockoutEnd.Value > DateTimeOffset.UtcNow;
    }

    private static void EnsureSucceeded(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                string.Join(" ", result.Errors.Select(error => error.Description)));
        }
    }
}
