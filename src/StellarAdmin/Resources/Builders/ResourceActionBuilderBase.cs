using Microsoft.AspNetCore.Authorization;
using StellarAdmin.Infrastructure.Authorization;
using StellarAdmin.Resources.Options;

namespace StellarAdmin.Resources.Builders;

/// <summary>
///     Provides the configuration members shared by all custom action builders.
/// </summary>
/// <typeparam name="TBuilder">
///     The type of the derived builder, which fluent methods return.
/// </typeparam>
public abstract class ResourceActionBuilderBase<TBuilder>
    where TBuilder : ResourceActionBuilderBase<TBuilder>
{
    private readonly List<Action<ResourceActionOptions>> _configure = [];

    /// <summary>
    ///     Sets a value that indicates whether the action is styled as destructive.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> to style the action as destructive; otherwise,
    ///     <see langword="false" />. The default is <see langword="false" />.
    /// </value>
    public bool Destructive
    {
        set => Configure(options => options.Destructive = value);
    }

    /// <summary>
    ///     Sets how the action is displayed in tables and page headers.
    /// </summary>
    /// <value>
    ///     One of the <see cref="ResourceActionDisplay" /> values. The default is
    ///     <see cref="ResourceActionDisplay.Auto" />.
    /// </value>
    public ResourceActionDisplay Display
    {
        set => Configure(options => options.Display = value);
    }

    /// <summary>
    ///     Sets the icon name shown on the action trigger.
    /// </summary>
    /// <value>
    ///     The icon name, or <see langword="null" /> to show no icon. The default is
    ///     <see langword="null" />.
    /// </value>
    public string? Icon
    {
        set => Configure(options => options.Icon = value);
    }

    /// <summary>
    ///     Sets the display label of the action.
    /// </summary>
    /// <value>
    ///     The label. The default is the action's name split into words with sentence casing.
    /// </value>
    /// <exception cref="ArgumentNullException">
    ///     The value is <see langword="null" />.
    /// </exception>
    public string Label
    {
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            Configure(options => options.Label = value);
        }
    }

    internal ResourceActionBuilderBase() { }

    /// <summary>
    ///     Requires an authenticated user to see and execute the action.
    /// </summary>
    /// <returns>The builder, so that calls can be chained.</returns>
    public TBuilder RequireAuthorization() => RequireAuthorization(Array.Empty<IAuthorizeData>());

    /// <summary>
    ///     Requires the user to satisfy an authorization policy to see and execute the action.
    /// </summary>
    /// <param name="policy">The policy to satisfy.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="policy" /> is <see langword="null" />.
    /// </exception>
    public TBuilder RequireAuthorization(AuthorizationPolicy policy)
    {
        AddAuthorizationMetadata(AuthorizationMetadata.Create(policy));

        return (TBuilder)this;
    }

    /// <summary>
    ///     Requires the user to satisfy an authorization policy built by a delegate to see and
    ///     execute the action.
    /// </summary>
    /// <param name="configurePolicy">A delegate that builds the policy.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="configurePolicy" /> is <see langword="null" />.
    /// </exception>
    public TBuilder RequireAuthorization(Action<AuthorizationPolicyBuilder> configurePolicy)
    {
        AddAuthorizationMetadata(AuthorizationMetadata.Create(configurePolicy));

        return (TBuilder)this;
    }

    /// <summary>
    ///     Requires the user to satisfy the specified authorization data to see and execute the
    ///     action.
    /// </summary>
    /// <param name="authorizeData">
    ///     The authorization data to satisfy. Pass none to require only an authenticated user.
    /// </param>
    /// <returns>The builder, so that calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="authorizeData" /> is <see langword="null" />.
    /// </exception>
    public TBuilder RequireAuthorization(params IAuthorizeData[] authorizeData)
    {
        AddAuthorizationMetadata(AuthorizationMetadata.Create(authorizeData));

        return (TBuilder)this;
    }

    /// <summary>
    ///     Requires the user to satisfy the named authorization policies to see and execute the
    ///     action.
    /// </summary>
    /// <param name="policyNames">
    ///     The names of the policies to satisfy. Pass none to require only an authenticated user.
    /// </param>
    /// <returns>The builder, so that calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="policyNames" /> is <see langword="null" />.
    /// </exception>
    public TBuilder RequireAuthorization(params string[] policyNames)
    {
        AddAuthorizationMetadata(AuthorizationMetadata.Create(policyNames));

        return (TBuilder)this;
    }

    internal void ApplyTo(ResourceActionOptions options)
    {
        foreach (var configure in _configure)
        {
            configure(options);
        }
    }

    internal void Configure(Action<ResourceActionOptions> configure) => _configure.Add(configure);

    private void AddAuthorizationMetadata(object[] metadata) =>
        Configure(options => options.AuthorizationMetadata.AddRange(metadata));
}
