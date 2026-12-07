using System.Net;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using StellarAdmin.EntityFrameworkCore.IntegrationTests.Fixtures;
using StellarAdmin.EntityFrameworkCore.IntegrationTests.Infrastructure;
using StellarAdmin.Resources.Options;
using StellarAdmin.Testing;
using TUnit.Assertions;
using TUnit.Core;

namespace StellarAdmin.EntityFrameworkCore.IntegrationTests.Resources;

public class ResourceConfigurationTests
{
    [Test]
    public async Task ItemsOfAnotherValueType_KeepDefaultEditorAndLogProblem()
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync(configureAdmin: admin =>
            admin.AddEfCoreResource<Product>(resource =>
                resource.AllowCreate(create =>
                    create.Fields(fields =>
                        fields
                            .Add(product => product.Name)
                            .UseNativeSelectEditor(select =>
                                select.UseItems<Category>(
                                    category => category.Id,
                                    category => category.Name
                                )
                            )
                    )
                )
            )
        );
        using var client = sut.GetTestClient();

        // Act
        using var response = await client.GetAsync("/stellaradmin/products/create");

        // Assert
        var logs = sut.Services.GetRequiredService<RecordingLoggerProvider>();
        var html = await response.Content.ReadAsStringAsync();
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(html).DoesNotContain("<select");
        await Assert
            .That(logs.ConfigurationProblems.Single().Message)
            .Contains("its items' values are Int32, and Name holds String");
    }

    [Test]
    public async Task UnmappedEntity_MakesOnlyThatResourceUnavailable()
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync(configureAdmin: admin =>
            admin.AddEfCoreResource<Supplier>()
        );
        using var client = sut.GetTestClient();

        // Act
        using var unmapped = await client.GetAsync("/stellaradmin/suppliers");
        using var products = await client.GetAsync("/stellaradmin/products");

        // Assert
        var logs = sut.Services.GetRequiredService<RecordingLoggerProvider>();
        await Assert.That(unmapped.StatusCode).IsEqualTo(HttpStatusCode.NotFound);
        await Assert.That(products.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert
            .That(logs.ConfigurationProblems.Single().Message)
            .Contains("because no registered DbContext maps Supplier.");
    }

    [Test]
    public async Task SeparateProviders_DoNotShareSearchConfiguration()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddDbContext<CatalogDbContext>(options =>
            options.UseSqlite("Data Source=:memory:")
        );
        services.AddStellarAdmin(admin =>
            admin.AddEfCoreResource<Product>(resource =>
                resource.Index(index =>
                {
                    index.EnableSearch(
                        term => product => product.Name.Contains(term),
                        search => search.Placeholder = "Find products"
                    );
                    index.AddTable("table");
                })
            )
        );
        using var first = services.BuildServiceProvider();
        using var second = services.BuildServiceProvider();

        // Act
        var firstOptions = first.GetRequiredService<IOptions<ResourceOptions<Product>>>().Value;
        var secondOptions = second.GetRequiredService<IOptions<ResourceOptions<Product>>>().Value;

        // Assert
        await Assert
            .That(secondOptions.Index.Search)
            .IsNotSameReferenceAs(firstOptions.Index.Search);
        await Assert.That(secondOptions.Index.Search!.Placeholder).IsEqualTo("Find products");
        await Assert
            .That(secondOptions.Index.Search)
            .IsTypeOf<EfCoreResourceSearchOptions<Product>>();
    }

    public sealed class Supplier
    {
        public int Id { get; set; }
    }
}
