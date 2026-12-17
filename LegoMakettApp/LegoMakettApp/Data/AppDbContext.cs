using LegoMakettApp.Models;
using Microsoft.EntityFrameworkCore;

namespace LegoMakettApp.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<ProductItem> Products => Set<ProductItem>();
    public DbSet<OrderItem> Orders => Set<OrderItem>();
    public DbSet<CustomerItem> Customers => Set<CustomerItem>();
    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ProductItem>(entity =>
        {
            entity.ToTable("Products", table =>
                table.HasCheckConstraint(
                    "CK_Products_StockBounds",
                    "\"Stock\" >= 0 AND \"ReservedStock\" >= 0 AND \"ReservedStock\" <= \"Stock\""));
            entity.HasKey(product => product.Sku);
            entity.Property(product => product.Sku).HasMaxLength(64).UseCollation("NOCASE");
            entity.Property(product => product.Name).HasMaxLength(200).IsRequired();
            entity.Property(product => product.Brand).HasMaxLength(120).IsRequired();
            entity.Property(product => product.Category).HasMaxLength(80).IsRequired();
            entity.Property(product => product.SpecLabel).HasMaxLength(300).IsRequired();
            entity.Property(product => product.Description).HasMaxLength(2000).IsRequired();
            entity.Property(product => product.AccentHex).HasMaxLength(16).IsRequired();
            entity.Ignore(product => product.FormattedPrice);
            entity.Ignore(product => product.StockLabel);
            entity.Ignore(product => product.AvailableStock);
            entity.Ignore(product => product.IsLowStock);
            entity.Ignore(product => product.StockProgress);
            entity.Ignore(product => product.StockStatus);
            entity.Ignore(product => product.StockBadgeBg);
            entity.Ignore(product => product.StockBadgeFg);
            entity.Ignore(product => product.CategoryBadgeBg);
            entity.Ignore(product => product.CategoryBadgeFg);
        });

        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.ToTable("Orders", table =>
                table.HasCheckConstraint("CK_Orders_Quantity", "\"Quantity\" > 0"));
            entity.HasKey(order => order.OrderId);
            entity.Property(order => order.OrderId).HasMaxLength(64);
            entity.Property(order => order.Customer).HasMaxLength(200).IsRequired();
            entity.Property(order => order.Product).HasMaxLength(200).IsRequired();
            entity.Property(order => order.Category).HasMaxLength(80).IsRequired();
            entity.Property(order => order.SetCode).HasMaxLength(64).IsRequired();
            entity.Property(order => order.Date).HasMaxLength(32).IsRequired();
            entity.Property(order => order.ShippingMethod).HasMaxLength(120).IsRequired();
            entity.Property(order => order.Status).HasMaxLength(80).IsRequired();
            entity.Property(order => order.InventoryState).HasConversion<int>();
            entity.Ignore(order => order.FormattedTotal);
            entity.Ignore(order => order.QuantityLabel);
            entity.Ignore(order => order.CategoryBg);
            entity.Ignore(order => order.CategoryFg);
            entity.Ignore(order => order.StatusBg);
            entity.Ignore(order => order.StatusFg);
            entity.Ignore(order => order.CanAdvanceStatus);
            entity.Ignore(order => order.NextStatusLabel);
        });

        modelBuilder.Entity<CustomerItem>(entity =>
        {
            entity.ToTable("Customers");
            entity.HasKey(customer => customer.CustomerId);
            entity.Property(customer => customer.CustomerId).HasMaxLength(64);
            entity.Property(customer => customer.Name).HasMaxLength(200).IsRequired();
            entity.Property(customer => customer.Email).HasMaxLength(320).IsRequired();
            entity.Property(customer => customer.City).HasMaxLength(120).IsRequired();
            entity.Property(customer => customer.FavoriteTheme).HasMaxLength(200).IsRequired();
            entity.Property(customer => customer.Tier).HasMaxLength(80).IsRequired();
            entity.Property(customer => customer.LastOrderDate).HasMaxLength(32).IsRequired();
            entity.Ignore(customer => customer.Initials);
            entity.Ignore(customer => customer.FormattedSpent);
            entity.Ignore(customer => customer.TierBg);
            entity.Ignore(customer => customer.TierFg);
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("Users", table =>
                table.HasCheckConstraint("CK_Users_PasswordIterations", "\"PasswordIterations\" > 0"));
            entity.HasKey(user => user.Id);
            entity.Property(user => user.Email).HasMaxLength(254).UseCollation("NOCASE");
            entity.HasIndex(user => user.Email).IsUnique().HasFilter("\"Email\" IS NOT NULL");
            entity.Property(user => user.LegacyUserName).HasMaxLength(64);
            entity.Property(user => user.DisplayName).HasMaxLength(120).IsRequired();
            entity.Property(user => user.Role).HasConversion<string>().HasMaxLength(32);
            entity.Property(user => user.PasswordHash).HasMaxLength(128).IsRequired();
            entity.Property(user => user.PasswordSalt).HasMaxLength(64).IsRequired();
        });
    }
}
