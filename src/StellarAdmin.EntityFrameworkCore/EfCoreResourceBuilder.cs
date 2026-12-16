using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using StellarAdmin.Resources.Builders;
using StellarAdmin.Resources.Options;

namespace StellarAdmin.EntityFrameworkCore;

/// <summary>
///     Configures a resource that EF Core loads and saves.
/// </summary>
/// <typeparam name="TEntity">The type of the entity.</typeparam>
public sealed class EfCoreResourceBuilder<TEntity>
    : ResourceBuilderBase<TEntity, EfCoreResourceBuilder<TEntity>>
    where TEntity : class
{
    internal EfCoreResourceBuilder(IServiceCollection services)
        : base(services) { }

    /// <summary>
    ///     Enables the create page.
    /// </summary>
    /// <returns>A builder that configures the create page.</returns>
    public EfCoreResourceCreateBuilder<TEntity, TEntity> AllowCreate() =>
        new(
            Services,
            AllowCreate<TEntity, EfCoreCreateHandler<TEntity, TEntity>>(),
            EfCoreFormEntity.Self(typeof(TEntity))
        );

    /// <summary>
    ///     Enables and configures the create page.
    /// </summary>
    /// <param name="configure">A delegate that configures the create page.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="configure" /> is <see langword="null" />.
    /// </exception>
    public EfCoreResourceBuilder<TEntity> AllowCreate(
        Action<EfCoreResourceCreateBuilder<TEntity, TEntity>> configure
    )
    {
        ArgumentNullException.ThrowIfNull(configure);
        configure(AllowCreate());

        return this;
    }

    /// <summary>
    ///     Enables the create page with a model that wraps the entity with fields of its own.
    /// </summary>
    /// <typeparam name="TModel">The type of the model the create form binds to.</typeparam>
    /// <param name="entity">An expression that selects the model's property that holds the entity.</param>
    /// <returns>A builder that configures the create page.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="entity" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    ///     <paramref name="entity" /> doesn't select a property of the model with a public getter
    ///     and setter.
    /// </exception>
    /// <remarks>
    ///     The new model's property must hold an entity, from its initializer or <c>UseFactory</c>.
    ///     The entity's fields are saved as the record; the model's other fields reach the
    ///     events. A table's columns match the entity's fields without the property's name.
    /// </remarks>
    public EfCoreResourceCreateBuilder<TEntity, TModel> AllowCreate<TModel>(
        Expression<Func<TModel, TEntity>> entity
    )
    {
        ArgumentNullException.ThrowIfNull(entity);
        var form = EfCoreFormEntity.Wrapped(entity);

        return new(Services, AllowCreate<TModel, EfCoreCreateHandler<TEntity, TModel>>(), form);
    }

    /// <summary>
    ///     Enables and configures the create page with a model that wraps the entity with fields
    ///     of its own.
    /// </summary>
    /// <typeparam name="TModel">The type of the model the create form binds to.</typeparam>
    /// <param name="entity">An expression that selects the model's property that holds the entity.</param>
    /// <param name="configure">A delegate that configures the create page.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="entity" /> or <paramref name="configure" /> is
    ///     <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    ///     <paramref name="entity" /> doesn't select a property of the model with a public getter
    ///     and setter.
    /// </exception>
    /// <remarks>
    ///     The new model's property must hold an entity, from its initializer or <c>UseFactory</c>.
    ///     The entity's fields are saved as the record; the model's other fields reach the
    ///     events. A table's columns match the entity's fields without the property's name.
    /// </remarks>
    public EfCoreResourceBuilder<TEntity> AllowCreate<TModel>(
        Expression<Func<TModel, TEntity>> entity,
        Action<EfCoreResourceCreateBuilder<TEntity, TModel>> configure
    )
    {
        ArgumentNullException.ThrowIfNull(entity);
        ArgumentNullException.ThrowIfNull(configure);
        configure(AllowCreate(entity));

        return this;
    }

    /// <summary>
    ///     Enables deleting records.
    /// </summary>
    /// <returns>A builder that configures deletion.</returns>
    public EfCoreResourceDeleteBuilder<TEntity> AllowDelete() =>
        new(Services, AllowDelete<EfCoreDeleteHandler<TEntity>>());

    /// <summary>
    ///     Enables and configures deleting records.
    /// </summary>
    /// <param name="configure">A delegate that configures deletion.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="configure" /> is <see langword="null" />.
    /// </exception>
    public EfCoreResourceBuilder<TEntity> AllowDelete(
        Action<EfCoreResourceDeleteBuilder<TEntity>> configure
    )
    {
        ArgumentNullException.ThrowIfNull(configure);
        configure(AllowDelete());

        return this;
    }

    /// <summary>
    ///     Enables the edit page.
    /// </summary>
    /// <returns>A builder that configures the edit page.</returns>
    public EfCoreResourceEditBuilder<TEntity, TEntity> AllowEdit() =>
        new(
            Services,
            AllowEdit<TEntity, EfCoreEditHandler<TEntity, TEntity>>(),
            EfCoreFormEntity.Self(typeof(TEntity))
        );

    /// <summary>
    ///     Enables and configures the edit page.
    /// </summary>
    /// <param name="configure">A delegate that configures the edit page.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="configure" /> is <see langword="null" />.
    /// </exception>
    public EfCoreResourceBuilder<TEntity> AllowEdit(
        Action<EfCoreResourceEditBuilder<TEntity, TEntity>> configure
    )
    {
        ArgumentNullException.ThrowIfNull(configure);
        configure(AllowEdit());

        return this;
    }

    /// <summary>
    ///     Enables the edit page with a model that wraps the entity with fields of its own.
    /// </summary>
    /// <typeparam name="TModel">The type of the model the edit form binds to.</typeparam>
    /// <param name="entity">An expression that selects the model's property that holds the entity.</param>
    /// <returns>A builder that configures the edit page.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="entity" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    ///     <paramref name="entity" /> doesn't select a property of the model with a public getter
    ///     and setter.
    /// </exception>
    /// <remarks>
    ///     The model is created with its parameterless constructor and holds the stored entity.
    ///     The entity's fields are copied onto the stored entity when the form is saved; the
    ///     model's other fields reach the events. A table's columns match the entity's fields
    ///     without the property's name.
    /// </remarks>
    public EfCoreResourceEditBuilder<TEntity, TModel> AllowEdit<TModel>(
        Expression<Func<TModel, TEntity>> entity
    )
    {
        ArgumentNullException.ThrowIfNull(entity);
        if (!typeof(TModel).IsValueType && typeof(TModel).GetConstructor(Type.EmptyTypes) is null)
        {
            throw new InvalidOperationException(
                $"The edit model {typeof(TModel).Name} must have a public parameterless constructor."
            );
        }

        var form = EfCoreFormEntity.Wrapped(entity);

        return new(Services, AllowEdit<TModel, EfCoreEditHandler<TEntity, TModel>>(), form);
    }

    /// <summary>
    ///     Enables and configures the edit page with a model that wraps the entity with fields of
    ///     its own.
    /// </summary>
    /// <typeparam name="TModel">The type of the model the edit form binds to.</typeparam>
    /// <param name="entity">An expression that selects the model's property that holds the entity.</param>
    /// <param name="configure">A delegate that configures the edit page.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="entity" /> or <paramref name="configure" /> is
    ///     <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    ///     <paramref name="entity" /> doesn't select a property of the model with a public getter
    ///     and setter.
    /// </exception>
    /// <remarks>
    ///     The model is created with its parameterless constructor and holds the stored entity.
    ///     The entity's fields are copied onto the stored entity when the form is saved; the
    ///     model's other fields reach the events. A table's columns match the entity's fields
    ///     without the property's name.
    /// </remarks>
    public EfCoreResourceBuilder<TEntity> AllowEdit<TModel>(
        Expression<Func<TModel, TEntity>> entity,
        Action<EfCoreResourceEditBuilder<TEntity, TModel>> configure
    )
    {
        ArgumentNullException.ThrowIfNull(entity);
        ArgumentNullException.ThrowIfNull(configure);
        configure(AllowEdit(entity));

        return this;
    }

    /// <summary>
    ///     Enables scopes on the resource, shared across surfaces unless overridden.
    /// </summary>
    /// <returns>A builder that configures the scopes.</returns>
    public EfCoreResourceScopesBuilder<TEntity> EnableScopes() =>
        new(
            Services,
            options => options.Scopes,
            (options, scopes) => options.Scopes = scopes
        );

    /// <summary>
    ///     Enables and configures scopes on the resource, shared across surfaces unless overridden.
    /// </summary>
    /// <param name="configure">A delegate that configures the scopes.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="configure" /> is <see langword="null" />.
    /// </exception>
    public EfCoreResourceBuilder<TEntity> EnableScopes(
        Action<EfCoreResourceScopesBuilder<TEntity>> configure
    )
    {
        ArgumentNullException.ThrowIfNull(configure);
        configure(EnableScopes());

        return this;
    }

    /// <summary>
    ///     Enables searching on the resource, shared across surfaces unless overridden.
    /// </summary>
    /// <param name="predicate">
    ///     A delegate that returns the filter expression for a search term.
    /// </param>
    /// <returns>A builder that configures searching.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="predicate" /> is <see langword="null" />.
    /// </exception>
    public ResourceSearchBuilder EnableSearch(
        Func<string, Expression<Func<TEntity, bool>>> predicate
    )
    {
        ArgumentNullException.ThrowIfNull(predicate);
        Services.Configure<ResourceOptions<TEntity>>(options =>
            options.Search = new EfCoreResourceSearchOptions<TEntity> { Predicate = predicate }
        );

        return new(action =>
            Services.Configure<ResourceOptions<TEntity>>(options => action(options.Search!))
        );
    }

    /// <summary>
    ///     Enables and configures searching on the resource, shared across surfaces unless
    ///     overridden.
    /// </summary>
    /// <param name="predicate">
    ///     A delegate that returns the filter expression for a search term.
    /// </param>
    /// <param name="configure">A delegate that configures searching.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="predicate" /> or <paramref name="configure" /> is
    ///     <see langword="null" />.
    /// </exception>
    public EfCoreResourceBuilder<TEntity> EnableSearch(
        Func<string, Expression<Func<TEntity, bool>>> predicate,
        Action<ResourceSearchBuilder> configure
    )
    {
        ArgumentNullException.ThrowIfNull(configure);
        configure(EnableSearch(predicate));

        return this;
    }

    /// <summary>
    ///     Configures the events that run when the resource queries or saves its entities.
    /// </summary>
    /// <param name="configure">A delegate that sets the events' delegates.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="configure" /> is <see langword="null" />.
    /// </exception>
    /// <remarks>
    ///     An events class set with <see cref="UseEvents{TEvents}" /> replaces these delegates.
    /// </remarks>
    public EfCoreResourceBuilder<TEntity> Events(Action<EfCoreResourceEvents<TEntity>> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);

        Services.Configure<EfCoreResourceOptions<TEntity>>(options =>
            options.Events.Configure(configure)
        );

        return this;
    }

    /// <summary>
    ///     Configures the index page and adds its data layouts.
    /// </summary>
    /// <param name="configure">
    ///     A delegate that configures the page, such as its search and scopes, and adds the data
    ///     layouts that show its records.
    /// </param>
    /// <returns>The builder, so that calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="configure" /> is <see langword="null" />.
    /// </exception>
    /// <remarks>
    ///     The first data layout is the one the page shows by default. With two or more data
    ///     layouts, a switcher above the list switches between them. An index without data layouts
    ///     shows no records.
    /// </remarks>
    public EfCoreResourceBuilder<TEntity> Index(
        Action<EfCoreResourceIndexBuilder<TEntity>> configure
    )
    {
        ArgumentNullException.ThrowIfNull(configure);
        configure(new(Services));

        return this;
    }

    /// <summary>
    ///     Configures how the resource's records look, and which may be picked, when another record
    ///     refers to them, such as in a lookup.
    /// </summary>
    /// <param name="configure">A delegate that configures the records' look.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="configure" /> is <see langword="null" />.
    /// </exception>
    /// <remarks>
    ///     Each record is named by its title, which <c>UseTitle</c> sets.
    /// </remarks>
    public EfCoreResourceBuilder<TEntity> Reference(
        Action<EfCoreResourceReferenceBuilder<TEntity>> configure
    )
    {
        ArgumentNullException.ThrowIfNull(configure);
        configure(new(Services));

        return this;
    }

    /// <summary>
    ///     Loads and saves the resource's entities with a database context.
    /// </summary>
    /// <typeparam name="TContext">The type of the database context.</typeparam>
    /// <returns>The builder, so that calls can be chained.</returns>
    /// <remarks>
    ///     By default, the registered database context whose model maps the entity is used. Pick
    ///     one when several contexts map it.
    /// </remarks>
    public EfCoreResourceBuilder<TEntity> UseDbContext<TContext>()
        where TContext : DbContext
    {
        Services.Configure<EfCoreResourceOptions<TEntity>>(options =>
            options.ContextType = typeof(TContext)
        );

        return this;
    }

    /// <summary>
    ///     Runs the resource's events from a class that the request's services create.
    /// </summary>
    /// <typeparam name="TEvents">The type of the events class.</typeparam>
    /// <returns>The builder, so that calls can be chained.</returns>
    /// <remarks>
    ///     Registers <typeparamref name="TEvents" /> as a scoped service if it isn't registered
    ///     already, so its constructor can take services.
    /// </remarks>
    public EfCoreResourceBuilder<TEntity> UseEvents<TEvents>()
        where TEvents : EfCoreResourceEvents<TEntity>
    {
        Services.TryAddScoped<TEvents>();
        Services.Configure<EfCoreResourceOptions<TEntity>>(options =>
            options.Events.UseType<TEvents>()
        );

        return this;
    }
}
