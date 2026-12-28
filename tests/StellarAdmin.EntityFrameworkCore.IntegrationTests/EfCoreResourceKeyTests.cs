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

    [Test]
    public async Task TryCreatePredicate_LongGuidAndStringKeys_ParameterizeAndRejectInvalid()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<KeyTypesDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;
        await using var db = new KeyTypesDbContext(options);
        var guid = Guid.Parse("11111111-2222-3333-4444-555555555555");

        // Act
        var longValid = EfCoreResourceKey.TryCreatePredicate<LongKeyEntity>(
            db,
            "9000000000001",
            out var longPredicate
        );
        var longInvalid = EfCoreResourceKey.TryCreatePredicate<LongKeyEntity>(
            db,
            "not-a-long",
            out _
        );
        var guidValid = EfCoreResourceKey.TryCreatePredicate<GuidKeyEntity>(
            db,
            guid.ToString(),
            out var guidPredicate
        );
        var guidInvalid = EfCoreResourceKey.TryCreatePredicate<GuidKeyEntity>(
            db,
            "not-a-guid",
            out _
        );
        var stringValid = EfCoreResourceKey.TryCreatePredicate<StringKeyEntity>(
            db,
            "sku-42",
            out var stringPredicate
        );

        var longSql = db.Set<LongKeyEntity>().Where(longPredicate).ToQueryString();
        var guidSql = db.Set<GuidKeyEntity>().Where(guidPredicate).ToQueryString();
        var stringSql = db.Set<StringKeyEntity>().Where(stringPredicate).ToQueryString();

        // Assert
        await Assert.That(longValid).IsTrue();
        await Assert.That(longInvalid).IsFalse();
        await Assert.That(guidValid).IsTrue();
        await Assert.That(guidInvalid).IsFalse();
        await Assert.That(stringValid).IsTrue();
        await Assert.That(longSql).Contains(".param set @Value 9000000000001");
        await Assert.That(guidSql).Contains("@Value");
        await Assert.That(stringSql).Contains(".param set @Value 'sku-42'");
    }

    [Test]
    public async Task CreatePredicate_LongGuidAndStringKeys_SkipsInvalidAndParameterizesValid()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<KeyTypesDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;
        await using var db = new KeyTypesDbContext(options);
        var guid1 = Guid.Parse("11111111-2222-3333-4444-555555555555");
        var guid2 = Guid.Parse("66666666-7777-8888-9999-aaaaaaaaaaaa");

        // Act
        var longPredicate = EfCoreResourceKey.CreatePredicate<LongKeyEntity>(
            db,
            ["9000000000001", "invalid", "9000000000002"]
        );
        var guidPredicate = EfCoreResourceKey.CreatePredicate<GuidKeyEntity>(
            db,
            [guid1.ToString(), "invalid", guid2.ToString()]
        );
        var stringPredicate = EfCoreResourceKey.CreatePredicate<StringKeyEntity>(
            db,
            ["alpha", "beta"]
        );

        var longSql = db.Set<LongKeyEntity>().Where(longPredicate).ToQueryString();
        var guidSql = db.Set<GuidKeyEntity>().Where(guidPredicate).ToQueryString();
        var stringSql = db.Set<StringKeyEntity>().Where(stringPredicate).ToQueryString();

        // Assert
        await Assert.That(longSql).Contains("IN (@Value1, @Value2)");
        await Assert.That(guidSql).Contains("IN (@Value1, @Value2)");
        await Assert.That(stringSql).Contains("IN (@Value1, @Value2)");
    }

    private sealed class KeyTypesDbContext(DbContextOptions<KeyTypesDbContext> options)
        : DbContext(options)
    {
        public DbSet<LongKeyEntity> LongKeys => Set<LongKeyEntity>();

        public DbSet<GuidKeyEntity> GuidKeys => Set<GuidKeyEntity>();

        public DbSet<StringKeyEntity> StringKeys => Set<StringKeyEntity>();
    }

    private sealed class LongKeyEntity
    {
        public long Id { get; set; }
    }

    private sealed class GuidKeyEntity
    {
        public Guid Id { get; set; }
    }

    private sealed class StringKeyEntity
    {
        public string Id { get; set; } = string.Empty;
    }
}
