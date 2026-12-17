using Bakery.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Bakery.Api.Data;

public static class DatabaseInitializer
{
    private const int MaxAttempts = 10;

    public static async Task InitializeAsync(IServiceProvider services, ILogger logger)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BakeryDbContext>();

        // The database container can take a few seconds to accept connections.
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await db.Database.EnsureCreatedAsync();
                break;
            }
            catch (Exception ex) when (attempt < MaxAttempts)
            {
                logger.LogWarning(ex, "Database not ready (attempt {Attempt}/{Max}), retrying...", attempt, MaxAttempts);
                await Task.Delay(TimeSpan.FromSeconds(2));
            }
        }

        if (!await db.Products.AnyAsync())
        {
            var products = SeedProducts();
            db.Products.AddRange(products);
            await db.SaveChangesAsync();
            logger.LogInformation("Seeded {Count} bakery products", products.Count);
        }
    }

    private static List<Product> SeedProducts() =>
    [
        new() { Name = "Butter Croissant", Description = "Flaky, buttery layers baked every morning", Category = "Pastries", Price = 120m, Emoji = "🥐" },
        new() { Name = "Chocolate Croissant", Description = "Croissant filled with dark chocolate", Category = "Pastries", Price = 150m, Emoji = "🥐" },
        new() { Name = "Cinnamon Roll", Description = "Soft roll with cinnamon sugar and cream cheese glaze", Category = "Pastries", Price = 110m, Emoji = "🥮" },
        new() { Name = "Blueberry Muffin", Description = "Packed with fresh blueberries", Category = "Pastries", Price = 90m, Emoji = "🧁" },
        new() { Name = "Sourdough Loaf", Description = "Slow-fermented, crusty country loaf", Category = "Breads", Price = 250m, Emoji = "🍞" },
        new() { Name = "Multigrain Bread", Description = "Seeds and whole grains, great for toast", Category = "Breads", Price = 220m, Emoji = "🍞" },
        new() { Name = "Garlic Focaccia", Description = "Olive oil, rosemary and roasted garlic", Category = "Breads", Price = 180m, Emoji = "🫓" },
        new() { Name = "Chocolate Truffle Cake", Description = "Rich dark chocolate sponge (500g)", Category = "Cakes", Price = 1200m, Emoji = "🎂" },
        new() { Name = "Red Velvet Cupcake", Description = "Cream cheese frosting, classic red velvet", Category = "Cakes", Price = 80m, Emoji = "🧁" },
        new() { Name = "Vanilla Bean Cheesecake", Description = "Baked New York style with a biscuit base", Category = "Cakes", Price = 650m, Emoji = "🍰" },
        new() { Name = "Chocolate Chip Cookie", Description = "Crisp edges, chewy center", Category = "Cookies", Price = 45m, Emoji = "🍪" },
        new() { Name = "Oatmeal Raisin Cookie", Description = "Hearty oats with plump raisins", Category = "Cookies", Price = 40m, Emoji = "🍪" },
    ];
}
