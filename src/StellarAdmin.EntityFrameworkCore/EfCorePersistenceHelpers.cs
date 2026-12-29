using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.Logging;

namespace StellarAdmin.EntityFrameworkCore;

internal static class EfCorePersistenceHelpers
{
    private const string InMemoryProviderName = "Microsoft.EntityFrameworkCore.InMemory";

    private static readonly Func<DatabaseFacade, bool>? IsRelationalDatabase = CreateIsRelational();

    internal static Task<(TState? State, TError? Error)> ExecuteInTransactionAsync<TState, TError>(
        DbContext db,
        Func<CancellationToken, Task<(TState? State, TError? Error)>> operation,
        CancellationToken cancellationToken
    )
    {
        var attempt = 0;
        return db
            .Database.CreateExecutionStrategy()
            .ExecuteAsync<(TState? State, TError? Error)>(
                async ct =>
                {
                    if (attempt++ > 0)
                    {
                        db.ChangeTracker.Clear();
                    }

                    // The in-memory provider has no transactions, and a transaction the app started includes the operation
                    await using var transaction =
                        db.Database.CurrentTransaction is null
                        && db.Database.ProviderName != InMemoryProviderName
                            ? await db.Database.BeginTransactionAsync(ct)
                            : null;

                    var (state, error) = await operation(ct);
                    if (error is not null)
                    {
                        db.ChangeTracker.Clear();

                        return (state, error);
                    }

                    if (transaction is not null)
                    {
                        await transaction.CommitAsync(ct);
                    }

                    return (state, default);
                },
                cancellationToken
            );
    }

    internal static async Task RunPostSaveEventAsync<TEntity>(
        ILogger logger,
        Func<Task> action,
        string operation,
        string logMessageTemplate,
        CancellationToken cancellationToken
    )
    {
        try
        {
            await action();
        }
        catch (Exception exception)
            when (exception is not OperationCanceledException
                || !cancellationToken.IsCancellationRequested
            )
        {
            logger.LogError(exception, logMessageTemplate, operation, typeof(TEntity).Name);
        }
    }

    internal static IQueryable<TEntity> ApplySplitQueryIfRelational<TEntity>(
        IQueryable<TEntity> query,
        DatabaseFacade database
    )
        where TEntity : class
    {
        if (
            SplitQueryCache<TEntity>.Delegate is { } asSplitQuery
            && IsRelationalDatabase?.Invoke(database) == true
        )
        {
            return asSplitQuery(query);
        }

        return query;
    }

    internal static bool ContainsCollectionNavigation(IEntityType entityType, string path)
    {
        var current = entityType;
        foreach (var segment in path.Split('.'))
        {
            var navigation =
                (INavigationBase?)current.FindNavigation(segment)
                ?? current.FindSkipNavigation(segment);
            if (navigation is null)
            {
                return false;
            }

            if (navigation.IsCollection)
            {
                return true;
            }

            current = navigation.TargetEntityType;
        }

        return false;
    }

    private static Func<DatabaseFacade, bool>? CreateIsRelational() =>
        Type.GetType(
                "Microsoft.EntityFrameworkCore.RelationalDatabaseFacadeExtensions, Microsoft.EntityFrameworkCore.Relational"
            )
            ?.GetMethod("IsRelational", BindingFlags.Public | BindingFlags.Static)
            ?.CreateDelegate<Func<DatabaseFacade, bool>>();

    private static class SplitQueryCache<TEntity>
        where TEntity : class
    {
        internal static readonly Func<IQueryable<TEntity>, IQueryable<TEntity>>? Delegate =
            Type.GetType(
                    "Microsoft.EntityFrameworkCore.RelationalQueryableExtensions, Microsoft.EntityFrameworkCore.Relational"
                )
                ?.GetMethod("AsSplitQuery", BindingFlags.Public | BindingFlags.Static)
                ?.MakeGenericMethod(typeof(TEntity))
                .CreateDelegate<Func<IQueryable<TEntity>, IQueryable<TEntity>>>();
    }
}
