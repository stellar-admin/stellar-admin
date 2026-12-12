using System.Security.Claims;

namespace StellarAdmin.Resources;

/// <summary>
///     Provides context for executing a record action.
/// </summary>
public sealed class RecordActionContext
{
    /// <summary>
    ///     Gets the key of the target record.
    /// </summary>
    public required string Key { get; init; }

    /// <summary>
    ///     Gets the request's service provider.
    /// </summary>
    public required IServiceProvider Services { get; init; }

    /// <summary>
    ///     Gets the user executing the action.
    /// </summary>
    public required ClaimsPrincipal User { get; init; }
}
