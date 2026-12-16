using Microsoft.Extensions.DependencyInjection;
using StellarAdmin.Diagnostics;
using StellarAdmin.Resources.Options;

namespace StellarAdmin.Resources.Builders;

/// <summary>
///     Provides the members shared by the builders that configure a resource's scopes.
/// </summary>
/// <typeparam name="TResource">The type of the resource the index lists.</typeparam>
public abstract class ResourceScopesBuilderBase<TResource>
{
    private readonly Func<ResourceOptions<TResource>, ResourceScopesOptions?> _getScopes;
    private readonly IServiceCollection _services;

    /// <summary>
    ///     Sets the scope that applies when the request doesn't name a known scope.
    /// </summary>
    /// <value>
    ///     The identifier of the scope, or <see langword="null" /> to apply no scope. The default
    ///     is <see langword="null" />.
    /// </value>
    /// <remarks>
    ///     The identifier must match an added scope.
    /// </remarks>
    public string? DefaultScope
    {
        set
        {
            var source = ConfigurationSource.Capture();
            _services.Configure<ResourceOptions<TResource>>(options =>
            {
                var scopes = _getScopes(options)!;
                scopes.DefaultScope = value;
                scopes.DefaultScopeSource = source;
            });
        }
    }

    /// <summary>
    ///     Initializes a new instance of the <see cref="ResourceScopesBuilderBase{TResource}" />
    ///     class and enables scopes on the index.
    /// </summary>
    /// <param name="services">The services that hold the resource's options.</param>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="services" /> is <see langword="null" />.
    /// </exception>
    protected ResourceScopesBuilderBase(IServiceCollection services)
        : this(services, options => options.Index.Scopes, (options, scopes) => options.Index.Scopes = scopes) { }

    internal ResourceScopesBuilderBase(
        IServiceCollection services,
        Func<ResourceOptions<TResource>, ResourceScopesOptions?> getScopes,
        Action<ResourceOptions<TResource>, ResourceScopesOptions> setScopes
    )
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(getScopes);
        ArgumentNullException.ThrowIfNull(setScopes);

        _services = services;
        _getScopes = getScopes;
        _services.Configure<ResourceOptions<TResource>>(options => setScopes(options, new()));
    }

    /// <summary>
    ///     Adds a scope to the configured target.
    /// </summary>
    /// <param name="scope">The scope, which the data source reads.</param>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="scope" /> is <see langword="null" />.
    /// </exception>
    protected void AddScope(ResourceScopeOptions scope)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(scope.Id, nameof(scope));
        ArgumentNullException.ThrowIfNull(scope.Title, nameof(scope));

        scope.Source = ConfigurationSource.Capture();
        _services.Configure<ResourceOptions<TResource>>(options =>
            _getScopes(options)!.MutableItems.Add(scope)
        );
    }

    internal void AddScope(ResourceScopeOptions scope, Action<ResourceScopeBuilder>? configure)
    {
        AddScope(scope);
        if (configure is not null)
        {
            var actions = new List<Action<ResourceScopeOptions>>();
            configure(new(actions.Add));
            if (actions.Count > 0)
            {
                _services.Configure<ResourceOptions<TResource>>(_ =>
                {
                    foreach (var action in actions)
                    {
                        action(scope);
                    }
                });
            }
        }
    }
}
