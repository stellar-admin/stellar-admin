using Microsoft.Extensions.DependencyInjection;

namespace StellarAdmin.EntityFrameworkCore.IntegrationTests;

public class EfCoreContextsTests
{
    [Test]
    public async Task For_WithoutRegisteredContexts_CachesFallbackPerContainer()
    {
        // Arrange
        await using var provider = new ServiceCollection().BuildServiceProvider();
        using var firstScope = provider.CreateScope();
        using var secondScope = provider.CreateScope();

        // Act
        var first = EfCoreContexts.For(firstScope.ServiceProvider);
        var second = EfCoreContexts.For(secondScope.ServiceProvider);

        // Assert
        await Assert.That(ReferenceEquals(first, second)).IsTrue();
    }
}
