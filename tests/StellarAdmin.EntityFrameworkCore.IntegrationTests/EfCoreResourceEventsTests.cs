using System.Data.Common;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using StellarAdmin.EntityFrameworkCore.IntegrationTests.Fixtures;
using StellarAdmin.EntityFrameworkCore.IntegrationTests.Infrastructure;
using StellarAdmin.Testing;
using static StellarAdmin.Testing.FormTestHelpers;

namespace StellarAdmin.EntityFrameworkCore.IntegrationTests;

public class EfCoreResourceEventsTests
{
    [Test]
    public async Task DefaultEvents_ReportsNoConfiguredHooks()
    {
        // Arrange
        var events = new EfCoreResourceEvents<Product>();

        // Act & Assert
        await Assert.That(events.HasQuerying).IsFalse();
        await Assert.That(events.HasCreating).IsFalse();
        await Assert.That(events.HasCreated).IsFalse();
        await Assert.That(events.HasUpdating).IsFalse();
        await Assert.That(events.HasUpdated).IsFalse();
        await Assert.That(events.HasDeleting).IsFalse();
        await Assert.That(events.HasDeleted).IsFalse();
    }

    [Test]
    public async Task OnQueryingOnly_ReportsOnlyQueryingHook()
    {
        // Arrange
        var events = new EfCoreResourceEvents<Product>
        {
            OnQuerying = (_, _) => Task.CompletedTask,
        };

        // Act & Assert
        await Assert.That(events.HasQuerying).IsTrue();
        await Assert.That(events.HasCreating).IsFalse();
        await Assert.That(events.HasCreated).IsFalse();
        await Assert.That(events.HasUpdating).IsFalse();
        await Assert.That(events.HasUpdated).IsFalse();
        await Assert.That(events.HasDeleting).IsFalse();
        await Assert.That(events.HasDeleted).IsFalse();
    }

    [Test]
    public async Task SubclassWithMethodOverrides_ReportsOnlyOverriddenHooks()
    {
        // Arrange
        var events = new QueryAndCreateOnlyEvents();

        // Act & Assert
        await Assert.That(events.HasQuerying).IsTrue();
        await Assert.That(events.HasCreating).IsTrue();
        await Assert.That(events.HasCreated).IsFalse();
        await Assert.That(events.HasUpdating).IsFalse();
        await Assert.That(events.HasUpdated).IsFalse();
        await Assert.That(events.HasDeleting).IsFalse();
        await Assert.That(events.HasDeleted).IsFalse();
    }

    [Test]
    public async Task SubclassSettingDelegateInConstructor_ReportsConfiguredHook()
    {
        // Arrange
        var events = new ConstructorConfiguredUpdatingEvents();

        // Act & Assert
        await Assert.That(events.HasQuerying).IsFalse();
        await Assert.That(events.HasCreating).IsFalse();
        await Assert.That(events.HasCreated).IsFalse();
        await Assert.That(events.HasUpdating).IsTrue();
        await Assert.That(events.HasUpdated).IsFalse();
        await Assert.That(events.HasDeleting).IsFalse();
        await Assert.That(events.HasDeleted).IsFalse();
    }

    [Test]
    public async Task OnQueryingOnly_SkipsExplicitTransactionsOnCreateEditAndDelete()
    {
        // Arrange
        var transactionCounter = new TransactionCountingInterceptor();
        var queryingCalls = 0;
        await using var sut = await EfCoreTestHost.CreateAsync(
            resource =>
            {
                resource.Events(events =>
                {
                    events.OnQuerying = (_, _) =>
                    {
                        queryingCalls++;
                        return Task.CompletedTask;
                    };
                });
                resource.AllowCreate(create => create.Fields(fields => fields.Add(p => p.Name)));
                resource.AllowEdit(edit => edit.Fields(fields => fields.Add(p => p.Name)));
                resource.AllowEdit(edit => edit.Fields(fields => fields.Add(p => p.Name)));
                resource.AllowDelete();
            },
            configureServices: services =>
                services.AddDbContext<CatalogDbContext>(
                    (sp, options) =>
                        options
                            .UseSqlite(sp.GetRequiredService<SqliteConnection>())
                            .AddInterceptors(transactionCounter)
                )
        );
        using var client = sut.CreateClient();
        transactionCounter.Reset();

        // Act
        var createValues = await PrepareForm(client, "/stellaradmin/products/create");
        createValues["Entity.Name"] = "Fast Path Product";
        using var createResponse = await client.PostAsync(
            "/stellaradmin/products/create",
            new FormUrlEncodedContent(createValues)
        );

        var editValues = await PrepareForm(client, "/stellaradmin/products/edit/1");
        editValues["Entity.Name"] = "Updated Fast Path";
        using var editResponse = await client.PostAsync(
            "/stellaradmin/products/edit/1",
            new FormUrlEncodedContent(editValues)
        );

        var deleteValues = await PrepareForm(client, "/stellaradmin/products/edit/2");
        using var deleteResponse = await client.PostAsync(
            "/stellaradmin/products/delete/2",
            new FormUrlEncodedContent(
                new Dictionary<string, string>
                {
                    ["__RequestVerificationToken"] = deleteValues["__RequestVerificationToken"],
                }
            )
        );

        // Assert
        await Assert.That((int)createResponse.StatusCode).IsEqualTo(302);
        await Assert.That((int)editResponse.StatusCode).IsEqualTo(302);
        await Assert.That((int)deleteResponse.StatusCode).IsEqualTo(302);
        await Assert.That(queryingCalls).IsGreaterThan(0);
        await Assert.That(transactionCounter.ExplicitTransactions).IsEqualTo(0);
    }

