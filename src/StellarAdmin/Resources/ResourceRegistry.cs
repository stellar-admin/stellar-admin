namespace StellarAdmin.Resources;

/// <summary>
///     Provides read-only metadata for the resources registered in the admin panel.
/// </summary>
public sealed class ResourceRegistry
{
    private readonly StellarAdminOptions _adminOptions;
    private readonly Dictionary<Type, ResourceDescriptor> _byType;

    /// <summary>
    ///     Gets the resources registered in the admin panel.
    /// </summary>
    public IReadOnlyList<ResourceDescriptor> Resources { get; }

    internal ResourceRegistry(
        IEnumerable<ResourceRegistration> registrations,
        StellarAdminOptions adminOptions
    )
    {
        _adminOptions = adminOptions;

        var descriptors = new List<ResourceDescriptor>();
        var byType = new Dictionary<Type, ResourceDescriptor>();
        foreach (var registration in registrations)
        {
            var descriptor = new ResourceDescriptor(registration, adminOptions);
            descriptors.Add(descriptor);
            byType.TryAdd(registration.ResourceType, descriptor);
        }

        Resources = descriptors;
        _byType = byType;
    }

    /// <summary>
    ///     Returns the descriptor for the specified resource type, or <see langword="null" /> when
    ///     it is not registered.
    /// </summary>
    /// <typeparam name="TResource">The type of the resource to find.</typeparam>
    /// <returns>
    ///     The resource descriptor, or <see langword="null" /> when no resource is registered for
    ///     <typeparamref name="TResource" />.
    /// </returns>
    public ResourceDescriptor? Find<TResource>() => Find(typeof(TResource));

    /// <summary>
    ///     Returns the descriptor for the specified resource type, or <see langword="null" /> when
    ///     it is not registered.
    /// </summary>
    /// <param name="resourceType">The type of the resource to find.</param>
    /// <returns>
    ///     The resource descriptor, or <see langword="null" /> when no resource is registered for
    ///     <paramref name="resourceType" />.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="resourceType" /> is <see langword="null" />.
    /// </exception>
    public ResourceDescriptor? Find(Type resourceType)
    {
        ArgumentNullException.ThrowIfNull(resourceType);

        return _byType.GetValueOrDefault(resourceType);
    }

    /// <summary>
    ///     Returns the authorization metadata that applies to the specified resource type,
    ///     including the admin panel's own authorization metadata.
    /// </summary>
    /// <typeparam name="TResource">The type of the resource.</typeparam>
    /// <param name="services">The service provider used to resolve the resource's options.</param>
    /// <returns>
    ///     The authorization metadata objects configured for the admin panel and resource.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="services" /> is <see langword="null" />.
    /// </exception>
    public IReadOnlyList<object> GetAuthorizationMetadata<TResource>(IServiceProvider services) =>
        GetAuthorizationMetadata(typeof(TResource), services);

    /// <summary>
    ///     Returns the authorization metadata that applies to the specified resource type,
    ///     including the admin panel's own authorization metadata.
    /// </summary>
    /// <param name="resourceType">The type of the resource.</param>
    /// <param name="services">The service provider used to resolve the resource's options.</param>
    /// <returns>
    ///     The authorization metadata objects configured for the admin panel and resource.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="resourceType" /> or <paramref name="services" /> is
    ///     <see langword="null" />.
    /// </exception>
    public IReadOnlyList<object> GetAuthorizationMetadata(
        Type resourceType,
        IServiceProvider services
    )
    {
        ArgumentNullException.ThrowIfNull(resourceType);
        ArgumentNullException.ThrowIfNull(services);

        return Find(resourceType) is { } descriptor
            ? descriptor.GetAuthorizationMetadata(services)
            : [.. _adminOptions.AuthorizationMetadata];
    }
}
