using Microsoft.EntityFrameworkCore;
using ProductOrderAPI.Domain.Entities;
using ProductOrderAPI.Domain.ValueObjects;

namespace ProductOrderAPI.Infrastructure.Persistence;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Inventory> Inventories => Set<Inventory>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Product configuration
        modelBuilder.Entity<Product>(entity =>
        {
            entity.ToTable("Products");
            entity.HasKey(e => e.Id);
            
            entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Description).HasMaxLength(1000);
            entity.Property(e => e.Sku).IsRequired().HasMaxLength(50);
            entity.HasIndex(e => e.Sku).IsUnique();

            entity.OwnsOne(e => e.Price, price =>
            {
                price.Property(p => p.Amount).HasColumnName("Price").HasColumnType("decimal(18,2)");
                price.Property(p => p.Currency).HasColumnName("Currency").HasMaxLength(3);
            });

            entity.HasOne(e => e.Inventory)
                .WithOne(i => i.Product)
                .HasForeignKey<Inventory>(i => i.ProductId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Inventory configuration
        modelBuilder.Entity<Inventory>(entity =>
        {
            entity.ToTable("Inventories");
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.ProductId).IsUnique();

            entity.Property(e => e.RowVersion).IsRowVersion();

            entity.Property(e => e.AvailableQuantity)
                .HasConversion(
                    v => v.Value,
                    v => new Quantity(v))
                .HasColumnName("AvailableQuantity");

            entity.Property(e => e.ReservedQuantity)
                .HasConversion(
                    v => v.Value,
                    v => new Quantity(v))
                .HasColumnName("ReservedQuantity");
        });

        // Order configuration
        modelBuilder.Entity<Order>(entity =>
        {
            entity.ToTable("Orders");
            entity.HasKey(e => e.Id);
            
            entity.Property(e => e.OrderNumber).IsRequired().HasMaxLength(50);
            entity.HasIndex(e => e.OrderNumber).IsUnique();
            
            entity.Property(e => e.CustomerId).IsRequired().HasMaxLength(100);
            entity.HasIndex(e => e.CustomerId);
            
            entity.Property(e => e.Status).HasConversion<string>().HasMaxLength(20);
            entity.HasIndex(e => e.Status);
            
            entity.Property(e => e.IdempotencyKey).HasMaxLength(100);
            entity.HasIndex(e => e.IdempotencyKey).IsUnique().HasFilter("[IdempotencyKey] IS NOT NULL");
            
            entity.Property(e => e.CancellationReason).HasMaxLength(500);

            entity.OwnsOne(e => e.ShippingAddress, address =>
            {
                address.Property(a => a.Street).HasColumnName("ShippingStreet").HasMaxLength(200);
                address.Property(a => a.City).HasColumnName("ShippingCity").HasMaxLength(100);
                address.Property(a => a.State).HasColumnName("ShippingState").HasMaxLength(100);
                address.Property(a => a.PostalCode).HasColumnName("ShippingPostalCode").HasMaxLength(20);
                address.Property(a => a.Country).HasColumnName("ShippingCountry").HasMaxLength(100);
            });

            entity.OwnsOne(e => e.TotalAmount, money =>
            {
                money.Property(m => m.Amount).HasColumnName("TotalAmount").HasColumnType("decimal(18,2)");
                money.Property(m => m.Currency).HasColumnName("Currency").HasMaxLength(3);
            });

            entity.HasMany(e => e.Items)
                .WithOne(i => i.Order)
                .HasForeignKey(i => i.OrderId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // OrderItem configuration
        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.ToTable("OrderItems");
            entity.HasKey(e => e.Id);
            
            entity.Property(e => e.ProductName).IsRequired().HasMaxLength(200);

            entity.Property(e => e.Quantity)
                .HasConversion(
                    v => v.Value,
                    v => new Quantity(v))
                .HasColumnName("Quantity");

            entity.OwnsOne(e => e.UnitPrice, money =>
            {
                money.Property(m => m.Amount).HasColumnName("UnitPrice").HasColumnType("decimal(18,2)");
                money.Property(m => m.Currency).HasColumnName("UnitPriceCurrency").HasMaxLength(3);
            });

            entity.OwnsOne(e => e.TotalPrice, money =>
            {
                money.Property(m => m.Amount).HasColumnName("TotalPrice").HasColumnType("decimal(18,2)");
                money.Property(m => m.Currency).HasColumnName("TotalPriceCurrency").HasMaxLength(3);
            });

            entity.HasOne(e => e.Product)
                .WithMany()
                .HasForeignKey(e => e.ProductId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
