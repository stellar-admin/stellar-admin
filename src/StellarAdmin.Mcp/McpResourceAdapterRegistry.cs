using System.Collections.Frozen;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;

namespace StellarAdmin.Mcp;

internal interface IMcpResourceAdapterDescriptor
{
    string Slug { get; }

    IMcpResourceAdapter Resolve(IServiceProvider services);
}

internal interface IMcpOperationAuthorizer
{
    Task<bool> AuthorizeOperationAsync(
        McpMutationOperation operation,
        ClaimsPrincipal user,
        IAuthorizationService? authorizationService,
        CancellationToken cancellationToken
    );
}

internal sealed class ResourceMcpAdapterDescriptor<TResource>(
    ResourceMcpMetadata<TResource> metadata
) : IMcpResourceAdapterDescriptor
    where TResource : class
{
    public string Slug => metadata.Slug;

    public IMcpResourceAdapter Resolve(IServiceProvider services) =>
        services.GetRequiredService<ResourceMcpAdapter<TResource>>();
}

internal sealed class McpResourceAdapterRegistry
{
    private readonly FrozenDictionary<string, IMcpResourceAdapterDescriptor> _bySlug;

    public McpResourceAdapterRegistry(IEnumerable<IMcpResourceAdapterDescriptor> descriptors)
    {
        var map = new Dictionary<string, IMcpResourceAdapterDescriptor>(
            StringComparer.OrdinalIgnoreCase
        );
        foreach (var descriptor in descriptors)
        {
            map.TryAdd(descriptor.Slug, descriptor);
        }

        _bySlug = map.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);
    }

    public IMcpResourceAdapter? TryResolve(string slug, IServiceProvider services) =>
        _bySlug.TryGetValue(slug, out var descriptor) ? descriptor.Resolve(services) : null;
}
