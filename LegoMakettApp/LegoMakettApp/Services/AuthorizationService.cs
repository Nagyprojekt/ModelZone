using LegoMakettApp.Models;

namespace LegoMakettApp.Services;

public enum AppPermission
{
    ViewDashboard,
    ViewProducts,
    ManageOrders,
    ManageCustomers,
    ManageProducts,
    ManageInventory,
    ManageUsers,
    ManageBackend
}

public sealed class AuthorizationService
{
    public bool Can(AuthenticatedUser? user, AppPermission permission)
    {
        if (user == null)
            return false;

        if (user.Role == UserRole.Administrator)
            return true;

        return user.Role switch
        {
            UserRole.Clerk => permission is
                AppPermission.ManageOrders or
                AppPermission.ManageCustomers or
                AppPermission.ViewProducts,
            UserRole.Stockkeeper => permission is
                AppPermission.ViewProducts or
                AppPermission.ManageProducts or
                AppPermission.ManageInventory,
            _ => false
        };
    }

    public void Demand(AuthenticatedUser? user, AppPermission permission)
    {
        if (!Can(user, permission))
            throw new UnauthorizedAccessException("Nincs jogosultságod ehhez a művelethez.");
    }
}
