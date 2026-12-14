using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<OrderRow> Orders => Set<OrderRow>();
    public DbSet<OrderLineRow> OrderLines => Set<OrderLineRow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var order = modelBuilder.Entity<OrderRow>();
        order.HasKey(o => o.Id);
        order.Property(o => o.Id).HasMaxLength(50);
        order.Property(o => o.CustomerId).IsRequired().HasMaxLength(50);
        order.Property(o => o.Status).IsRequired().HasMaxLength(20);
        order.Property(o => o.CreatedAt).IsRequired();
        order.HasIndex(o => o.CustomerId);
        order.HasMany(o => o.Lines)
            .WithOne(l => l.Order)
            .HasForeignKey(l => l.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        var line = modelBuilder.Entity<OrderLineRow>();
        line.HasKey(l => l.Id);
        line.Property(l => l.OrderId).IsRequired().HasMaxLength(50);
        line.Property(l => l.ProductId).IsRequired().HasMaxLength(50);
        line.Property(l => l.Name).IsRequired().HasMaxLength(200);
        line.Property(l => l.Price).IsRequired().HasPrecision(18, 2);
        line.Property(l => l.Quantity).IsRequired();
        line.HasIndex(l => l.OrderId);
    }
}