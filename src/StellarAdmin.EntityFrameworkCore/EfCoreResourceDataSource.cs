using System.Collections.Concurrent;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StellarAdmin.Resources;
using StellarAdmin.Resources.Editors;
using StellarAdmin.Resources.Options;

namespace StellarAdmin.EntityFrameworkCore;

internal sealed class EfCoreResourceDataSource<TEntity>(
    IServiceProvider services,
    EfCoreContexts contexts,
    IOptions<ResourceOptions<TEntity>> options,
    ResourceReferences references,
    EfCoreResourceTitles titles,
    IOptions<EfCoreResourceOptions<TEntity>> efCoreOptions,
    ILogger<EfCoreResourceDataSource<TEntity>> logger
) : IResourceCrudDataSource<TEntity>, IResourceSurfaceFinder<TEntity>
    where TEntity : class
{
    private const string InMemoryProviderName = "Microsoft.EntityFrameworkCore.InMemory";

    private static readonly Func<IQueryable<TEntity>, IQueryable<TEntity>>? AsSplitQueryDelegate =
        CreateAsSplitQuery();
    private static readonly Func<DatabaseFacade, bool>? IsRelationalDatabase = CreateIsRelational();
    private static readonly EfCoreFormEntity SelfForm = EfCoreFormEntity.Self(typeof(TEntity));
    private static readonly MethodInfo CreateParentMethod = typeof(EfCoreResourceDataSource<TEntity>)
        .GetMethod(nameof(CreateParent), BindingFlags.NonPublic | BindingFlags.Static)!;
    private static readonly ConditionalWeakTable<IEntityType, EntityTypeCache> EntityCaches = [];

    private readonly ResourceOptions<TEntity> _resourceOptions = options.Value;
    private DbContext? _db;

    // Found on first use, since an unavailable resource's data source is still created and may have no context
    private DbContext Db => _db ??= contexts.Get<TEntity>(services);

    public Task<ResourceOperationResult> CreateAsync(
        TEntity model,
        CancellationToken cancellationToken
    ) => CreateAsync(model, SelfForm, null, cancellationToken);

    public Task<ResourceOperationResult> DeleteAsync(
        string id,
        CancellationToken cancellationToken
    ) => DeleteAsync(id, null, cancellationToken);

    public Task<TEntity?> FindAsync(string id, CancellationToken cancellationToken) =>
        FindEntityByKeyAsync(
            id,
            cancellationToken,
            noTracking: true,
            includeScope: FindIncludeScope.Combined
        );

    public Task<TEntity?> FindForViewAsync(string id, CancellationToken cancellationToken) =>
        FindEntityByKeyAsync(
            id,
            cancellationToken,
            noTracking: true,
            includeScope: FindIncludeScope.View
        );

    public Task<TEntity?> FindForEditAsync(string id, CancellationToken cancellationToken) =>
        FindEntityByKeyAsync(
            id,
            cancellationToken,
            noTracking: true,
            includeScope: FindIncludeScope.Edit
        );

    public async Task<ResourceListResult<TEntity>> ListAsync(
        ResourceListRequest request,
        CancellationToken cancellationToken
    )
    {
        var query = await NarrowAsync(request, cancellationToken);
        if (request.Paging is not { } paging)
        {
            var items = await Arrange(query, request).ToListAsync(cancellationToken);

            return new(items, items.Count);
        }

        var skip = checked((paging.Page - 1) * paging.PageSize);
        ValidateArrangeRequest(request);

        var totalCount = await query.LongCountAsync(cancellationToken);
        if (totalCount == 0 || skip >= totalCount)
        {
            return new([], totalCount);
        }

        query = Arrange(query, request);

        return new(await query.ToListAsync(cancellationToken), totalCount);
    }

    public Task<ResourceOperationResult> UpdateAsync(
        string id,
        TEntity model,
        CancellationToken cancellationToken
    ) => UpdateAsync(id, model, SelfForm, null, cancellationToken);

    // Adds the entity the form's model holds, runs the create events around saving it, and returns its key
    internal async Task<ResourceOperationResult> CreateAsync<TModel>(
        TModel model,
        EfCoreFormEntity form,
        EfCoreCreateEvents<TEntity, TModel>? events,
        CancellationToken cancellationToken
    )
    {
        var resourceEvents = efCoreOptions.Value.Events.GetEvents(services);
        var entity = (TEntity)form.GetEntity(model!);
        var (context, failed) = await SaveAsync(
            _ =>
            {
                form.SetEntity(model!, entity);
                Db.Set<TEntity>().Add(entity);

                return Task.FromResult<EfCoreSaveContext<TEntity, TModel>?>(
                    new(Db, entity, model, services)
                );
            },
            form,
            ResourceValidationOperation.Create,
            _resourceOptions.Create?.ValidatorTypes ?? [],
            events is null ? null : events.CreatingAsync,
            resourceEvents is { HasCreating: true } ? resourceEvents.CreatingAsync : null,
            cancellationToken
        );
        if (failed is not null)
        {
            if (context?.Replacement is not null)
            {
                form.SetEntity(model!, entity);
            }

            return failed;
        }

        var savedEntity = context!.SavedEntity;
        var savedModel = GetSavedModel(context, form);
        if (resourceEvents is { HasCreated: true })
        {
            await RunSavedEventAsync(
                () =>
                    resourceEvents.CreatedAsync(
                        new(Db, savedEntity, services),
                        cancellationToken
                    ),
                "created",
                cancellationToken
            );
        }

        if (events is not null)
        {
            await RunSavedEventAsync(
                () =>
                    events.CreatedAsync(
                        new(Db, savedEntity, savedModel, services),
                        cancellationToken
                    ),
                "created",
                cancellationToken
            );
        }

        return _resourceOptions.KeySelector is { } key
            ? ResourceOperationResult.Success(key(savedEntity))
            : ResourceOperationResult.Success();
    }

    // Deletes the stored entity, running delete events inside a transaction when configured
    internal async Task<ResourceOperationResult> DeleteAsync(
        string id,
        EfCoreDeleteEvents<TEntity>? events,
        CancellationToken cancellationToken
    )
    {
        var resourceEvents = efCoreOptions.Value.Events.GetEvents(services);
        var hasResourceDeleting = resourceEvents is { HasDeleting: true };
        TEntity? deletedEntity;
        try
        {
            if (events is null && !hasResourceDeleting)
            {
                var entity = await FindEntityByKeyAsync(id, cancellationToken);
                if (entity is null)
                {
                    return ResourceOperationResult.NotFound();
                }

                Db.Set<TEntity>().Remove(entity);
                await Db.SaveChangesAsync(cancellationToken);

                deletedEntity = entity;
            }
            else
            {
                var (entityToDelete, failed) = await ExecuteInTransactionAsync<TEntity>(
                    async ct =>
                    {
                        var entity = await FindEntityByKeyAsync(id, ct);
                        if (entity is null)
                        {
                            return (null, ResourceOperationResult.NotFound());
                        }

                        var context = new EfCoreDeletingContext<TEntity>(Db, entity, services);
                        if (events is not null)
                        {
                            await events.DeletingAsync(context, ct);
                            if (context.Errors.Count > 0)
                            {
                                return (
                                    entity,
                                    ResourceOperationResult.ValidationFailed(context.Errors)
                                );
                            }
                        }

                        if (hasResourceDeleting && !context.IsHandled)
                        {
                            await resourceEvents!.DeletingAsync(context, ct);
                            if (context.Errors.Count > 0)
                            {
                                return (
                                    entity,
                                    ResourceOperationResult.ValidationFailed(context.Errors)
                                );
                            }
                        }

                        if (!context.IsHandled)
                        {
                            Db.Set<TEntity>().Remove(entity);
                            await Db.SaveChangesAsync(ct);
                        }

                        return (entity, null);
                    },
                    cancellationToken
                );

                if (failed is not null)
                {
                    return failed;
                }

                deletedEntity = entityToDelete!;
            }
        }
        catch (DbUpdateConcurrencyException)
        {
            Db.ChangeTracker.Clear();
            return await GetConcurrencyFailureResultAsync(id, cancellationToken);
        }
        // The database refused the delete, usually because other records still refer to this one
        catch (DbUpdateException exception)
        {
            Db.ChangeTracker.Clear();
            logger.LogWarning(
                exception,
                "The database refused to delete {Entity} {Key}.",
                typeof(TEntity).Name,
                id
            );

            return ResourceOperationResult.ValidationFailed(
                null,
                "This record couldn't be deleted. Other records may still refer to it."
            );
        }
        catch
        {
            Db.ChangeTracker.Clear();
            throw;
        }

        if (resourceEvents is { HasDeleted: true })
        {
            await RunSavedEventAsync(
                () => resourceEvents.DeletedAsync(new(Db, deletedEntity, services), cancellationToken),
                "deleted",
                cancellationToken
            );
        }

        if (events is not null)
        {
            await RunSavedEventAsync(
                () => events.DeletedAsync(new(Db, deletedEntity, services), cancellationToken),
                "deleted",
                cancellationToken
            );
        }

        return ResourceOperationResult.Success();
    }

    // The edit form's model for a stored entity, which isn't tracked, after the loaded event
    internal async Task<TModel?> FindAsync<TModel>(
        string id,
        EfCoreFormEntity form,
        EfCoreEditEvents<TEntity, TModel>? events,
        CancellationToken cancellationToken
    )
    {
        var entity = await FindForEditAsync(id, cancellationToken);
        if (entity is null)
        {
            return default;
        }

        var model = form.Property is null ? (TModel)(object)entity : CreateModel<TModel>();
        form.SetEntity(model!, entity);
        if (events is not null)
        {
            await events.LoadedAsync(new(Db, entity, model, services), cancellationToken);
        }

        return model;
    }

    // Runs the created event's delegate for a new form's model
    internal Task InitializeAsync<TModel>(
        TModel model,
        EfCoreFormEntity form,
        EfCoreCreateEvents<TEntity, TModel> events,
        CancellationToken cancellationToken
    ) =>
        events.InitializedAsync(
            new(Db, (TEntity)form.GetEntity(model!), model, services),
            cancellationToken
        );

    // The entities the resource's querying event, request's keys, scope and search leave, which every data layout of
    // the index starts from
    internal async Task<IQueryable<TEntity>> NarrowAsync(
        ResourceListRequest request,
        CancellationToken cancellationToken
    )
    {
        IQueryable<TEntity> query = Db.Set<TEntity>().AsNoTracking();
        query = await efCoreOptions.Value.QueryAsync(
            Db,
            services,
            query,
            EfCoreQueryKind.List,
            cancellationToken
        );
        if (request.Keys is { } keys)
        {
            query = query.Where(EfCoreResourceKey.CreatePredicate<TEntity>(Db, keys));
        }

        if (
            _resourceOptions.EffectiveIndexScopes?.Items.FirstOrDefault(scope =>
                scope.Id == request.Scope
            )
            is EfCoreResourceScopeOptions<TEntity> { Predicate: { } predicate }
        )
        {
            query = query.Where(predicate);
        }

        if (
            request.Search is { } term
            && _resourceOptions.EffectiveIndexSearch is EfCoreResourceSearchOptions<TEntity> search
        )
        {
            query = query.Where(search.Predicate(term));
        }

        return query;
    }

    // Copies the form's fields of the entity onto the stored one, and runs the update events around saving it. While
    // the events run, the model holds the stored entity; a failed save gives it back the submitted one, which the form
    // shows again
    internal async Task<ResourceOperationResult> UpdateAsync<TModel>(
        string id,
        TModel model,
        EfCoreFormEntity form,
        EfCoreEditEvents<TEntity, TModel>? events,
        CancellationToken cancellationToken
    )
    {
        var edit =
            _resourceOptions.Edit
            ?? throw new InvalidOperationException(
                "Edit is not configured for the EF entity model."
            );
        var resourceEvents = efCoreOptions.Value.Events.GetEvents(services);
        var submitted = (TEntity)form.GetEntity(model!);
        var entityType = Db.Model.FindEntityType(typeof(TEntity))!;
        var copyPlan = GetCopyPlan(entityType, edit, form);
        EfCoreSaveContext<TEntity, TModel>? context = null;
        ResourceOperationResult? failed;
        try
        {
            (context, failed) = await SaveAsync(
                async ct =>
                {
                    var entity = await FindEntityByKeyAsync(
                        id,
                        ct,
                        includePlan: copyPlan.ManyToManyIncludePlan
                    );
                    if (entity is null)
                    {
                        return null;
                    }

                    await CopyFieldsAsync(copyPlan, entity, submitted, ct);
                    form.SetEntity(model!, entity);

                    return new EfCoreSaveContext<TEntity, TModel>(Db, entity, model, services);
                },
                form,
                ResourceValidationOperation.Edit,
                edit.ValidatorTypes,
                events is null ? null : events.UpdatingAsync,
                resourceEvents is { HasUpdating: true } ? resourceEvents.UpdatingAsync : null,
                cancellationToken
            );
        }
        catch (DbUpdateConcurrencyException)
        {
            failed = await GetConcurrencyFailureResultAsync(id, cancellationToken);
        }

        if (failed is not null)
        {
            form.SetEntity(model!, submitted);

            return failed;
        }

        var savedEntity = context!.SavedEntity;
        var savedModel = GetSavedModel(context, form);
        if (resourceEvents is { HasUpdated: true })
        {
            await RunSavedEventAsync(
                () =>
                    resourceEvents.UpdatedAsync(
                        new(Db, savedEntity, services),
                        cancellationToken
                    ),
                "updated",
                cancellationToken
            );
        }

        if (events is not null)
        {
            await RunSavedEventAsync(
                () =>
                    events.UpdatedAsync(
                        new(Db, savedEntity, savedModel, services),
                        cancellationToken
                    ),
                "updated",
                cancellationToken
            );
        }

        return _resourceOptions.KeySelector is { } key
            ? ResourceOperationResult.Success(key(savedEntity))
            : ResourceOperationResult.Success();
    }

    // The request's includes, sort and page of the narrowed entities. The fields read through the references on their
    // paths, such as Category for p => p.Category.Name, and load the collections they show, such as Tags for
    // p => p.Tags. A field that computes its value loads what each path it reads needs, and one that shows related
    // records loads what their title reads, such as Category.Parent.
    private IQueryable<TEntity> Arrange(IQueryable<TEntity> query, ResourceListRequest request)
    {
        var entityType = Db.Model.FindEntityType(typeof(TEntity))!;
        var cache = GetEntityTypeCache(entityType);
        query = ApplyDisplayIncludes(query, entityType, cache, request.Fields);

        var key = cache.KeySortExpression;

        if (request.Sort is { } sort)
        {
            var selector =
                sort.Selector
                ?? throw new InvalidOperationException(
                    $"The list of {typeof(TEntity).Name} can't be sorted by `{sort.Field}` because the sort has no selector."
                );
            query = Order(
                query,
                CheckParameter(selector, nameof(request.Sort)),
                sort.Direction == ResourceSortDirection.Descending
                    ? nameof(Queryable.OrderByDescending)
                    : nameof(Queryable.OrderBy)
            );
            query = Order(query, key, nameof(Queryable.ThenBy));
        }
        else
        {
            query = Order(query, key, nameof(Queryable.OrderBy));
        }

        if (request.Paging is { } paging)
        {
            query = query.Skip(checked((paging.Page - 1) * paging.PageSize)).Take(paging.PageSize);
        }

        return query;
    }

    private static void ValidateArrangeRequest(ResourceListRequest request)
    {
        foreach (var field in request.Fields)
        {
            CheckParameter(field, nameof(request.Fields));
        }

        if (request.Sort is { } sort)
        {
            var selector =
                sort.Selector
                ?? throw new InvalidOperationException(
                    $"The list of {typeof(TEntity).Name} can't be sorted by `{sort.Field}` because the sort has no selector."
                );
            CheckParameter(selector, nameof(request.Sort));
        }
    }

    // A request's expression must read the entity, since only lists of entities reach the data source
    private static LambdaExpression CheckParameter(LambdaExpression expression, string paramName) =>
        expression.Parameters is [var parameter] && parameter.Type == typeof(TEntity)
            ? expression
            : throw new ArgumentException(
                $"The expression `{expression}` must take a single {typeof(TEntity).Name} parameter.",
                paramName
            );

    private static TModel CreateModel<TModel>() => Activator.CreateInstance<TModel>();

    private async Task CopyFieldsAsync(
        CopyPlan plan,
        TEntity target,
        TEntity source,
        CancellationToken cancellationToken
    )
    {
        foreach (var copy in plan.ScalarCopiers)
        {
            copy(target, source);
        }

        foreach (var binder in plan.ManyToManyBinders)
        {
            await binder.CopyAsync(Db, target, source, cancellationToken);
        }
    }

    private async Task<bool> ExistsByKeyAsync(string id, CancellationToken cancellationToken)
    {
        if (!EfCoreResourceKey.TryCreatePredicate<TEntity>(Db, id, out var predicate))
        {
            return false;
        }

        IQueryable<TEntity> query = Db.Set<TEntity>().AsNoTracking();
        query = await efCoreOptions.Value.QueryAsync(
            Db,
            services,
            query,
            EfCoreQueryKind.Read,
            cancellationToken
        );

        return await query.AnyAsync(predicate, cancellationToken);
    }

    private async Task<ResourceOperationResult> GetConcurrencyFailureResultAsync(
        string id,
        CancellationToken cancellationToken
    ) =>
        await ExistsByKeyAsync(id, cancellationToken)
            ? ResourceOperationResult.ValidationFailed(
                null,
                "This record changed while you were working. Reload it and try again."
            )
            : ResourceOperationResult.NotFound();

    private async Task<TEntity?> FindEntityByKeyAsync(
        string id,
        CancellationToken cancellationToken,
        bool noTracking = false,
        FindIncludeScope includeScope = FindIncludeScope.None,
        IncludePlan? includePlan = null
    )
    {
        if (!EfCoreResourceKey.TryCreatePredicate<TEntity>(Db, id, out var predicate))
        {
            return null;
        }

        var entityType = Db.Model.FindEntityType(typeof(TEntity))!;
        IQueryable<TEntity> query = Db.Set<TEntity>();
        if (noTracking)
        {
            query = query.AsNoTracking();
        }

        query = await efCoreOptions.Value.QueryAsync(
            Db,
            services,
            query,
            noTracking ? EfCoreQueryKind.Read : EfCoreQueryKind.Write,
            cancellationToken
        );

        // Lookup editors display the selected item from the reference loaded with the entity, with
        // the references its text reads through, many-to-many fields show the related entities' keys,
        // and display fields and record summaries read through the references on their paths and load
        // the collections they show, or those their computed values read, and what the title of related
        // records they show reads. View and edit pages load only the navigations their surface needs.
        var plan =
            includePlan
            ?? includeScope switch
            {
                FindIncludeScope.Combined => GetFindIncludePlans(entityType).Combined,
                FindIncludeScope.View => GetFindIncludePlans(entityType).View,
                FindIncludeScope.Edit => GetFindIncludePlans(entityType).Edit,
                _ => null,
            };
        if (plan is { Paths.Length: > 0 })
        {
            query = ApplyIncludePlan(query, plan);
        }

        return await query.SingleOrDefaultAsync(predicate, cancellationToken);
    }

    // An after-save event can't undo the save, so its exception is logged, and the form continues as saved
    private async Task RunSavedEventAsync(
        Func<Task> saved,
        string operation,
        CancellationToken cancellationToken
    )
    {
        try
        {
            await saved();
        }
        catch (Exception exception)
            when (exception is not OperationCanceledException
                || !cancellationToken.IsCancellationRequested
            )
        {
            logger.LogError(
                exception,
                "The {Operation} event of {Entity} failed after the record was saved.",
                operation,
                typeof(TEntity).Name
            );
        }
    }

    // Runs the saving event and validators, then saves unless the event saved the record itself. With an event, both
    // run in one transaction, through the context's execution strategy, so a failed event or validator rolls back what
    // the event saved. A failed save forgets the tracked changes, so nothing in them is saved later in the request
    private async Task<(
        EfCoreSaveContext<TEntity, TModel>? Context,
        ResourceOperationResult? Failed
    )> SaveAsync<TModel>(
        Func<CancellationToken, Task<EfCoreSaveContext<TEntity, TModel>?>> prepare,
        EfCoreFormEntity form,
        ResourceValidationOperation operation,
        IReadOnlyList<Type> formValidatorTypes,
        Func<EfCoreSaveContext<TEntity, TModel>, CancellationToken, Task>? formSaving,
        Func<EfCoreSaveContext<TEntity>, CancellationToken, Task>? resourceSaving,
        CancellationToken cancellationToken
    )
    {
        if (formSaving is null && resourceSaving is null)
        {
            try
            {
                var context = await prepare(cancellationToken);
                if (context is null)
                {
                    return (null, ResourceOperationResult.NotFound());
                }

                if (
                    await ValidateAsync(
                        context,
                        form,
                        operation,
                        formValidatorTypes,
                        cancellationToken
                    ) is
                    { Count: > 0 } errors
                )
                {
                    Db.ChangeTracker.Clear();

                    return (context, ResourceOperationResult.ValidationFailed(errors));
                }

                await Db.SaveChangesAsync(cancellationToken);

                return (context, null);
            }
            catch
            {
                Db.ChangeTracker.Clear();
                throw;
            }
        }

        try
        {
            return await ExecuteInTransactionAsync<EfCoreSaveContext<TEntity, TModel>>(
                async ct =>
                {
                    var context = await prepare(ct);
                    if (context is null)
                    {
                        return (null, ResourceOperationResult.NotFound());
                    }

                    if (formSaving is not null)
                    {
                        await formSaving(context, ct);
                        if (context.Errors.Count > 0)
                        {
                            return (
                                context,
                                ResourceOperationResult.ValidationFailed(context.Errors)
                            );
                        }
                    }

                    if (resourceSaving is not null && !context.IsHandled)
                    {
                        var resourceContext = new EfCoreSaveContext<TEntity>(
                            Db,
                            context.SavedEntity,
                            services
                        );
                        await resourceSaving(resourceContext, ct);
                        if (resourceContext.Replacement is { } replacement)
                        {
                            context.ReplaceWith(replacement);
                        }

                        if (resourceContext.Errors.Count > 0)
                        {
                            var errors = PrefixEntityErrors(
                                resourceContext.Errors,
                                form.Property?.Name
                            );
                            return (context, ResourceOperationResult.ValidationFailed(errors));
                        }

                        if (resourceContext.IsHandled)
                        {
                            context.Handled();
                        }
                    }

                    if (!context.IsHandled)
                    {
                        if (
                            await ValidateAsync(context, form, operation, formValidatorTypes, ct) is
                            { Count: > 0 } errors
                        )
                        {
                            return (context, ResourceOperationResult.ValidationFailed(errors));
                        }

                        await Db.SaveChangesAsync(ct);
                    }

                    return (context, null);
                },
                cancellationToken
            );
        }
        catch
        {
            Db.ChangeTracker.Clear();
            throw;
        }
    }

    private static IReadOnlyList<ResourceValidationError> PrefixEntityErrors(
        IReadOnlyList<ResourceValidationError> errors,
        string? entityPropertyName
    )
    {
        if (entityPropertyName is null)
        {
            return errors;
        }

        return errors
            .Select(error =>
                error.FieldName is { } fieldName
                    ? new ResourceValidationError($"{entityPropertyName}.{fieldName}", error.Message)
                    : error
            )
            .ToArray();
    }

    private Task<IReadOnlyList<ResourceValidationError>> ValidateAsync<TModel>(
        EfCoreSaveContext<TEntity, TModel> context,
        EfCoreFormEntity form,
        ResourceValidationOperation operation,
        IReadOnlyList<Type> formValidatorTypes,
        CancellationToken cancellationToken
    ) =>
        ResourceValidatorRunner.ValidateAsync<TEntity, TModel>(
            services,
            context.SavedEntity,
            GetSavedModel(context, form),
            operation,
            _resourceOptions.ValidatorTypes,
            formValidatorTypes,
            form.Property?.Name,
            cancellationToken
        );

    private static TModel GetSavedModel<TModel>(
        EfCoreSaveContext<TEntity, TModel> context,
        EfCoreFormEntity form
    )
    {
        if (context.Replacement is not { } replacement)
        {
            return context.Model;
        }

        if (form.Property is null)
        {
            return (TModel)(object)replacement;
        }

        form.SetEntity(context.Model!, replacement);

        return context.Model;
    }

    private static EntityTypeCache GetEntityTypeCache(IEntityType entityType) =>
        EntityCaches.GetValue(entityType, CreateEntityTypeCache);

    private static EntityTypeCache CreateEntityTypeCache(IEntityType entityType)
    {
        var parameter = Expression.Parameter(typeof(TEntity), "entity");
        var keyProperty = entityType.FindPrimaryKey()!.Properties.Single();
        var keySort = Expression.Lambda(Expression.Property(parameter, keyProperty.Name), parameter);

        return new(keySort);
    }

    private IQueryable<TEntity> ApplyDisplayIncludes(
        IQueryable<TEntity> query,
        IEntityType entityType,
        EntityTypeCache cache,
        IReadOnlyList<LambdaExpression> fields
    )
    {
        if (fields.Count == 0)
        {
            return query;
        }

        var titleIncludes = cache.DisplayIncludesByTitles.GetValue(
            titles,
            static _ => new ConditionalWeakTable<LambdaExpression, IncludePathEntry[]>()
        );

        HashSet<string>? seen = null;
        string? firstPath = null;
        var collectionIncludes = 0;

        foreach (var field in fields)
        {
            var checkedField = CheckParameter(field, nameof(ResourceListRequest.Fields));
            if (!titleIncludes.TryGetValue(checkedField, out var entries))
            {
                entries = ComputeDisplayIncludeEntries(entityType, checkedField);
                titleIncludes.AddOrUpdate(checkedField, entries);
            }

            foreach (var entry in entries)
            {
                if (firstPath is null)
                {
                    firstPath = entry.Path;
                }
                else if (seen is null)
                {
                    if (string.Equals(firstPath, entry.Path, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    seen = new HashSet<string>(StringComparer.Ordinal) { firstPath, entry.Path };
                }
                else if (!seen.Add(entry.Path))
                {
                    continue;
                }

                query = query.Include(entry.Path);
                if (entry.IsCollection)
                {
                    collectionIncludes++;
                }
            }
        }

        if (
            collectionIncludes > 1
            && AsSplitQueryDelegate is not null
            && IsRelationalDatabase?.Invoke(Db.Database) == true
        )
        {
            query = AsSplitQueryDelegate(query);
        }

        return query;
    }

    private IncludePathEntry[] ComputeDisplayIncludeEntries(
        IEntityType entityType,
        LambdaExpression expression
    ) =>
        FindDisplayIncludePaths(entityType, expression)
            .Distinct(StringComparer.Ordinal)
            .Select(path => new IncludePathEntry(
                path,
                ContainsCollectionNavigation(entityType, path)
            ))
            .ToArray();

    private FindIncludePlans GetFindIncludePlans(IEntityType entityType)
    {
        var cache = GetEntityTypeCache(entityType);
        if (cache.FindIncludePlans.TryGetValue(_resourceOptions, out var plans))
        {
            return plans;
        }

        plans = BuildFindIncludePlans(entityType);
        cache.FindIncludePlans.AddOrUpdate(_resourceOptions, plans);

        return plans;
    }

    private FindIncludePlans BuildFindIncludePlans(IEntityType entityType)
    {
        // A model that wraps the entity names its fields and reads its display fields through the entity's property
        var edit = _resourceOptions.Edit;
        var view = _resourceOptions.View;
        var editEntity = EfCoreResourceOptions<TEntity>.Find(edit, efCoreOptions.Value.EditEntity);
        var editFields = editEntity is null ? [] : edit!.Fields;
        var lookupIncludes = editFields.SelectMany(field =>
            (
                field.Editor is LookupSelectEditor lookupSelect
                    ? lookupSelect.Items
                        ?? (
                            lookupSelect.Resource is { } resource
                                ? references.GetItems(resource)
                                : null
                        )
                    : null
            )
                is IEfCoreLookupReference reference
            && editEntity!.FindEntityFieldName(field) is { } fieldName
                ? reference.FindIncludePaths(entityType, fieldName)
                : []
        );
        var editDisplayExpressions = (
            editEntity is null ? [] : edit!.DisplayFields.Concat(edit.Summary?.Fields ?? [])
        )
            .Select(field => editEntity!.FindEntityExpression(field.FieldExpression))
            .OfType<LambdaExpression>();
        var collections = editFields.Select(field =>
            (field.Binder as IManyToManyFieldBinder)?.NavigationName
        );
        var viewDisplayExpressions = (
            view?.ModelType == typeof(TEntity)
                ? view.Fields.Concat(view.Summary?.Fields ?? [])
                : []
        )
            .Select(field => field.FieldExpression)
            .OfType<LambdaExpression>();

        var viewPlan = CreateIncludePlan(
            entityType,
            viewDisplayExpressions.SelectMany(expression =>
                FindDisplayIncludePaths(entityType, expression)
            )
        );
        var editPlan = CreateIncludePlan(
            entityType,
            lookupIncludes
                .Concat(collections)
                .Concat(
                    editDisplayExpressions.SelectMany(expression =>
                        FindDisplayIncludePaths(entityType, expression)
                    )
                )
        );
        var combinedPlan =
            viewPlan.Paths.Length == 0 ? editPlan
            : editPlan.Paths.Length == 0 ? viewPlan
            : CreateIncludePlan(entityType, viewPlan.Paths.Concat(editPlan.Paths));

        return new(combinedPlan, viewPlan, editPlan);
    }

    private static IncludePlan CreateIncludePlan(
        IEntityType entityType,
        IEnumerable<string?> rawPaths
    )
    {
        var paths = rawPaths.OfType<string>().Distinct(StringComparer.Ordinal).ToArray();
        var collectionIncludes = 0;
        foreach (var path in paths)
        {
            if (ContainsCollectionNavigation(entityType, path))
            {
                collectionIncludes++;
            }
        }

        return new(paths, collectionIncludes > 1);
    }

    private IQueryable<TEntity> ApplyIncludePlan(IQueryable<TEntity> query, IncludePlan plan)
    {
        foreach (var path in plan.Paths)
        {
            query = query.Include(path);
        }

        if (
            plan.HasMultipleCollections
            && AsSplitQueryDelegate is not null
            && IsRelationalDatabase?.Invoke(Db.Database) == true
        )
        {
            query = AsSplitQueryDelegate(query);
        }

        return query;
    }

    private static CopyPlan GetCopyPlan(
        IEntityType entityType,
        ResourceEditOptions edit,
        EfCoreFormEntity form
    )
    {
        var cache = GetEntityTypeCache(entityType);
        var byFormProperty = cache.CopyPlans.GetValue(
            edit,
            static _ => new ConcurrentDictionary<string, CopyPlan>(StringComparer.Ordinal)
        );
        var formKey = form.Property?.Name ?? string.Empty;

        return byFormProperty.GetOrAdd(
            formKey,
            static (_, state) => BuildCopyPlan(state.entityType, state.edit, state.form),
            (entityType, edit, form)
        );
    }

    private static CopyPlan BuildCopyPlan(
        IEntityType entityType,
        ResourceEditOptions edit,
        EfCoreFormEntity form
    )
    {
        var scalarCopiers = new List<Action<TEntity, TEntity>>();
        var manyToManyBinders = new List<IManyToManyFieldBinder>();

        foreach (var field in edit.Fields)
        {
            if (form.FindEntityPath(field) is not { } properties)
            {
                continue;
            }

            if (field.Binder is IManyToManyFieldBinder binder)
            {
                manyToManyBinders.Add(binder);
                continue;
            }

            var path =
                properties.Count == 1
                    ? properties[0].Name
                    : string.Join('.', properties.Select(segment => segment.Name));
            var leafProperty = EfCoreFormFieldMetadata.FindProperty(entityType, path)!.PropertyInfo!;
            scalarCopiers.Add(CompileFieldCopier(properties, leafProperty, field.FieldName));
        }

        var manyToManyPaths = manyToManyBinders
            .Select(binder => binder.NavigationName)
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        return new(
            [.. scalarCopiers],
            [.. manyToManyBinders],
            manyToManyPaths.Length > 0 ? new(manyToManyPaths, manyToManyPaths.Length > 1) : null
        );
    }

    private static Action<TEntity, TEntity> CompileFieldCopier(
        IReadOnlyList<PropertyInfo> properties,
        PropertyInfo leafProperty,
        string fieldName
    )
    {
        var targetParam = Expression.Parameter(typeof(TEntity), "target");
        var sourceParam = Expression.Parameter(typeof(TEntity), "source");

        if (properties.Count == 1)
        {
            var assign = Expression.Assign(
                Expression.Property(targetParam, leafProperty),
                Expression.Property(sourceParam, leafProperty)
            );
            return Expression.Lambda<Action<TEntity, TEntity>>(assign, targetParam, sourceParam)
                .Compile();
        }

        var variables = new List<ParameterExpression>();
        var statements = new List<Expression>();
        var exitLabel = Expression.Label();

        Expression currentTarget = targetParam;
        Expression currentSource = sourceParam;

        for (var i = 0; i < properties.Count - 1; i++)
        {
            var segment = properties[i];
            var nextSource = Expression.Variable(segment.PropertyType, $"s{i}");
            var nextTarget = Expression.Variable(segment.PropertyType, $"t{i}");
            variables.Add(nextSource);
            variables.Add(nextTarget);

            statements.Add(
                Expression.Assign(nextSource, Expression.Property(currentSource, segment))
            );

            if (!segment.PropertyType.IsValueType)
            {
                statements.Add(
                    Expression.IfThen(
                        Expression.Equal(nextSource, Expression.Constant(null, segment.PropertyType)),
                        Expression.Return(exitLabel)
                    )
                );
            }

            statements.Add(
                Expression.Assign(nextTarget, Expression.Property(currentTarget, segment))
            );

            if (!segment.PropertyType.IsValueType)
            {
                var ctor = segment.PropertyType.GetConstructor(Type.EmptyTypes);
                Expression createParent =
                    ctor is not null
                        ? Expression.New(ctor)
                        : Expression.Convert(
                            Expression.Call(
                                CreateParentMethod,
                                Expression.Constant(segment.PropertyType),
                                Expression.Constant(fieldName)
                            ),
                            segment.PropertyType
                        );

                statements.Add(
                    Expression.IfThen(
                        Expression.Equal(nextTarget, Expression.Constant(null, segment.PropertyType)),
                        Expression.Block(
                            Expression.Assign(nextTarget, createParent),
                            Expression.Assign(
                                Expression.Property(currentTarget, segment),
                                nextTarget
                            )
                        )
                    )
                );
            }

            currentTarget = nextTarget;
            currentSource = nextSource;
        }

        statements.Add(
            Expression.Assign(
                Expression.Property(currentTarget, leafProperty),
                Expression.Property(currentSource, leafProperty)
            )
        );
        statements.Add(Expression.Label(exitLabel));

        var block = Expression.Block(variables, statements);
        return Expression.Lambda<Action<TEntity, TEntity>>(block, targetParam, sourceParam)
            .Compile();
    }

    private static object CreateParent(Type type, string fieldName) =>
        Activator.CreateInstance(type)
        ?? throw new InvalidOperationException(
            $"{fieldName} has a null parent value on the stored entity and `{type.Name}` couldn't be created."
        );

    private IEnumerable<string> FindDisplayIncludePaths(
        IEntityType entityType,
        LambdaExpression expression
    ) =>
        EfCorePropertyPaths
            .FindDisplayIncludePaths(entityType, expression)
            .Concat(
                EfCorePropertyPaths.FindTitleIncludePaths(
                    entityType,
                    expression,
                    titles.FindIncludePaths
                )
            );

    private static bool ContainsCollectionNavigation(IEntityType entityType, string path)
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

    private static Func<IQueryable<TEntity>, IQueryable<TEntity>>? CreateAsSplitQuery() =>
        Type.GetType(
                "Microsoft.EntityFrameworkCore.RelationalQueryableExtensions, Microsoft.EntityFrameworkCore.Relational"
            )
            ?.GetMethod("AsSplitQuery", BindingFlags.Public | BindingFlags.Static)
            ?.MakeGenericMethod(typeof(TEntity))
            .CreateDelegate<Func<IQueryable<TEntity>, IQueryable<TEntity>>>();

    private static Func<DatabaseFacade, bool>? CreateIsRelational() =>
        Type.GetType(
                "Microsoft.EntityFrameworkCore.RelationalDatabaseFacadeExtensions, Microsoft.EntityFrameworkCore.Relational"
            )
            ?.GetMethod("IsRelational", BindingFlags.Public | BindingFlags.Static)
            ?.CreateDelegate<Func<DatabaseFacade, bool>>();

    private async Task<(
        TState? State,
        ResourceOperationResult? Failed
    )> ExecuteInTransactionAsync<TState>(
        Func<CancellationToken, Task<(TState? State, ResourceOperationResult? Failed)>> operation,
        CancellationToken cancellationToken
    )
    {
        var attempt = 0;
        return await Db
            .Database.CreateExecutionStrategy()
            .ExecuteAsync<(TState? State, ResourceOperationResult? Failed)>(
                async ct =>
                {
                    if (attempt++ > 0)
                    {
                        Db.ChangeTracker.Clear();
                    }

                    // The in-memory provider has no transactions, and a transaction the app started includes the operation
                    await using var transaction =
                        Db.Database.CurrentTransaction is null
                        && Db.Database.ProviderName != InMemoryProviderName
                            ? await Db.Database.BeginTransactionAsync(ct)
                            : null;

                    var (state, failed) = await operation(ct);
                    if (failed is not null)
                    {
                        Db.ChangeTracker.Clear();

                        return (state, failed);
                    }

                    if (transaction is not null)
                    {
                        await transaction.CommitAsync(ct);
                    }

                    return (state, null);
                },
                cancellationToken
            );
    }

    private static IQueryable<TEntity> Order(
        IQueryable<TEntity> query,
        LambdaExpression selector,
        string method
    ) => EfCoreOrdering.Order(query, selector, method);

    private enum FindIncludeScope
    {
        None,
        Combined,
        View,
        Edit,
    }

    private readonly record struct IncludePathEntry(string Path, bool IsCollection);

    private sealed record IncludePlan(string[] Paths, bool HasMultipleCollections);

    private sealed record FindIncludePlans(
        IncludePlan Combined,
        IncludePlan View,
        IncludePlan Edit
    );

    private sealed record CopyPlan(
        Action<TEntity, TEntity>[] ScalarCopiers,
        IManyToManyFieldBinder[] ManyToManyBinders,
        IncludePlan? ManyToManyIncludePlan
    );

    private sealed class EntityTypeCache(LambdaExpression keySortExpression)
    {
        public LambdaExpression KeySortExpression { get; } = keySortExpression;

        public ConditionalWeakTable<
            EfCoreResourceTitles,
            ConditionalWeakTable<LambdaExpression, IncludePathEntry[]>
        > DisplayIncludesByTitles { get; } = [];

        public ConditionalWeakTable<
            ResourceOptions<TEntity>,
            FindIncludePlans
        > FindIncludePlans { get; } = [];

        public ConditionalWeakTable<
            ResourceEditOptions,
            ConcurrentDictionary<string, CopyPlan>
        > CopyPlans { get; } = [];
    }
}
