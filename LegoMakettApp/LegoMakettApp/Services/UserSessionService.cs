using LegoMakettApp.Models;

namespace LegoMakettApp.Services;

public sealed class UserSessionService
{
    public AuthenticatedUser? CurrentUser { get; private set; }

    public void SignIn(AuthenticatedUser user)
    {
        CurrentUser = user ?? throw new ArgumentNullException(nameof(user));
    }

    public void SignOut()
    {
        CurrentUser = null;
    }
}
