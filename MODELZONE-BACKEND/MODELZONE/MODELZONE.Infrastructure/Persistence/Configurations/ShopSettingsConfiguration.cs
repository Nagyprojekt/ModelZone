using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MODELZONE.Domain.Entities;

namespace MODELZONE.Infrastructure.Persistence.Configurations;

public class ShopSettingsConfiguration : IEntityTypeConfiguration<ShopSettings>
{
    public void Configure(EntityTypeBuilder<ShopSettings> builder)
    {
        builder.HasKey(s => s.Id);

        // Mindig egyetlen sor van (Id = 1), ezért az azonosítót mi adjuk meg.
        builder.Property(s => s.Id)
            .ValueGeneratedNever();

        builder.Property(s => s.ShopName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(s => s.ContactEmail)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(s => s.ShippingFee)
            .HasPrecision(10, 2);

        builder.Property(s => s.FreeShippingFrom)
            .HasPrecision(10, 2);
    }
}
