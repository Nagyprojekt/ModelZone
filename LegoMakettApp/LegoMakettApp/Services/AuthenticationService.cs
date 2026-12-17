using System.Security.Cryptography;
using System.Net.Mail;
using LegoMakettApp.Data;
using LegoMakettApp.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace LegoMakettApp.Services;

public sealed class AuthenticationService(
    AppDbContextFactory contextFactory,
    AuthorizationService authorization)
{
    private const int PasswordIterations = 600_000;
    private const int SaltSize = 16;
    private const int HashSize = 32;
    private static readonly byte[] DummySalt = RandomNumberGenerator.GetBytes(SaltSize);
    private static readonly byte[] DummyHash = RandomNumberGenerator.GetBytes(HashSize);

    public async Task InitializeAsync()
    {
        await using var db = contextFactory.CreateDbContext([]);
        await db.Database.MigrateAsync();
    }

    public async Task<bool> IsInitialAdministratorRequiredAsync()
    {
        await using var db = contextFactory.CreateDbContext([]);
        return !await db.Users.AnyAsync();
    }

    public async Task<bool> IsLegacyAdministratorMigrationRequiredAsync()
    {
        await using var db = contextFactory.CreateDbContext([]);
        var administratorHasEmail = await db.Users.AnyAsync(user =>
            user.IsEnabled &&
            user.Role == UserRole.Administrator &&
            user.Email != null);
        if (administratorHasEmail)
            return false;

        return await db.Users.AnyAsync(user =>
            user.IsEnabled &&
            user.Role == UserRole.Administrator &&
            user.LegacyUserName != null);
    }

    public async Task CreateInitialAdministratorAsync(string email, string displayName, string password)
    {
        var normalizedEmail = NormalizeEmail(email);
        ValidateDisplayName(displayName);
        ValidatePassword(password);
        var passwordData = HashPassword(password);

        await using var db = contextFactory.CreateDbContext([]);
        await using var transaction = await db.Database.BeginTransactionAsync();
        if (await db.Users.AnyAsync())
            throw new InvalidOperationException("Az első adminisztrátor már létre lett hozva.");

        db.Users.Add(new User
        {
            Email = normalizedEmail,
            DisplayName = displayName.Trim(),
            Role = UserRole.Administrator,
            IsEnabled = true,
            PasswordHash = passwordData.Hash,
            PasswordSalt = passwordData.Salt,
            PasswordIterations = PasswordIterations,
            CreatedAtUtc = DateTime.UtcNow
        });

        await SaveWithDuplicateEmailCheckAsync(db);
        await transaction.CommitAsync();
    }

    public async Task MigrateLegacyAdministratorAsync(string legacyUserName, string password, string email)
    {
        var normalizedEmail = NormalizeEmail(email);
        await using var db = contextFactory.CreateDbContext([]);
        await using var transaction = await db.Database.BeginTransactionAsync();
        if (await db.Users.AnyAsync(user =>
                user.IsEnabled &&
                user.Role == UserRole.Administrator &&
                user.Email != null))
        {
            throw new InvalidOperationException("Már van e-mail-címmel rendelkező aktív adminisztrátor.");
        }

        var user = await db.Users.SingleOrDefaultAsync(item =>
            item.LegacyUserName == legacyUserName.Trim() &&
            item.IsEnabled &&
            item.Role == UserRole.Administrator);
        if (user == null || !VerifyPassword(
                password,
                Convert.FromBase64String(user.PasswordSalt),
                Convert.FromBase64String(user.PasswordHash),
                user.PasswordIterations))
        {
            throw new UnauthorizedAccessException("A régi adminisztrátori felhasználónév vagy jelszó hibás.");
        }

        user.Email = normalizedEmail;
        user.LegacyUserName = null;
        await SaveWithDuplicateEmailCheckAsync(db);
        await transaction.CommitAsync();
    }

    public async Task<AuthenticatedUser?> AuthenticateAsync(string email, string password)
    {
        string normalizedEmail;
        try
        {
            normalizedEmail = NormalizeEmail(email);
        }
        catch (ArgumentException)
        {
            VerifyPassword(password, DummySalt, DummyHash, PasswordIterations);
            return null;
        }

        await using var db = contextFactory.CreateDbContext([]);
        var user = await db.Users.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Email == normalizedEmail);

        var salt = user == null ? DummySalt : Convert.FromBase64String(user.PasswordSalt);
        var expectedHash = user == null ? DummyHash : Convert.FromBase64String(user.PasswordHash);
        var iterations = user == null ? PasswordIterations : user.PasswordIterations;
        var passwordMatches = VerifyPassword(password, salt, expectedHash, iterations);

        if (user == null || !user.IsEnabled || !passwordMatches)
            return null;

        return ToAuthenticatedUser(user);
    }

    public async Task<bool> IsSessionActiveAsync(AuthenticatedUser user)
    {
        await using var db = contextFactory.CreateDbContext([]);
        var storedUser = await db.Users.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == user.Id);
        return storedUser is { IsEnabled: true } &&
            storedUser.Role == user.Role &&
            string.Equals(storedUser.Email, user.Email, StringComparison.OrdinalIgnoreCase);
    }

    public async Task<List<UserSummary>> GetUsersAsync(AuthenticatedUser actor)
    {
        authorization.Demand(actor, AppPermission.ManageUsers);
        await using var db = contextFactory.CreateDbContext([]);
        await DemandActiveAdministratorAsync(db, actor);
        var users = await db.Users.AsNoTracking()
            .OrderBy(user => user.Email)
            .ToListAsync();

        return users.Select(user => new UserSummary(
            user.Id,
            user.Email,
            user.DisplayName,
            user.Role,
            user.IsEnabled)).ToList();
    }

    public async Task<UserSummary> CreateUserAsync(
        AuthenticatedUser actor,
        string email,
        string displayName,
        string password,
        UserRole role)
    {
        authorization.Demand(actor, AppPermission.ManageUsers);
        var normalizedEmail = NormalizeEmail(email);
        ValidateDisplayName(displayName);
        ValidateRole(role);
        ValidatePassword(password);
        var passwordData = HashPassword(password);

        await using var db = contextFactory.CreateDbContext([]);
        await using var transaction = await db.Database.BeginTransactionAsync();
        await DemandActiveAdministratorAsync(db, actor);
        var user = new User
        {
            Email = normalizedEmail,
            DisplayName = displayName.Trim(),
            Role = role,
            IsEnabled = true,
            PasswordHash = passwordData.Hash,
            PasswordSalt = passwordData.Salt,
            PasswordIterations = PasswordIterations,
            CreatedAtUtc = DateTime.UtcNow
        };

        db.Users.Add(user);
        await SaveWithDuplicateEmailCheckAsync(db);
        await transaction.CommitAsync();
        return ToSummary(user);
    }

    public async Task<UserSummary> UpdateUserAsync(
        AuthenticatedUser actor,
        int userId,
        string email,
        string displayName,
        UserRole role,
        bool isEnabled,
        string? newPassword)
    {
        authorization.Demand(actor, AppPermission.ManageUsers);
        var normalizedEmail = NormalizeEmail(email);
        ValidateDisplayName(displayName);
        ValidateRole(role);
        if (!string.IsNullOrEmpty(newPassword))
            ValidatePassword(newPassword);

        await using var db = contextFactory.CreateDbContext([]);
        await using var transaction = await db.Database.BeginTransactionAsync();
        await DemandActiveAdministratorAsync(db, actor);
        var user = await db.Users.SingleOrDefaultAsync(item => item.Id == userId)
            ?? throw new KeyNotFoundException("A felhasználó nem található.");

        if (user.Id == actor.Id && (!isEnabled || role != UserRole.Administrator))
            throw new InvalidOperationException("A bejelentkezett adminisztrátor nem tilthatja le vagy fokozhatja le saját magát.");

        var isLosingAdminAccess = user.IsEnabled &&
            user.Role == UserRole.Administrator &&
            (!isEnabled || role != UserRole.Administrator);
        if (isLosingAdminAccess &&
            !await db.Users.AnyAsync(item =>
                item.Id != user.Id &&
                item.IsEnabled &&
                item.Role == UserRole.Administrator))
        {
            throw new InvalidOperationException("Az utolsó aktív adminisztrátor nem tiltható le és nem fokozható le.");
        }

        user.Email = normalizedEmail;
        user.LegacyUserName = null;
        user.DisplayName = displayName.Trim();
        user.Role = role;
        user.IsEnabled = isEnabled;
        if (!string.IsNullOrEmpty(newPassword))
        {
            var passwordData = HashPassword(newPassword);
            user.PasswordHash = passwordData.Hash;
            user.PasswordSalt = passwordData.Salt;
            user.PasswordIterations = PasswordIterations;
        }

        await SaveWithDuplicateEmailCheckAsync(db);
        await transaction.CommitAsync();
        return ToSummary(user);
    }

    private static string NormalizeEmail(string email)
    {
        var normalized = email.Trim();
        if (normalized.Length > 254)
            throw new ArgumentException("Az e-mail-cím legfeljebb 254 karakteres lehet.", nameof(email));

        MailAddress parsed;
        try
        {
            parsed = new MailAddress(normalized);
        }
        catch (FormatException)
        {
            throw new ArgumentException("Adj meg érvényes e-mail-címet.", nameof(email));
        }

        var atIndex = normalized.LastIndexOf('@');
        var domainDotIndex = normalized.IndexOf('.', atIndex + 1);
        if (!string.Equals(parsed.Address, normalized, StringComparison.OrdinalIgnoreCase) ||
            atIndex <= 0 ||
            domainDotIndex <= atIndex + 1 ||
            domainDotIndex == normalized.Length - 1)
        {
            throw new ArgumentException("Adj meg érvényes e-mail-címet.", nameof(email));
        }

        return normalized.ToLowerInvariant();
    }

    private static void ValidateDisplayName(string displayName)
    {
        if (string.IsNullOrWhiteSpace(displayName) || displayName.Trim().Length > 120)
            throw new ArgumentException("A megjelenített név 1–120 karakteres lehet.", nameof(displayName));
    }

    private static void ValidatePassword(string password)
    {
        if (password.Length < 12)
            throw new ArgumentException("A jelszónak legalább 12 karakter hosszúnak kell lennie.", nameof(password));
    }

    private static void ValidateRole(UserRole role)
    {
        if (!Enum.IsDefined(role))
            throw new ArgumentOutOfRangeException(nameof(role), "Érvénytelen felhasználói szerepkör.");
    }

    private static async Task DemandActiveAdministratorAsync(AppDbContext db, AuthenticatedUser actor)
    {
        var isActiveAdministrator = await db.Users.AnyAsync(user =>
            user.Id == actor.Id &&
            user.IsEnabled &&
            user.Role == UserRole.Administrator &&
            user.Email == actor.Email);
        if (!isActiveAdministrator)
            throw new UnauthorizedAccessException("Az adminisztrátori munkamenet már nem aktív.");
    }

    private static (string Hash, string Salt) HashPassword(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            PasswordIterations,
            HashAlgorithmName.SHA256,
            HashSize);
        return (Convert.ToBase64String(hash), Convert.ToBase64String(salt));
    }

    private static bool VerifyPassword(string password, byte[] salt, byte[] expectedHash, int iterations)
    {
        if (iterations <= 0 || expectedHash.Length == 0)
            return false;

        var actualHash = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            iterations,
            HashAlgorithmName.SHA256,
            expectedHash.Length);
        return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
    }

    private static async Task SaveWithDuplicateEmailCheckAsync(AppDbContext db)
    {
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is SqliteException { SqliteExtendedErrorCode: 2067 })
        {
            throw new InvalidOperationException("Ez az e-mail-cím már használatban van.", exception);
        }
    }

    private static AuthenticatedUser ToAuthenticatedUser(User user) =>
        new(user.Id, user.Email!, user.DisplayName, user.Role);

    private static UserSummary ToSummary(User user) =>
        new(user.Id, user.Email, user.DisplayName, user.Role, user.IsEnabled);
}
