namespace StellarAdmin.Mcp;

/// <summary>
///     Stores staged MCP change requests for human review in the admin panel.
/// </summary>
public interface IMcpApprovalStore
{
    /// <summary>
    ///     Persists a newly staged change request.
    /// </summary>
    /// <param name="request">The change request to store.</param>
    /// <param name="cancellationToken">A token to observe while waiting for the task to complete.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task AddAsync(McpChangeRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    ///     Retrieves a change request by its identifier.
    /// </summary>
    /// <param name="id">The change request identifier.</param>
    /// <param name="cancellationToken">A token to observe while waiting for the task to complete.</param>
    /// <returns>The matching change request, or <see langword="null" /> if not found.</returns>
    Task<McpChangeRequest?> GetAsync(string id, CancellationToken cancellationToken = default);

    /// <summary>
    ///     Lists change requests, optionally filtered by effective status, ordered newest first.
    /// </summary>
    /// <param name="status">An optional status filter, or <see langword="null" /> to return all requests.</param>
    /// <param name="cancellationToken">A token to observe while waiting for the task to complete.</param>
    /// <returns>The matching change requests.</returns>
    Task<IReadOnlyList<McpChangeRequest>> ListAsync(
        McpApprovalStatus? status = null,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    ///     Updates an existing change request.
    /// </summary>
    /// <param name="request">The updated change request.</param>
    /// <param name="cancellationToken">A token to observe while waiting for the task to complete.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task UpdateAsync(McpChangeRequest request, CancellationToken cancellationToken = default);
}
