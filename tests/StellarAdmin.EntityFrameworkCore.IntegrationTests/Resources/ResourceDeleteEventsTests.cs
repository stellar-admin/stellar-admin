using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StellarAdmin.EntityFrameworkCore.IntegrationTests.Fixtures;
using StellarAdmin.EntityFrameworkCore.IntegrationTests.Infrastructure;
using StellarAdmin.Testing;
using static StellarAdmin.Testing.FormTestHelpers;

namespace StellarAdmin.EntityFrameworkCore.IntegrationTests.Resources;

public class ResourceDeleteEventsTests
{
    [Test]
    public async Task OnDeleting_SavesAddedRecordsWithDelete_AndRunsOnDeleted()
    {
        // Arrange
        string? deletedName = null;
        await using var sut = await EfCoreTestHost.CreateAsync(resource =>
            resource.AllowDelete(delete =>
                delete.Events(events =>
                {
                    events.OnDeleting = (context, _) =>
                    {
                        context.Db.Add(new Category { Id = 99, Name = $"Deleted {context.Entity.Name}" });
                        return Task.CompletedTask;
                    };
                    events.OnDeleted = (context, _) =>
                    {
                        deletedName = context.Entity.Name;
                        return Task.CompletedTask;
                    };
                })
            )
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products");

        // Act
        using var response = await client.PostAsync(
            "/stellaradmin/products/delete/1",
            new FormUrlEncodedContent(values)
        );

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
        await Assert.That(deletedName).IsEqualTo("Zebra");
        using var scope = sut.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
        await Assert.That(await db.Set<Product>().FindAsync(1)).IsNull();
        var audit = await db.Set<Category>().SingleOrDefaultAsync(category => category.Id == 99);
        await Assert.That(audit).IsNotNull();
        await Assert.That(audit!.Name).IsEqualTo("Deleted Zebra");
    }

    [Test]
    public async Task OnDeleting_Fail_RollsBackChangesAndSkipsOnDeleted()
    {
        // Arrange
        var deletedRan = false;
        await using var sut = await EfCoreTestHost.CreateAsync(resource =>
            resource.AllowDelete(delete =>
                delete.Events(events =>
                {
                    events.OnDeleting = async (context, cancellationToken) =>
                    {
                        context.Db.Add(new Category { Id = 99, Name = "Should roll back" });
                        await context.Db.SaveChangesAsync(cancellationToken);
                        context.Fail("This product cannot be deleted.");
                    };
                    events.OnDeleted = (_, _) =>
                    {
                        deletedRan = true;
                        return Task.CompletedTask;
                    };
                })
            )
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products");

        // Act
        using var response = await client.PostAsync(
            "/stellaradmin/products/delete/1",
            new FormUrlEncodedContent(values)
        );
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(document.Body!.TextContent).Contains("This product cannot be deleted.");
        await Assert.That(deletedRan).IsFalse();
        using var scope = sut.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
        await Assert.That(await db.Set<Product>().FindAsync(1)).IsNotNull();
        await Assert.That(await db.Set<Category>().FindAsync(99)).IsNull();
    }

    [Test]
    public async Task OnDeleting_Handled_SoftDeletesWithoutRemovingRowAndRunsOnDeleted()
    {
        // Arrange
        var deletedRan = false;
        await using var sut = await EfCoreTestHost.CreateAsync(resource =>
        {
            resource.Events(events =>
                events.OnQuerying = (context, _) =>
                {
                    context.Query = context.Query.Where(product => !product.Hidden);
                    return Task.CompletedTask;
                }
            );
            resource.AllowDelete(delete =>
                delete.Events(events =>
                {
                    events.OnDeleting = async (context, cancellationToken) =>
                    {
                        context.Entity.Hidden = true;
                        context.Db.Add(
                            new Product
                            {
                                Number = 100,
                                Name = $"{context.Entity.Name} (tombstone)",
                                Price = context.Entity.Price,
                                CategoryId = context.Entity.CategoryId,
                                Hidden = true,
                            }
                        );
                        await context.Db.SaveChangesAsync(cancellationToken);
                        context.Handled();
                    };
                    events.OnDeleted = (_, _) =>
                    {
                        deletedRan = true;
                        return Task.CompletedTask;
                    };
                })
            );
        });
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products");

        // Act
        using var response = await client.PostAsync(
            "/stellaradmin/products/delete/1",
            new FormUrlEncodedContent(values)
        );

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
        await Assert.That(deletedRan).IsTrue();
        using var scope = sut.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
        var archived = await db
            .Set<Product>()
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(p => p.Number == 1);
        await Assert.That(archived).IsNotNull();
        await Assert.That(archived!.Hidden).IsTrue();
        var tombstone = await db
            .Set<Product>()
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(p => p.Number == 100);
        await Assert.That(tombstone).IsNotNull();
        await Assert.That(tombstone!.Name).IsEqualTo("Zebra (tombstone)");
    }

    [Test]
    public async Task UseEvents_ResolvesScopedEventsClassFromDi()
    {
        // Arrange
        var recorder = new DeleteRecorder();
        await using var sut = await EfCoreTestHost.CreateAsync(
            configure: resource =>
                resource.AllowDelete(delete => delete.UseEvents<RecordingDeleteEvents>()),
            configureServices: services => services.AddSingleton(recorder)
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products");

        // Act
        using var response = await client.PostAsync(
            "/stellaradmin/products/delete/1",
            new FormUrlEncodedContent(values)
        );

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
        await Assert.That(recorder.Events).IsEquivalentTo(["deleting:Zebra", "deleted:Zebra"]);
    }

    [Test]
    public async Task OnDeleted_ExceptionStillCompletesDelete()
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync(resource =>
            resource.AllowDelete(delete =>
                delete.Events(events =>
                    events.OnDeleted = (_, _) => throw new InvalidOperationException("Post-delete boom")
                )
            )
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products");

        // Act
        using var response = await client.PostAsync(
            "/stellaradmin/products/delete/1",
            new FormUrlEncodedContent(values)
        );

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
        using var scope = sut.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
        await Assert.That(await db.Set<Product>().FindAsync(1)).IsNull();
    }

    private sealed class DeleteRecorder
    {
        public List<string> Events { get; } = [];
    }

    private sealed class RecordingDeleteEvents(DeleteRecorder recorder)
        : EfCoreDeleteEvents<Product>
    {
        public override Task DeletingAsync(
            EfCoreDeletingContext<Product> context,
            CancellationToken cancellationToken
        )
        {
            recorder.Events.Add($"deleting:{context.Entity.Name}");
            return Task.CompletedTask;
        }

        public override Task DeletedAsync(
            EfCoreDeleteContext<Product> context,
            CancellationToken cancellationToken
        )
        {
            recorder.Events.Add($"deleted:{context.Entity.Name}");
            return Task.CompletedTask;
        }
    }
}
