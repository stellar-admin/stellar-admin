using System.Linq.Expressions;
using System.Security.Claims;
using StellarAdmin.Resources;

namespace StellarAdmin.Mcp;

/// <summary>
///     Provides context when evaluating whether an MCP create requires human approval or formatting its summary.
/// </summary>
/// <typeparam name="TEntity">The type of the entity being created.</typeparam>
public sealed class McpCreateApprovalContext<TEntity>
    where TEntity : class
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="McpCreateApprovalContext{TEntity}" /> class.
    /// </summary>
    /// <param name="user">The authenticated user making the MCP request.</param>
    /// <param name="proposed">The proposed entity populated with the caller's values.</param>
    /// <param name="providedFields">The property paths supplied in the create payload.</param>
    /// <param name="reason">The reason supplied by the caller, if any.</param>
    public McpCreateApprovalContext(
        ClaimsPrincipal user,
        TEntity proposed,
        IReadOnlySet<string> providedFields,
        string? reason
    )
    {
        User = user;
        Proposed = proposed;
        ProvidedFields = providedFields;
        Reason = reason;
    }

    /// <summary>
    ///     Gets the proposed entity populated with the agent's values.
    /// </summary>
    public TEntity Proposed { get; }

    /// <summary>
    ///     Gets the property paths supplied in the create payload.
    /// </summary>
    public IReadOnlySet<string> ProvidedFields { get; }

    /// <summary>
    ///     Gets the reason supplied by the agent, if any.
    /// </summary>
    public string? Reason { get; }

    /// <summary>
    ///     Gets the authenticated user making the MCP request.
    /// </summary>
    public ClaimsPrincipal User { get; }

    /// <summary>
    ///     Returns <see langword="true" /> when the selected property was supplied in the create payload.
    /// </summary>
    /// <typeparam name="TValue">The type of the selected property.</typeparam>
    /// <param name="selector">A property selector expression.</param>
    /// <returns><see langword="true" /> if the field was supplied; otherwise <see langword="false" />.</returns>
    public bool IsFieldProvided<TValue>(Expression<Func<TEntity, TValue>> selector)
    {
        ArgumentNullException.ThrowIfNull(selector);
        var properties = ResourcePropertyPath.GetProperties(selector);
        return properties is not null
            && ProvidedFields.Contains(ResourcePropertyPath.GetName(properties));
    }
}

/// <summary>
///     Provides context when evaluating whether an MCP update requires human approval or formatting its summary.
/// </summary>
/// <typeparam name="TEntity">The type of the entity being updated.</typeparam>
public sealed class McpEditApprovalContext<TEntity>
    where TEntity : class
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="McpEditApprovalContext{TEntity}" /> class.
    /// </summary>
    /// <param name="user">The authenticated user making the MCP request.</param>
    /// <param name="original">A snapshot of the entity before the proposed patch was applied.</param>
    /// <param name="proposed">The entity with the proposed patch applied.</param>
    /// <param name="modifiedFields">The property paths supplied in the update patch.</param>
    /// <param name="reason">The reason supplied by the caller, if any.</param>
    public McpEditApprovalContext(
        ClaimsPrincipal user,
        TEntity original,
        TEntity proposed,
        IReadOnlySet<string> modifiedFields,
        string? reason
    )
    {
        User = user;
        Original = original;
        Proposed = proposed;
        ModifiedFields = modifiedFields;
        Reason = reason;
    }

    /// <summary>
    ///     Gets the property paths supplied in the update patch.
    /// </summary>
    public IReadOnlySet<string> ModifiedFields { get; }

    /// <summary>
    ///     Gets a snapshot of the entity before the proposed patch was applied.
    /// </summary>
    public TEntity Original { get; }

    /// <summary>
    ///     Gets the entity with the proposed patch applied.
    /// </summary>
    public TEntity Proposed { get; }

    /// <summary>
    ///     Gets the reason supplied by the agent, if any.
    /// </summary>
    public string? Reason { get; }

    /// <summary>
    ///     Gets the authenticated user making the MCP request.
    /// </summary>
    public ClaimsPrincipal User { get; }

    /// <summary>
    ///     Returns <see langword="true" /> when the selected property was included in the update patch.
    /// </summary>
    /// <typeparam name="TValue">The type of the selected property.</typeparam>
    /// <param name="selector">A property selector expression.</param>
    /// <returns><see langword="true" /> if the field was modified; otherwise <see langword="false" />.</returns>
    public bool IsFieldModified<TValue>(Expression<Func<TEntity, TValue>> selector)
    {
        ArgumentNullException.ThrowIfNull(selector);
        var properties = ResourcePropertyPath.GetProperties(selector);
        return properties is not null
            && ModifiedFields.Contains(ResourcePropertyPath.GetName(properties));
    }
}

/// <summary>
///     Provides context when evaluating whether an MCP delete requires human approval or formatting its summary.
/// </summary>
/// <typeparam name="TEntity">The type of the entity being deleted.</typeparam>
public sealed class McpDeleteApprovalContext<TEntity>
    where TEntity : class
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="McpDeleteApprovalContext{TEntity}" /> class.
    /// </summary>
    /// <param name="user">The authenticated user making the MCP request.</param>
    /// <param name="entity">The entity targeted for deletion.</param>
    /// <param name="reason">The reason supplied by the caller, if any.</param>
    public McpDeleteApprovalContext(ClaimsPrincipal user, TEntity entity, string? reason)
    {
        User = user;
        Entity = entity;
        Reason = reason;
    }

    /// <summary>
    ///     Gets the entity targeted for deletion.
    /// </summary>
    public TEntity Entity { get; }

    /// <summary>
    ///     Gets the reason supplied by the agent, if any.
    /// </summary>
    public string? Reason { get; }

    /// <summary>
    ///     Gets the authenticated user making the MCP request.
    /// </summary>
    public ClaimsPrincipal User { get; }
}
