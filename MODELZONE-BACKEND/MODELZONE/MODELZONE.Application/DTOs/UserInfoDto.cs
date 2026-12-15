namespace MODELZONE.Application.DTOs;

// A bejelentkezett felhasználó adatai (GET api/Auth/me).
public class UserInfoDto
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public List<string> Roles { get; set; } = new List<string>();
}
