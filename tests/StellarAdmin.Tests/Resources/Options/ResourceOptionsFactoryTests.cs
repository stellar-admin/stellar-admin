using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using StellarAdmin.Diagnostics;
using StellarAdmin.Resources;
using StellarAdmin.Resources.Options;
using StellarAdmin.UI;

namespace StellarAdmin.Tests.Resources.Options;

public class ResourceOptionsFactoryTests
{
    [Test]
    public async Task Create_WhenIndexIsConfigured_HasOneTableLayout()
    {
        // Arrange
        var services = new ServiceCollection();
        services
            .AddStellarAdmin()
            .AddResource<Product>()
            .Index(index =>
                index.AddTable(
                    "table",
                    table =>
                    {
                        table.Columns(columns => columns.Add(product => product.Name).Sortable());
                        table.DefaultSortBy(product => product.Name);
                        table.EnablePaging();
                    }
                )
            );
        using var provider = services.BuildServiceProvider();

        // Act
        var options = provider.GetRequiredService<IOptions<ResourceOptions<Product>>>().Value;

        // Assert
        var table = await Assert
            .That(options.Index.Layouts.Single())
            .IsTypeOf<ResourceTableDataLayoutOptions>();
        await Assert.That(table!.Key).IsEqualTo("table");
        await Assert.That(table.Columns.Count).IsEqualTo(1);
        await Assert.That(table.DefaultSort!.Field).IsEqualTo(nameof(Product.Name));
        await Assert.That(table.Paging).IsNotNull();
    }

    [Test]
    public async Task Create_WhenIndexIsNotConfigured_HasNoDataLayouts()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddStellarAdmin().AddResource<Product>();
        using var provider = services.BuildServiceProvider();

        // Act
        var options = provider.GetRequiredService<IOptions<ResourceOptions<Product>>>().Value;

        // Assert
        await Assert.That(options.Index.Layouts).IsEmpty();
    }

    [Test]
    public async Task Create_WhenPageWidthsAreConfigured_PreservesConfiguredWidths()
    {
        // Arrange
        var services = new ServiceCollection();
        services
            .AddStellarAdmin()
            .AddResource<Product>()
            .UseDataSource<ProductDataSource>()
            .UseKey(product => product.Id)
            .Index(index => index.Width = PageContainerWidth.Medium)
            .AllowCreate(create => create.Width = PageContainerWidth.Small)
            .AllowEdit(edit => edit.Width = PageContainerWidth.ExtraLarge)
            .AllowView(view =>
            {
                view.Width = PageContainerWidth.Full;
                view.Fields(fields => fields.Add(product => product.Name));
            });
        using var provider = services.BuildServiceProvider();

        // Act
        var options = provider.GetRequiredService<IOptions<ResourceOptions<Product>>>().Value;

        // Assert
        await Assert.That(options.Index.Width).IsEqualTo(PageContainerWidth.Medium);
        await Assert.That(options.Create!.Width).IsEqualTo(PageContainerWidth.Small);
        await Assert.That(options.Edit!.Width).IsEqualTo(PageContainerWidth.ExtraLarge);
        await Assert.That(options.View!.Width).IsEqualTo(PageContainerWidth.Full);
        await Assert.That(options.Problems).IsEmpty();
    }

    [Test]
    public async Task Create_WhenPageWidthsAreUndefined_ResetsToDefaultAndReportsProblems()
    {
        // Arrange
        var invalidWidth = (PageContainerWidth)999;
        var services = new ServiceCollection();
        services
            .AddStellarAdmin()
            .AddResource<Product>()
            .UseDataSource<ProductDataSource>()
            .UseKey(product => product.Id)
            .Index(index => index.Width = invalidWidth)
            .AllowCreate(create => create.Width = invalidWidth)
            .AllowEdit(edit => edit.Width = invalidWidth)
            .AllowView(view =>
            {
                view.Width = invalidWidth;
                view.Fields(fields => fields.Add(product => product.Name));
            });
        using var provider = services.BuildServiceProvider();

        // Act
        var options = provider.GetRequiredService<IOptions<ResourceOptions<Product>>>().Value;

        // Assert
        await Assert.That(options.Index.Width).IsNull();
        await Assert.That(options.Create!.Width).IsNull();
        await Assert.That(options.Edit!.Width).IsNull();
        await Assert.That(options.View!.Width).IsNull();
        await Assert.That(options.Problems.Count).IsEqualTo(4);
        await Assert
            .That(
                options.Problems.All(problem =>
                    problem.Kind == ConfigurationProblemKind.InvalidValue
                )
            )
            .IsTrue();
    }

    public sealed class Product
    {
        public int Id { get; set; }

        public string Name { get; set; } = "";
    }

    private sealed class ProductDataSource
        : IResourceDataSource<Product>,
            IResourceCreateHandler<Product>,
            IResourceEditHandler<Product>
    {
        public Task<ResourceListResult<Product>> ListAsync(
            ResourceListRequest request,
            CancellationToken cancellationToken
        ) => Task.FromResult(new ResourceListResult<Product>([], 0));

        public Task<Product?> FindAsync(string id, CancellationToken cancellationToken) =>
            Task.FromResult<Product?>(null);

        public Task<ResourceOperationResult> CreateAsync(
            Product model,
            CancellationToken cancellationToken
        ) => Task.FromResult(ResourceOperationResult.Success());

        public Task<ResourceOperationResult> UpdateAsync(
            string id,
            Product model,
            CancellationToken cancellationToken
        ) => Task.FromResult(ResourceOperationResult.Success());
    }
}
