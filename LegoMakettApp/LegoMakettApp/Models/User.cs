namespace LegoMakettApp.Models;

public enum UserRole
{
    Administrator,
    Clerk,
    Stockkeeper
}

public sealed class User
{
    public int Id { get; set; }
    public string? Email { get; set; }
    public string? LegacyUserName { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public bool IsEnabled { get; set; } = true;
    public string PasswordHash { get; set; } = string.Empty;
    public string PasswordSalt { get; set; } = string.Empty;
    public int PasswordIterations { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

public sealed record AuthenticatedUser(
    int Id,
    string Email,
    string DisplayName,
    UserRole Role)
{
    public string RoleLabel => Role switch
    {
        UserRole.Administrator => "Adminisztrátor",
        UserRole.Clerk => "Ügyintéző",
        UserRole.Stockkeeper => "Raktáros",
        _ => throw new ArgumentOutOfRangeException(nameof(Role), Role, "Ismeretlen szerepkör.")
    };
}

public sealed record UserSummary(
    int Id,
    string? Email,
    string DisplayName,
    UserRole Role,
    bool IsEnabled)
{
    public string RoleLabel => new AuthenticatedUser(Id, Email ?? string.Empty, DisplayName, Role).RoleLabel;
    public string StatusLabel => IsEnabled ? "Aktív" : "Letiltva";
}
