using Microsoft.EntityFrameworkCore;
using OrdersAPI.Models;

namespace OrdersAPI.Data;

/// <summary>Orders service database (database-per-service: <c>OrdersAPIContext</c>).</summary>
public class OrdersAPIContext : DbContext
{
    public OrdersAPIContext(DbContextOptions<OrdersAPIContext> options)
        : base(options)
    {
    }

    public DbSet<Order> Orders => Set<Order>();

    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Order>(entity =>
        {
            entity.ToTable("Orders");
            entity.HasKey(o => o.OrderId);
            entity.Property(o => o.CustomerName).IsRequired().HasMaxLength(200);
        });

        modelBuilder.Entity<Product>(entity =>
        {
            entity.ToTable("Products");

            // The identifier is assigned by the Products service, not by this database,
            // so the column must not be an identity column.
            entity.HasKey(p => p.ProductId);
            entity.Property(p => p.ProductId).ValueGeneratedNever();

            entity.Property(p => p.Name).IsRequired().HasMaxLength(200);
            entity.Property(p => p.Price).HasPrecision(18, 2);
        });
    }
}
