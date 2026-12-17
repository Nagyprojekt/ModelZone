
namespace MODELZONE.Domain.Entities;

public class Category
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    // A főoldal "Legnépszerűbb kategóriák" részében megjelenik-e (legfeljebb 2 kategória).
    public bool IsFeatured { get; set; }

    public ICollection<Product> Products { get; set; } = new List<Product>();
}
