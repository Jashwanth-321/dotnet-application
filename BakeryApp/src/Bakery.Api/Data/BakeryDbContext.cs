using Bakery.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Bakery.Api.Data;

public class BakeryDbContext(DbContextOptions<BakeryDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Product>(e =>
        {
            e.Property(p => p.Price).HasPrecision(10, 2);
            e.Property(p => p.Name).HasMaxLength(100);
            e.Property(p => p.Category).HasMaxLength(50);
        });

        modelBuilder.Entity<Order>(e =>
        {
            e.Property(o => o.Total).HasPrecision(10, 2);
            e.Property(o => o.CustomerName).HasMaxLength(100);
            e.Property(o => o.Phone).HasMaxLength(20);
            e.HasMany(o => o.Items).WithOne().HasForeignKey(i => i.OrderId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<OrderItem>(e =>
        {
            e.Property(i => i.UnitPrice).HasPrecision(10, 2);
            e.Property(i => i.ProductName).HasMaxLength(100);
        });
    }
}
