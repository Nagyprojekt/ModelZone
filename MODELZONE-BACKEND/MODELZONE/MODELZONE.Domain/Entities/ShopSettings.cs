namespace MODELZONE.Domain.Entities;

// A webshop beállításai. Mindig egyetlen sor van belőle (Id = 1).
public class ShopSettings
{
    public int Id { get; set; } = 1;

    public string ShopName { get; set; } = "MODELZONE";

    public string ContactEmail { get; set; } = "kapcsolat@modelzone.hu";

    // Szállítási díj forintban
    public decimal ShippingFee { get; set; } = 1990;

    // Ettől a (kedvezmény utáni) összegtől ingyenes a szállítás
    public decimal FreeShippingFrom { get; set; } = 30000;
}