    [Test]
    public async Task OnDeletedOnly_RunsAfterDeleteWithoutExplicitTransaction()
    {
        // Arrange
        var transactionCounter = new TransactionCountingInterceptor();
        var deletedNames = new List<string>();
        await using var sut = await EfCoreTestHost.CreateAsync(
            resource =>
            {
                resource.Events(events =>
                {
                    events.OnDeleted = (context, _) =>
                    {
                        deletedNames.Add(context.Entity.Name);
                        return Task.CompletedTask;
                    };
                });
                resource.AllowEdit(edit => edit.Fields(fields => fields.Add(p => p.Name)));
                resource.AllowDelete();
            },
            configureServices: services =>
                services.AddDbContext<CatalogDbContext>(
                    (sp, options) =>
                        options
                            .UseSqlite(sp.GetRequiredService<SqliteConnection>())
                            .AddInterceptors(transactionCounter)
                )
        );
        using var client = sut.CreateClient();
        transactionCounter.Reset();

        // Act
        var deleteValues = await PrepareForm(client, "/stellaradmin/products/edit/2");
        using var deleteResponse = await client.PostAsync(
            "/stellaradmin/products/delete/2",
            new FormUrlEncodedContent(
                new Dictionary<string, string>
                {
                    ["__RequestVerificationToken"] = deleteValues["__RequestVerificationToken"],
                }
            )
        );

        // Assert
        await Assert.That((int)deleteResponse.StatusCode).IsEqualTo(302);
        await Assert.That(deletedNames.Count).IsEqualTo(1);
        await Assert.That(transactionCounter.ExplicitTransactions).IsEqualTo(0);
    }

    [Test]
    public async Task OnCreating_OpensExplicitTransactionOnCreate()
    {
        // Arrange
        var transactionCounter = new TransactionCountingInterceptor();
        var creatingCalls = 0;
        await using var sut = await EfCoreTestHost.CreateAsync(
            resource =>
            {
                resource.Events(events =>
                {
                    events.OnCreating = (_, _) =>
                    {
                        creatingCalls++;
                        return Task.CompletedTask;
                    };
                });
                resource.AllowCreate(create => create.Fields(fields => fields.Add(p => p.Name)));
            },
            configureServices: services =>
                services.AddDbContext<CatalogDbContext>(
                    (sp, options) =>
                        options
                            .UseSqlite(sp.GetRequiredService<SqliteConnection>())
                            .AddInterceptors(transactionCounter)
                )
        );
        using var client = sut.CreateClient();
        transactionCounter.Reset();

        // Act
        var createValues = await PrepareForm(client, "/stellaradmin/products/create");
        createValues["Entity.Name"] = "Transactional Product";
        using var createResponse = await client.PostAsync(
            "/stellaradmin/products/create",
            new FormUrlEncodedContent(createValues)
        );

        // Assert
        await Assert.That((int)createResponse.StatusCode).IsEqualTo(302);
        await Assert.That(creatingCalls).IsEqualTo(1);
        await Assert.That(transactionCounter.ExplicitTransactions).IsEqualTo(1);
    }

    private sealed class QueryAndCreateOnlyEvents : EfCoreResourceEvents<Product>
    {
        public override Task CreatingAsync(
            EfCoreSaveContext<Product> context,
            CancellationToken cancellationToken
        ) => Task.CompletedTask;

        public override Task QueryingAsync(
            EfCoreQueryContext<Product> context,
            CancellationToken cancellationToken
        ) => Task.CompletedTask;
    }

    private sealed class ConstructorConfiguredUpdatingEvents : EfCoreResourceEvents<Product>
    {
        public ConstructorConfiguredUpdatingEvents()
        {
            OnUpdating = (_, _) => Task.CompletedTask;
        }
    }

    private sealed class TransactionCountingInterceptor : DbTransactionInterceptor
    {
        public int ExplicitTransactions { get; private set; }

        public void Reset() => ExplicitTransactions = 0;

        public override ValueTask<InterceptionResult<DbTransaction>> TransactionStartingAsync(
            DbConnection connection,
            TransactionStartingEventData eventData,
            InterceptionResult<DbTransaction> result,
            CancellationToken cancellationToken = default
        )
        {
            ExplicitTransactions++;

            return base.TransactionStartingAsync(connection, eventData, result, cancellationToken);
        }
    }
}
