namespace MODELZONE.Domain.Entities;

public class Product
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public decimal Price { get; set; }

    // Korábbi (áthúzott) ár, ha a termék akciós. Ha nincs akció, null.
    public decimal? OldPrice { get; set; }

    public int Stock { get; set; }

    // A kép elérési útja: pl. /uploads/products/abc.jpg (a backend szolgálja ki)
    // vagy /images/valami.jpg (a frontend public mappájából).
    public string ImageUrl { get; set; } = string.Empty;

    // Rövid jelölés a kártyán, pl. "Újdonság" vagy "Kiemelt".
    public string Badge { get; set; } = string.Empty;

    // LEGO esetén darabszám, modellnél méretarány.
    public string Pieces { get; set; } = string.Empty;

    // Ajánlott korosztály, pl. "18+".
    public string Age { get; set; } = string.Empty;

    // Az admin kikapcsolhatja a terméket. Szándékosan "tiltott" jelző, hogy a már
    // meglévő termékek a migráció után is látszódjanak (az alapérték: false).
    public bool IsDisabled { get; set; }

    public int CategoryId { get; set; }

    public Category? Category { get; set; }

    public int BrandId { get; set; }

    public Brand? Brand { get; set; }
}
