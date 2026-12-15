using Microsoft.EntityFrameworkCore;
using StellarAdmin.EntityFrameworkCore.IntegrationTests.Fixtures;

namespace StellarAdmin.EntityFrameworkCore.IntegrationTests;

public class EfCoreResourceKeyTests
{
    [Test]
    public async Task TryCreatePredicate_ParameterizesKeyInGeneratedSql()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<CatalogDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;
        await using var db = new CatalogDbContext(options);

        // Act
        var parsed = EfCoreResourceKey.TryCreatePredicate<Product>(db, "987654", out var predicate);
        var query = db.Set<Product>().Where(predicate).ToQueryString();
        var selectSql = query[query.IndexOf("SELECT", StringComparison.Ordinal)..];

        // Assert
        await Assert.That(parsed).IsTrue();
        await Assert.That(query).Contains(".param set @Value 987654");
        await Assert.That(selectSql).DoesNotContain("987654");
        await Assert.That(selectSql).Contains("= @Value");
    }

    [Test]
    public async Task CreatePredicate_ParameterizesKeysInGeneratedSql()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<CatalogDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;
        await using var db = new CatalogDbContext(options);

        // Act
        var predicate = EfCoreResourceKey.CreatePredicate<Product>(db, ["987654", "876543"]);
        var query = db.Set<Product>().Where(predicate).ToQueryString();
        var selectSql = query[query.IndexOf("SELECT", StringComparison.Ordinal)..];

        // Assert
        await Assert.That(query).Contains(".param set @Value1 987654");
        await Assert.That(query).Contains(".param set @Value2 876543");
        await Assert.That(selectSql).DoesNotContain("987654");
        await Assert.That(selectSql).DoesNotContain("876543");
        await Assert.That(selectSql).Contains("IN (@Value1, @Value2)");
    }
}
