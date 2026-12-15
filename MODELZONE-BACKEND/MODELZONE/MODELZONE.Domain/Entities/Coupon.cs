namespace MODELZONE.Domain.Entities;

public class Coupon
{
    public const string TypePercent = "percent";
    public const string TypeFixed = "fixed";

    public int Id { get; set; }

    // Mindig NAGYBETŰS, egyedi.
    public string Code { get; set; } = string.Empty;

    // "percent" (százalékos) vagy "fixed" (fix összeg forintban)
    public string Type { get; set; } = TypePercent;

    public decimal Value { get; set; }

    public bool IsActive { get; set; } = true;

    // Hányszor használták fel (rendelés leadásakor nő).
    public int UsedCount { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
