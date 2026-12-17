using Bakery.Api.Data;
using Bakery.Api.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<BakeryDbContext>(options =>
    options.UseNpgsql(ResolveConnectionString(builder.Configuration)));
builder.Services.AddCors(options =>
    options.AddDefaultPolicy(policy => policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

app.UseCors();

var logger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("DatabaseInitializer");
await DatabaseInitializer.InitializeAsync(app.Services, logger);

app.MapGet("/api/health", () => Results.Ok(new { status = "ok" }));

app.MapGet("/api/products", async (BakeryDbContext db, string? category) =>
{
    var query = db.Products.Where(p => p.IsAvailable);
    if (!string.IsNullOrWhiteSpace(category))
    {
        query = query.Where(p => p.Category == category);
    }

    return Results.Ok(await query.OrderBy(p => p.Category).ThenBy(p => p.Name).ToListAsync());
});

app.MapGet("/api/products/{id:int}", async (int id, BakeryDbContext db) =>
    await db.Products.FindAsync(id) is { } product ? Results.Ok(product) : Results.NotFound());

app.MapGet("/api/orders", async (BakeryDbContext db) =>
    Results.Ok(await db.Orders.Include(o => o.Items).OrderByDescending(o => o.CreatedAt).ToListAsync()));

app.MapPost("/api/orders", async (CreateOrderRequest request, BakeryDbContext db) =>
{
    if (string.IsNullOrWhiteSpace(request.CustomerName))
    {
        return Results.BadRequest(new { error = "Customer name is required." });
    }

    if (request.Items is null || request.Items.Count == 0)
    {
        return Results.BadRequest(new { error = "Order must contain at least one item." });
    }

    if (request.Items.Any(i => i.Quantity < 1 || i.Quantity > 50))
    {
        return Results.BadRequest(new { error = "Quantity must be between 1 and 50." });
    }

    var productIds = request.Items.Select(i => i.ProductId).Distinct().ToList();
    var products = await db.Products
        .Where(p => productIds.Contains(p.Id) && p.IsAvailable)
        .ToDictionaryAsync(p => p.Id);

    if (products.Count != productIds.Count)
    {
        return Results.BadRequest(new { error = "One or more products are unavailable." });
    }

    var order = new Order
    {
        CustomerName = request.CustomerName.Trim(),
        Phone = request.Phone?.Trim() ?? string.Empty,
        CreatedAt = DateTime.UtcNow,
        Items = request.Items.Select(i =>
        {
            var product = products[i.ProductId];
            return new OrderItem
            {
                ProductId = product.Id,
                ProductName = product.Name,
                UnitPrice = product.Price,
                Quantity = i.Quantity
            };
        }).ToList()
    };
    order.Total = order.Items.Sum(i => i.UnitPrice * i.Quantity);

    db.Orders.Add(order);
    await db.SaveChangesAsync();

    return Results.Created($"/api/orders/{order.Id}", order);
});

app.Run();

// Accepts either a Heroku/Applyn style DATABASE_URL (postgres://user:pass@host:port/db)
// or a standard "ConnectionStrings:Default" value from configuration.
static string ResolveConnectionString(IConfiguration configuration)
{
    var databaseUrl = Environment.GetEnvironmentVariable("DATABASE_URL");
    if (string.IsNullOrWhiteSpace(databaseUrl))
    {
        return configuration.GetConnectionString("Default")
               ?? throw new InvalidOperationException("Set DATABASE_URL or ConnectionStrings:Default.");
    }

    var uri = new Uri(databaseUrl);
    var userInfo = uri.UserInfo.Split(':', 2);

    return new NpgsqlConnectionStringBuilder
    {
        Host = uri.Host,
        Port = uri.Port > 0 ? uri.Port : 5432,
        Database = uri.AbsolutePath.TrimStart('/'),
        Username = Uri.UnescapeDataString(userInfo[0]),
        Password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : string.Empty
    }.ConnectionString;
}
