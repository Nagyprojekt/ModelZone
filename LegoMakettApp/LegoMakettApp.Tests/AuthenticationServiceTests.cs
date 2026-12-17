using System.Security.Cryptography;
using LegoMakettApp.Data;
using LegoMakettApp.Models;
using LegoMakettApp.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace LegoMakettApp.Tests;

public sealed class AuthenticationServiceTests : IAsyncLifetime
{
    private readonly string _databaseDirectory = Path.Combine(
        Path.GetTempPath(),
        "LegoMakettApp.AuthTests",
        Guid.NewGuid().ToString("N"));
    private string DatabasePath => Path.Combine(_databaseDirectory, "auth.db");
    private readonly AuthorizationService _authorization = new();
    private AuthenticationService _authentication = null!;

    public async Task InitializeAsync()
    {
        _authentication = new AuthenticationService(
            new AppDbContextFactory(DatabasePath),
            _authorization);
        await _authentication.InitializeAsync();
    }

    public Task DisposeAsync()
    {
        SqliteConnection.ClearAllPools();
        if (Directory.Exists(_databaseDirectory))
            Directory.Delete(_databaseDirectory, recursive: true);
        return Task.CompletedTask;
    }

    [Fact]
    public async Task LoginRejectsInvalidCredentialsAndSurvivesServiceRestart()
    {
        var password = CreateTestPassword();
        Assert.True(await _authentication.IsInitialAdministratorRequiredAsync());
        await _authentication.CreateInitialAdministratorAsync("first.admin@example.com", "Első Admin", password);
        Assert.False(await _authentication.IsInitialAdministratorRequiredAsync());

        Assert.Null(await _authentication.AuthenticateAsync("first.admin@example.com", CreateTestPassword()));
        var admin = await _authentication.AuthenticateAsync("FIRST.ADMIN@EXAMPLE.COM", password);
        Assert.NotNull(admin);
        Assert.Equal(UserRole.Administrator, admin.Role);

        var clerkPassword = CreateTestPassword();
        var clerk = await _authentication.CreateUserAsync(
            admin,
            "clerk.one@example.com",
            "Ügyintéző",
            clerkPassword,
            UserRole.Clerk);
        Assert.NotEqual(admin.Id, clerk.Id);

        var secondInstance = new AuthenticationService(
            new AppDbContextFactory(DatabasePath),
            _authorization);
        await secondInstance.InitializeAsync();
        Assert.NotNull(await secondInstance.AuthenticateAsync("first.admin@example.com", password));
        Assert.NotNull(await secondInstance.AuthenticateAsync("clerk.one@example.com", clerkPassword));

        await using var db = new AppDbContextFactory(DatabasePath).CreateDbContext([]);
        var storedAdmin = await db.Users.SingleAsync(user => user.Id == admin.Id);
        var storedClerk = await db.Users.SingleAsync(user => user.Id == clerk.Id);
        Assert.NotEqual(password, storedAdmin.PasswordHash);
        Assert.NotEqual(clerkPassword, storedClerk.PasswordHash);
        Assert.NotEqual(storedAdmin.PasswordSalt, storedClerk.PasswordSalt);
    }

    [Fact]
    public async Task LegacyAdministratorCanUpgradeToEmailLoginWithoutLosingAccount()
    {
        var legacyPath = Path.Combine(_databaseDirectory, "legacy-auth.db");
        var factory = new AppDbContextFactory(legacyPath);
        const string password = "Legacy-Admin-Password-12";
        const string legacyUserName = "legacy.admin";
        const string displayName = "Régi admin";
        const int iterations = 600_000;
        var salt = RandomNumberGenerator.GetBytes(16);
        var saltBase64 = Convert.ToBase64String(salt);
        var hash = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            iterations,
            HashAlgorithmName.SHA256,
            32);
        var hashBase64 = Convert.ToBase64String(hash);

        await using (var legacyDb = factory.CreateDbContext([]))
        {
            var migrator = legacyDb.GetService<IMigrator>();
            await migrator.MigrateAsync("20261216101402_AddUserAuthentication");
            await legacyDb.Database.ExecuteSqlInterpolatedAsync(
                $"""
                INSERT INTO Users
                    (UserName, DisplayName, Role, IsEnabled, PasswordHash, PasswordSalt, PasswordIterations, CreatedAtUtc)
                VALUES
                    ({legacyUserName}, {displayName}, {"Administrator"}, 1, {hashBase64},
                     {saltBase64}, {iterations}, {DateTime.UtcNow.ToString("O")});
                """);
        }

