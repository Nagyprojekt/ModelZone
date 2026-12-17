namespace MODELZONE.Application.DTOs;

public class CouponDto
{
    public int Id { get; set; }

    public string Code { get; set; } = string.Empty;

    // "percent" vagy "fixed"
    public string Type { get; set; } = string.Empty;

    public decimal Value { get; set; }

    public bool IsActive { get; set; }

    public int UsedCount { get; set; }

    public DateTime CreatedAt { get; set; }
}
