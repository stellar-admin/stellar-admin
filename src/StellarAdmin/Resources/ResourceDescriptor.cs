namespace StellarAdmin.Resources;

/// <summary>
///     Describes a resource registered in the admin panel.
/// </summary>
public sealed class ResourceDescriptor
{
    private readonly StellarAdminOptions _adminOptions;
    private readonly ResourceRegistration _registration;

    /// <summary>
    ///     Gets the resource's domain type.
    /// </summary>
    public Type ResourceType => _registration.ResourceType;

    /// <summary>
    ///     Gets the lowercase route segment that identifies the resource.
    /// </summary>
    public string Slug { get; }

    internal ResourceDescriptor(ResourceRegistration registration, StellarAdminOptions adminOptions)
    {
        _registration = registration;
        _adminOptions = adminOptions;
        Slug = registration.ControllerName.ToLowerInvariant();
    }

    /// <summary>
    ///     Returns the authorization metadata that applies to the resource, including the admin
    ///     panel's own authorization metadata.
    /// </summary>
    /// <param name="services">The service provider used to resolve the resource's options.</param>
    /// <returns>
    ///     The authorization metadata objects configured for the admin panel and resource.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="services" /> is <see langword="null" />.
    /// </exception>
    public IReadOnlyList<object> GetAuthorizationMetadata(IServiceProvider services)
    {
        ArgumentNullException.ThrowIfNull(services);

        var resourceMetadata = _registration.ResolveAuthorizationMetadata(services);
        if (_adminOptions.AuthorizationMetadata.Count == 0)
        {
            return resourceMetadata;
        }

        if (resourceMetadata.Count == 0)
        {
            return [.. _adminOptions.AuthorizationMetadata];
        }

        return [.. _adminOptions.AuthorizationMetadata, .. resourceMetadata];
    }
}