        var upgradedAuthentication = new AuthenticationService(factory, _authorization);
        await upgradedAuthentication.InitializeAsync();
        Assert.True(await upgradedAuthentication.IsLegacyAdministratorMigrationRequiredAsync());
        Assert.Null(await upgradedAuthentication.AuthenticateAsync("legacy.admin", password));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            upgradedAuthentication.MigrateLegacyAdministratorAsync(
                "legacy.admin",
                "incorrect-password",
                "admin@example.com"));
        await upgradedAuthentication.MigrateLegacyAdministratorAsync(
            "legacy.admin",
            password,
            "Admin@Example.com");

        Assert.False(await upgradedAuthentication.IsLegacyAdministratorMigrationRequiredAsync());
        Assert.Equal(
            "admin@example.com",
            (await upgradedAuthentication.AuthenticateAsync("ADMIN@example.com", password))?.Email);
        Assert.Null(await upgradedAuthentication.AuthenticateAsync("legacy.admin", password));
    }

    [Fact]
    public async Task DisabledUserCannotAuthenticateAndAdminCanReenableAndResetPassword()
    {
        var adminPassword = CreateTestPassword();
        await _authentication.CreateInitialAdministratorAsync("root.admin@example.com", "Admin", adminPassword);
        var admin = await _authentication.AuthenticateAsync("root.admin@example.com", adminPassword);
        Assert.NotNull(admin);

        var userPassword = CreateTestPassword();
        var user = await _authentication.CreateUserAsync(
            admin,
            "stock.user@example.com",
            "Raktáros",
            userPassword,
            UserRole.Stockkeeper);

        await _authentication.UpdateUserAsync(
            admin,
            user.Id,
            user.Email!,
            user.DisplayName,
            user.Role,
            isEnabled: false,
            newPassword: null);
        Assert.Null(await _authentication.AuthenticateAsync(user.Email!, userPassword));

        var replacementPassword = CreateTestPassword();
        await _authentication.UpdateUserAsync(
            admin,
            user.Id,
            user.Email!,
            "Raktáros 2",
            user.Role,
            isEnabled: true,
            newPassword: replacementPassword);
        Assert.Null(await _authentication.AuthenticateAsync(user.Email!, userPassword));
        Assert.Equal("Raktáros 2",
            (await _authentication.AuthenticateAsync(user.Email!, replacementPassword))?.DisplayName);
    }

    [Fact]
    public async Task DisablingAnActiveUserInvalidatesTheirExistingBusinessSession()
    {
        var adminPassword = CreateTestPassword();
        await _authentication.CreateInitialAdministratorAsync("active.admin@example.com", "Admin", adminPassword);
        var admin = await _authentication.AuthenticateAsync("active.admin@example.com", adminPassword);
        Assert.NotNull(admin);

        var stockkeeperPassword = CreateTestPassword();
        var created = await _authentication.CreateUserAsync(
            admin,
            "active.stock@example.com",
            "Raktáros",
            stockkeeperPassword,
            UserRole.Stockkeeper);
        var stockkeeper = await _authentication.AuthenticateAsync("active.stock@example.com", stockkeeperPassword);
        Assert.NotNull(stockkeeper);
        Assert.True(await _authentication.IsSessionActiveAsync(stockkeeper));

        var store = new WorkshopStore(
            stockkeeper,
            _authorization,
            new WorkshopDataService(new AppDbContextFactory(DatabasePath)),
            _authentication);
        await _authentication.UpdateUserAsync(
            admin,
            created.Id,
            created.Email!,
            created.DisplayName,
            created.Role,
            isEnabled: false,
            newPassword: null);

        Assert.False(await _authentication.IsSessionActiveAsync(stockkeeper));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            store.UpdateStockAsync(new ProductItem { Sku = "BLOCKED" }));
    }

    [Fact]
    public async Task RolePermissionsAreEnforcedByBusinessServices()
    {
        var admin = new AuthenticatedUser(1, "admin@example.com", "Admin", UserRole.Administrator);
        var clerk = new AuthenticatedUser(2, "clerk@example.com", "Ügyintéző", UserRole.Clerk);
        var stockkeeper = new AuthenticatedUser(3, "stock@example.com", "Raktáros", UserRole.Stockkeeper);

        Assert.All(Enum.GetValues<AppPermission>(), permission =>
            Assert.True(_authorization.Can(admin, permission)));
        Assert.True(_authorization.Can(clerk, AppPermission.ManageOrders));
        Assert.True(_authorization.Can(clerk, AppPermission.ManageCustomers));
        Assert.True(_authorization.Can(clerk, AppPermission.ViewProducts));
        Assert.False(_authorization.Can(clerk, AppPermission.ManageInventory));
        Assert.False(_authorization.Can(clerk, AppPermission.ManageUsers));
        Assert.True(_authorization.Can(stockkeeper, AppPermission.ManageProducts));
        Assert.True(_authorization.Can(stockkeeper, AppPermission.ManageInventory));
        Assert.False(_authorization.Can(stockkeeper, AppPermission.ManageOrders));
        Assert.False(_authorization.Can(stockkeeper, AppPermission.ManageCustomers));

        var store = new WorkshopStore(
            clerk,
            _authorization,
            new WorkshopDataService(new AppDbContextFactory(DatabasePath)));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            store.AddProductAsync(new ProductItem { Sku = "BLOCKED" }));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _authentication.GetUsersAsync(clerk));
    }

    [Fact]
    public void LogoutClearsTheInMemorySession()
    {
        var session = new UserSessionService();
        var user = new AuthenticatedUser(5, "admin@example.com", "Admin", UserRole.Administrator);

        session.SignIn(user);
        Assert.Same(user, session.CurrentUser);

        session.SignOut();
        Assert.Null(session.CurrentUser);
    }

    [Fact]
    public async Task LastEnabledAdministratorCannotBeDemotedOrDisabled()
    {
        var password = CreateTestPassword();
        await _authentication.CreateInitialAdministratorAsync("only.admin@example.com", "Admin", password);
        var admin = await _authentication.AuthenticateAsync("only.admin@example.com", password);
        Assert.NotNull(admin);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _authentication.UpdateUserAsync(
                admin,
                admin.Id,
                admin.Email,
                admin.DisplayName,
                UserRole.Clerk,
                isEnabled: true,
                newPassword: null));
    }

    private static string CreateTestPassword() =>
        $"Test-{Convert.ToHexString(RandomNumberGenerator.GetBytes(18))}-aA1";
}
