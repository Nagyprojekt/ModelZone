
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MODELZONE.Domain.Entities;

namespace MODELZONE.Infrastructure.Persistence.Configurations
{
    public class OrderConfiguration : IEntityTypeConfiguration<Order>
    {
        public void Configure(EntityTypeBuilder<Order> builder)
        {
            builder.HasKey(o => o.Id);

            builder.Property(o => o.OrderDate)
                .IsRequired();

            builder.Property(o => o.TotalPrice)
                .HasPrecision(10, 2)
                .IsRequired();

            builder.Property(o => o.Status)
                .HasMaxLength(50)
                .IsRequired();

            builder.Property(o => o.UserEmail)
                .IsRequired()
                .HasMaxLength(256);

            builder.Property(o => o.CustomerName)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(o => o.Phone)
                .IsRequired()
                .HasMaxLength(30);

            builder.Property(o => o.ShippingAddress)
                .IsRequired()
                .HasMaxLength(250);

            builder.Property(o => o.ShippingMethod)
                .IsRequired()
                .HasMaxLength(50);

            builder.Property(o => o.PaymentMethod)
                .IsRequired()
                .HasMaxLength(50);

            builder.Property(o => o.Note)
                .IsRequired()
                .HasMaxLength(500);

            builder.Property(o => o.CouponCode)
                .IsRequired()
                .HasMaxLength(50);

            builder.Property(o => o.DiscountAmount)
                .HasPrecision(10, 2);

            builder.Property(o => o.ShippingFee)
                .HasPrecision(10, 2);

            builder.HasMany(o => o.Items)
                .WithOne(i => i.Order)
                .HasForeignKey(i => i.OrderId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
