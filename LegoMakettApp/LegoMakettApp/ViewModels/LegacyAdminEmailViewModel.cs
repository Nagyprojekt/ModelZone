using LegoMakettApp.Services;

namespace LegoMakettApp.ViewModels;

public sealed class LegacyAdminEmailViewModel(AuthenticationService authenticationService)
{
    public Task MigrateAsync(string legacyUserName, string password, string email) =>
        authenticationService.MigrateLegacyAdministratorAsync(legacyUserName, password, email);
}
