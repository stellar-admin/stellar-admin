using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace StellarAdmin.EntityFrameworkCore.IntegrationTests.Fixtures;

public sealed class CatalogDbContext(DbContextOptions<CatalogDbContext> options)
    : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Product>().HasKey(product => product.Number);
        modelBuilder.Entity<Product>().OwnsOne(product => product.Details);
        modelBuilder.Entity<Product>().HasQueryFilter(product => !product.Hidden);
        modelBuilder.Entity<Product>().Property(product => product.Version).IsConcurrencyToken();
        modelBuilder
            .Entity<Product>()
            .Property(product => product.Featured)
            .HasDefaultValueSql("0");
        modelBuilder
            .Entity<Product>()
            .Property(product => product.GeneratedCode)
            .HasComputedColumnSql("Price * 2");
        modelBuilder
            .Entity<Product>()
            .Property(product => product.ImmutableCode)
            .Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Ignore);
    }
}
