using System.Collections.Concurrent;
using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StellarAdmin.EntityFrameworkCore.IntegrationTests.Fixtures;
using StellarAdmin.EntityFrameworkCore.IntegrationTests.Infrastructure;
using StellarAdmin.Resources;
using TUnit.Assertions.Enums;

namespace StellarAdmin.EntityFrameworkCore.IntegrationTests.Resources;

public class ResourceDataSourceTests
{
    [Test]
    public async Task List_WithFieldOfAnotherType_Throws()
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync();
        using var scope = sut.Services.CreateScope();
        var dataSource = scope.ServiceProvider.GetRequiredService<IResourceDataSource<Product>>();
        Expression<Func<Category, string>> name = category => category.Name;

        // Act
        var act = () => dataSource.ListAsync(new() { Fields = [name] }, CancellationToken.None);

        // Assert
        await Assert.That(act).Throws<ArgumentException>();
    }

    [Test]
    public async Task List_WithFields_IncludesTheNavigationsTheyRead()
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync();
        using var scope = sut.Services.CreateScope();
        var dataSource = scope.ServiceProvider.GetRequiredService<IResourceDataSource<Product>>();
        Expression<Func<Product, string?>> category = product => product.Category!.Name;

        // Act
        var result = await dataSource.ListAsync(
            new() { Fields = [category] },
            CancellationToken.None
        );

        // Assert
        await Assert
            .That(result.Items.Select(product => product.Category?.Name))
            .IsEquivalentTo(["Office", "Technology", "Technology", "Beverage"]);
    }

    [Test]
    public async Task List_WithoutFields_IncludesNothing()
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync(resource =>
            resource.Index(index =>
                index.AddTable(
                    "table",
                    table => table.Columns(columns => columns.Add(product => product.Category))
                )
            )
        );
        using var scope = sut.Services.CreateScope();
        var dataSource = scope.ServiceProvider.GetRequiredService<IResourceDataSource<Product>>();

        // Act
        var result = await dataSource.ListAsync(new(), CancellationToken.None);

        // Assert
        await Assert.That(result.Items.Count).IsEqualTo(4);
        await Assert.That(result.Items.All(product => product.Category is null)).IsTrue();
    }

    [Test]
    public async Task List_WithSortSelector_OrdersByItThenByKey()
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync();
        using var scope = sut.Services.CreateScope();
        var dataSource = scope.ServiceProvider.GetRequiredService<IResourceDataSource<Product>>();
        Expression<Func<Product, string>> name = product => product.Name;

        // Act
        var result = await dataSource.ListAsync(
            new()
            {
                Sort = new("NotAColumn", ResourceSortDirection.Descending) { Selector = name },
            },
            CancellationToken.None
        );

        // Assert
        await Assert
            .That(result.Items.Select(product => product.Number))
            .IsEquivalentTo([1, 4, 2, 3], CollectionOrdering.Matching);
    }

    [Test]
    public async Task List_WithSortWithoutSelector_Throws()
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync();
        using var scope = sut.Services.CreateScope();
        var dataSource = scope.ServiceProvider.GetRequiredService<IResourceDataSource<Product>>();

        // Act
        var act = () =>
            dataSource.ListAsync(
                new() { Sort = new(nameof(Product.Name), ResourceSortDirection.Ascending) },
                CancellationToken.None
            );

        // Assert
        await Assert.That(act).Throws<InvalidOperationException>();
    }

    [Test]
    public async Task List_WithoutPaging_SkipsCountQuery()
    {
        // Arrange
        var commands = new ConcurrentQueue<string>();
        await using var sut = await EfCoreTestHost.CreateAsync(commands: commands);
        commands.Clear();
        using var scope = sut.Services.CreateScope();
        var dataSource = scope.ServiceProvider.GetRequiredService<IResourceDataSource<Product>>();

        // Act
        var result = await dataSource.ListAsync(new(), CancellationToken.None);

        // Assert
        await Assert.That(result.Items.Count).IsEqualTo(4);
        await Assert.That(result.TotalCount).IsEqualTo(4);
        await Assert.That(commands.Count).IsEqualTo(1);
        await Assert.That(commands.Single()).DoesNotContain("COUNT");
    }

    [Test]
    public async Task List_WithPagingAndNoMatches_SkipsRowQuery()
    {
        // Arrange
        var commands = new ConcurrentQueue<string>();
        await using var sut = await EfCoreTestHost.CreateAsync(commands: commands);
        commands.Clear();
        using var scope = sut.Services.CreateScope();
        var dataSource = scope.ServiceProvider.GetRequiredService<IResourceDataSource<Product>>();

        // Act
        var result = await dataSource.ListAsync(
            new() { Keys = ["999999"], Paging = new(1, 10) },
            CancellationToken.None
        );

        // Assert
        await Assert.That(result.Items.Count).IsEqualTo(0);
        await Assert.That(result.TotalCount).IsEqualTo(0);
        await Assert.That(commands.Count).IsEqualTo(1);
        await Assert.That(commands.Single()).Contains("COUNT");
    }

    [Test]
    public async Task List_WithPagingPastLastPage_SkipsRowQuery()
    {
        // Arrange
        var commands = new ConcurrentQueue<string>();
        await using var sut = await EfCoreTestHost.CreateAsync(commands: commands);
        commands.Clear();
        using var scope = sut.Services.CreateScope();
        var dataSource = scope.ServiceProvider.GetRequiredService<IResourceDataSource<Product>>();

        // Act
        var result = await dataSource.ListAsync(
            new() { Paging = new(3, 2) },
            CancellationToken.None
        );

        // Assert
        await Assert.That(result.Items.Count).IsEqualTo(0);
        await Assert.That(result.TotalCount).IsEqualTo(4);
        await Assert.That(commands.Count).IsEqualTo(1);
        await Assert.That(commands.Single()).Contains("COUNT");
    }

    [Test]
    public async Task List_WithPagingAndMatches_RunsCountAndPageQueries()
    {
        // Arrange
        var commands = new ConcurrentQueue<string>();
        await using var sut = await EfCoreTestHost.CreateAsync(commands: commands);
        commands.Clear();
        using var scope = sut.Services.CreateScope();
        var dataSource = scope.ServiceProvider.GetRequiredService<IResourceDataSource<Product>>();

        // Act
        var result = await dataSource.ListAsync(
            new() { Paging = new(2, 2) },
            CancellationToken.None
        );

        // Assert
        await Assert.That(result.Items.Count).IsEqualTo(2);
        await Assert.That(result.TotalCount).IsEqualTo(4);
        await Assert.That(commands.Count).IsEqualTo(2);
    }

    [Test]
    public async Task List_WithPagingAndInvalidFieldOnEmptyResult_StillThrows()
    {
        // Arrange
        var commands = new ConcurrentQueue<string>();
        await using var sut = await EfCoreTestHost.CreateAsync(commands: commands);
        commands.Clear();
        using var scope = sut.Services.CreateScope();
        var dataSource = scope.ServiceProvider.GetRequiredService<IResourceDataSource<Product>>();
        Expression<Func<Category, string>> name = category => category.Name;

        // Act
        var act = () =>
            dataSource.ListAsync(
                new()
                {
                    Keys = ["999999"],
                    Paging = new(1, 10),
                    Fields = [name],
                },
                CancellationToken.None
            );

        // Assert
        await Assert.That(act).Throws<ArgumentException>();
        await Assert.That(commands.Count).IsEqualTo(0);
    }

    [Test]
    public async Task Update_OnConcurrencyConflict_ChecksExistenceWithExistsQuery()
    {
        // Arrange
        var commands = new ConcurrentQueue<string>();
        await using var sut = await EfCoreTestHost.CreateAsync(
            resource =>
                resource
                    .AllowEdit(edit => edit.Fields(fields => fields.Add(product => product.Name)))
                    .Events(events =>
                        events.OnUpdating = async (context, ct) =>
                        {
                            await context.Db.Set<Product>()
                                .Where(p => p.Number == context.Entity.Number)
                                .ExecuteUpdateAsync(
                                    setters =>
                                        setters.SetProperty(p => p.Version, p => p.Version + 1),
                                    ct
                                );
                        }
                    ),
            commands: commands
        );
        commands.Clear();
        using var scope = sut.Services.CreateScope();
        var dataSource = (IResourceCrudDataSource<Product>)
            scope.ServiceProvider.GetRequiredService<IResourceDataSource<Product>>();

        // Act
        var result = await dataSource.UpdateAsync(
            "1",
            new() { Name = "Updated", Price = 10 },
            CancellationToken.None
        );

        // Assert
        await Assert.That(result.IsNotFound).IsFalse();
        await Assert.That(result.Errors.Count).IsEqualTo(1);
        await Assert.That(commands.Last()).Contains("EXISTS");
    }

    [Test]
    public async Task Update_OnConcurrencyConflictWhenRecordDeleted_ReturnsNotFound()
    {
        // Arrange
        var commands = new ConcurrentQueue<string>();
        await using var sut = await EfCoreTestHost.CreateAsync(
            resource =>
                resource.AllowEdit(edit => edit.Fields(fields => fields.Add(product => product.Name))),
            commands: commands,
            configureServices: services =>
                services.AddScoped<IResourceValidator<Product>, DeletingProductValidator>()
        );
        commands.Clear();
        using var scope = sut.Services.CreateScope();
        var dataSource = (IResourceCrudDataSource<Product>)
            scope.ServiceProvider.GetRequiredService<IResourceDataSource<Product>>();

        // Act
        var result = await dataSource.UpdateAsync(
            "1",
            new() { Name = "Updated", Price = 10 },
            CancellationToken.None
        );

        // Assert
        await Assert.That(result.IsNotFound).IsTrue();
        await Assert.That(commands.Last()).Contains("EXISTS");
    }

    private sealed class DeletingProductValidator(CatalogDbContext db) : IResourceValidator<Product>
    {
        public Task ValidateAsync(
            ResourceValidationContext<Product> context,
            CancellationToken cancellationToken = default
        ) =>
            db.Set<Product>()
                .Where(p => p.Number == context.Resource.Number)
                .ExecuteDeleteAsync(cancellationToken);
    }
}
