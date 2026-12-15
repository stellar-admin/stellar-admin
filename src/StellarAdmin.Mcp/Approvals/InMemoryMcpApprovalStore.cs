using System.Collections.Concurrent;

namespace StellarAdmin.Mcp;

/// <summary>
///     An in-memory <see cref="IMcpApprovalStore" /> suitable for development, testing, and single-instance deployments.
/// </summary>
public sealed class InMemoryMcpApprovalStore : IMcpApprovalStore
{
    private readonly ConcurrentDictionary<string, McpChangeRequest> _requests = new(
        StringComparer.OrdinalIgnoreCase
    );

    /// <inheritdoc />
    public Task AddAsync(McpChangeRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        _requests[request.Id] = request;
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<McpChangeRequest?> GetAsync(
        string id,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        _requests.TryGetValue(id, out var request);
        return Task.FromResult(request);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<McpChangeRequest>> ListAsync(
        McpApprovalStatus? status = null,
        CancellationToken cancellationToken = default
    )
    {
        var now = DateTimeOffset.UtcNow;
        IEnumerable<McpChangeRequest> query = _requests.Values;
        if (status is { } filter)
        {
            query = query.Where(request => request.GetEffectiveStatus(now) == filter);
        }

        IReadOnlyList<McpChangeRequest> result =
        [
            .. query.OrderByDescending(request => request.CreatedAt),
        ];
        return Task.FromResult(result);
    }

    /// <inheritdoc />
    public Task UpdateAsync(McpChangeRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        _requests[request.Id] = request;
        return Task.CompletedTask;
    }
}
