using System.Linq.Expressions;
using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using StellarAdmin.Diagnostics;
using StellarAdmin.Resources.Options;

namespace StellarAdmin.Resources.Builders;

/// <summary>
///     Configures a resource.
/// </summary>
/// <typeparam name="TResource">The type of the resource.</typeparam>
public sealed class ResourceBuilder<TResource>
    : ResourceBuilderBase<TResource, ResourceBuilder<TResource>>
{
    internal ResourceBuilder(IServiceCollection services)
        : base(services) { }

    /// <summary>
    ///     Enables the create page.
    /// </summary>
    /// <returns>A builder that configures the create page.</returns>
    /// <remarks>
    ///     The resource's data source must implement
    ///     <see cref="IResourceCreateHandler{TResource}" />.
    /// </remarks>
    public ResourceCreateBuilder<TResource> AllowCreate()
    {
        var source = ConfigurationSource.Capture();
        Services.Configure<ResourceOptions<TResource>>(options =>
        {
            options.Create = new ResourceCreateOptions<TResource> { Source = source };
            options.CreateHandler = null;
        });

        return CreateBuilder<TResource>(source);
    }

    /// <summary>
    ///     Enables and configures the create page.
    /// </summary>
    /// <param name="configure">A delegate that configures the create page.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="configure" /> is <see langword="null" />.
    /// </exception>
    /// <remarks>
    ///     The resource's data source must implement
    ///     <see cref="IResourceCreateHandler{TResource}" />.
    /// </remarks>
    public ResourceBuilder<TResource> AllowCreate(
        Action<ResourceCreateBuilder<TResource>> configure
    )
    {
        ArgumentNullException.ThrowIfNull(configure);
        configure(AllowCreate());

        return this;
    }

    /// <summary>
    ///     Enables deleting records.
    /// </summary>
    /// <returns>A builder that configures deletion.</returns>
    /// <remarks>
    ///     The resource's data source must implement
    ///     <see cref="IResourceDeleteHandler{TResource}" />.
    /// </remarks>
    public ResourceDeleteBuilder<TResource> AllowDelete()
    {
        var source = ConfigurationSource.Capture();
        Services.Configure<ResourceOptions<TResource>>(options =>
        {
            options.Delete = new() { Source = source };
            options.DeleteHandler = null;
        });

        return new(Services);
    }

    /// <summary>
    ///     Enables and configures deleting records.
    /// </summary>
    /// <param name="configure">A delegate that configures deletion.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="configure" /> is <see langword="null" />.
    /// </exception>
    /// <remarks>
    ///     The resource's data source must implement
    ///     <see cref="IResourceDeleteHandler{TResource}" />.
    /// </remarks>
    public ResourceBuilder<TResource> AllowDelete(
        Action<ResourceDeleteBuilder<TResource>> configure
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
    /// <remarks>
    ///     The resource's data source must implement
    ///     <see cref="IResourceEditHandler{TResource}" />.
    /// </remarks>
    public ResourceEditBuilder<TResource> AllowEdit()
    {
        var source = ConfigurationSource.Capture();
        Services.Configure<ResourceOptions<TResource>>(options =>
        {
            options.Edit = new ResourceEditOptions<TResource> { Source = source };
            options.EditLoader = null;
            options.EditHandler = null;
        });

        return EditBuilder<TResource>(source);
    }

    /// <summary>
    ///     Enables and configures the edit page.
    /// </summary>
    /// <param name="configure">A delegate that configures the edit page.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="configure" /> is <see langword="null" />.
    /// </exception>
    /// <remarks>
    ///     The resource's data source must implement
    ///     <see cref="IResourceEditHandler{TResource}" />.
    /// </remarks>
    public ResourceBuilder<TResource> AllowEdit(Action<ResourceEditBuilder<TResource>> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);

        configure(AllowEdit());

        return this;
    }

    /// <summary>
    ///     Enables scopes on the resource, shared across surfaces unless overridden.
    /// </summary>
    /// <returns>A builder that configures the scopes.</returns>
    public ResourceScopesBuilder<TResource> EnableScopes() =>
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
    public ResourceBuilder<TResource> EnableScopes(
        Action<ResourceScopesBuilder<TResource>> configure
    )
    {
        ArgumentNullException.ThrowIfNull(configure);
        configure(EnableScopes());

        return this;
    }

    /// <summary>
    ///     Enables searching on the resource, shared across surfaces unless overridden.
    /// </summary>
    /// <returns>A builder that configures searching.</returns>
    public ResourceSearchBuilder EnableSearch()
    {
        Services.Configure<ResourceOptions<TResource>>(options => options.Search = new());

        return new(action =>
            Services.Configure<ResourceOptions<TResource>>(options => action(options.Search!))
        );
    }

    /// <summary>
    ///     Enables and configures searching on the resource, shared across surfaces unless
    ///     overridden.
    /// </summary>
    /// <param name="configure">A delegate that configures searching.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="configure" /> is <see langword="null" />.
    /// </exception>
    public ResourceBuilder<TResource> EnableSearch(Action<ResourceSearchBuilder> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        configure(EnableSearch());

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
    public ResourceBuilder<TResource> Index(Action<ResourceIndexBuilder<TResource>> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);

        configure(new(Services));

        return this;
    }

    /// <summary>
    ///     Configures how the resource's records look when another record refers to them, such as
    ///     in a lookup.
    /// </summary>
    /// <param name="configure">A delegate that configures the records' look.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="configure" /> is <see langword="null" />.
    /// </exception>
    /// <remarks>
    ///     Each record is named by its title, which <c>UseTitle</c> sets.
    /// </remarks>
    public ResourceBuilder<TResource> Reference(
        Action<ResourceReferenceBuilder<TResource>> configure
    )
    {
        ArgumentNullException.ThrowIfNull(configure);

        configure(new(Services));

        return this;
    }

    /// <summary>
    ///     Sets the data source that loads and saves the resource's records.
    /// </summary>
    /// <typeparam name="TDataSource">The type of the data source.</typeparam>
    /// <returns>The builder, so that calls can be chained.</returns>
    /// <remarks>
    ///     Registers <typeparamref name="TDataSource" /> as a scoped service if it isn't
    ///     registered already.
    /// </remarks>
    public ResourceBuilder<TResource> UseDataSource<TDataSource>()
        where TDataSource : class, IResourceDataSource<TResource>
    {
        Services.Configure<ResourceOptions<TResource>>(options =>
            options.DataSourceType = typeof(TDataSource)
        );
        Services.TryAddScoped<TDataSource>();
        Services.AddScoped<IResourceDataSource<TResource>>(services =>
            services.GetRequiredService<TDataSource>()
        );

        return this;
    }

    /// <summary>
    ///     Sets the property that identifies a record.
    /// </summary>
    /// <typeparam name="TKey">The type of the key property.</typeparam>
    /// <param name="key">An expression that selects the key property.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="key" /> is <see langword="null" />.
    /// </exception>
    /// <remarks>
    ///     The edit page, the view page and deletion need a key. An expression that doesn't select
    ///     a property of the resource with a public getter is a configuration problem, and the key
    ///     is left unchanged.
    /// </remarks>
    public ResourceBuilder<TResource> UseKey<TKey>(Expression<Func<TResource, TKey>> key)
    {
        ArgumentNullException.ThrowIfNull(key);
        if (
            key.Body is not MemberExpression { Member: PropertyInfo property } member
            || member.Expression != key.Parameters[0]
            || property.GetMethod?.IsPublic != true
        )
        {
            var source = ConfigurationSource.Capture();
            Services.Configure<ResourceOptions<TResource>>(options =>
                options.Report(
                    ConfigurationProblemKind.InvalidSelector,
                    $"The resource's key isn't `{key}` because it isn't a direct property with a public getter. The key is left unchanged.",
                    "Pass `UseKey` a direct property of the resource with a public getter.",
                    source
                )
            );

            return this;
        }

        Services.Configure<ResourceOptions<TResource>>(options => options.UseKey(property));

        return this;
    }
}
