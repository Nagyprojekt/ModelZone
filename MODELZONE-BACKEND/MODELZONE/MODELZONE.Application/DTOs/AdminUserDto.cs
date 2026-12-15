namespace MODELZONE.Application.DTOs;

// Egy felhasználó sora az admin felület Felhasználók oldalán.
public class AdminUserDto
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public DateTime? CreatedAt { get; set; }

    public bool IsBanned { get; set; }

    public bool IsAdmin { get; set; }

    // A lemondott rendelések nélkül
    public int OrderCount { get; set; }

    public decimal TotalSpent { get; set; }
}
