using System.Security.Claims;

namespace StellarAdmin.Resources;

/// <summary>
///     Provides context for executing or initializing a record action with form input.
/// </summary>
/// <typeparam name="TInput">The type of the action's input model.</typeparam>
public sealed class RecordActionContext<TInput>
{
    /// <summary>
    ///     Gets the action's input model.
    /// </summary>
    public required TInput Input { get; init; }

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
