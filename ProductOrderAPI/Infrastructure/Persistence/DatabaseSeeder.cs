using ProductOrderAPI.Domain.Entities;
using ProductOrderAPI.Domain.ValueObjects;

namespace ProductOrderAPI.Infrastructure.Persistence;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(ApplicationDbContext context)
    {
        if (context.Products.Any())
        {
            return; // Database already seeded
        }

        // Note: We create products normally and they will get their own GUIDs
        // In a real scenario, you'd seed with actual data or use migrations
        var laptopProduct = new Product(
            "Laptop Pro 15",
            "High-performance laptop",
            new Money(1500.00m, "USD"),
            "LAP-PRO-15");

        var headphonesProduct = new Product(
            "Wireless Headphones",
            "Noise-cancelling headphones",
            new Money(200.00m, "USD"),
            "HEAD-WIRE-01");

        await context.Products.AddAsync(laptopProduct);
        await context.Products.AddAsync(headphonesProduct);
        await context.SaveChangesAsync();

        // Add inventory for the products
        var laptopInventory = new Inventory(
            laptopProduct.Id,
            new Quantity(50),
            new Quantity(5));

        var headphonesInventory = new Inventory(
            headphonesProduct.Id,
            new Quantity(100),
            new Quantity(10));

        await context.Inventories.AddAsync(laptopInventory);
        await context.Inventories.AddAsync(headphonesInventory);
        await context.SaveChangesAsync();
    }
}
