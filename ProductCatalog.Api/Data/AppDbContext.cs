using Microsoft.EntityFrameworkCore;
using ProductCatalog.Api.Models;

namespace ProductCatalog.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var product = modelBuilder.Entity<Product>();

        product.ToTable("Products");

        product.HasKey(p => p.Id);

        product.HasIndex(p => p.Sku).IsUnique();

        product.Property(p => p.Sku)
            .HasMaxLength(32)
            .IsRequired();

        product.Property(p => p.Name)
            .HasMaxLength(200)
            .IsRequired();

        product.Property(p => p.Description)
            .HasMaxLength(2000);

        product.Property(p => p.Category)
            .HasMaxLength(100)
            .IsRequired();

        product.Property(p => p.Price)
            .HasColumnType("decimal(18,2)");

        product.Property(p => p.StockQuantity)
            .IsRequired();

        product.Property(p => p.CreatedAtUtc)
            .IsRequired();

        product.Property(p => p.UpdatedAtUtc)
            .IsRequired();
    }
}