using System.Security.Claims;

namespace StellarAdmin.Resources;

/// <summary>
///     Provides context for executing a resource-level action.
/// </summary>
public sealed class ResourceActionContext
{
    /// <summary>
    ///     Gets the request's service provider.
    /// </summary>
    public required IServiceProvider Services { get; init; }

    /// <summary>
    ///     Gets the user executing the action.
    /// </summary>
    public required ClaimsPrincipal User { get; init; }
}
