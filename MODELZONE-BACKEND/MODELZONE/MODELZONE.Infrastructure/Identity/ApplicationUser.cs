
using Microsoft.AspNetCore.Identity;

namespace MODELZONE.Infrastructure.Identity;

public class ApplicationUser : IdentityUser<int>
{
    // A vásárló teljes neve (megjelenítésre). A bejelentkezés e-mail-címmel történik.
    public string FullName { get; set; } = string.Empty;

    // A regisztráció ideje. A migráció előtt létrejött fiókoknál null.
    public DateTime? CreatedAt { get; set; }
}
