namespace StellarAdmin.Mcp;

/// <summary>
///     Represents the review lifecycle status of a staged MCP change request.
/// </summary>
public enum McpApprovalStatus
{
    /// <summary>
    ///     Awaiting human review in the admin panel.
    /// </summary>
    Pending,

    /// <summary>
    ///     Approved by a human reviewer and applied to the underlying data store.
    /// </summary>
    Approved,

    /// <summary>
    ///     Declined by a human reviewer without modifying the underlying data store.
    /// </summary>
    Declined,

    /// <summary>
    ///     Cancelled before review.
    /// </summary>
    Cancelled,

    /// <summary>
    ///     Expired before a reviewer took action.
    /// </summary>
    Expired,
}

/// <summary>
///     Represents the kind of mutation proposed by an MCP change request.
/// </summary>
public enum McpMutationOperation
{
    /// <summary>
    ///     Creates a new record.
    /// </summary>
    Create,

    /// <summary>
    ///     Updates an existing record.
    /// </summary>
    Update,

    /// <summary>
    ///     Deletes an existing record.
    /// </summary>
    Delete,
}

/// <summary>
///     Represents a single field change proposed in a staged MCP change request.
/// </summary>
/// <param name="Field">The field path or name.</param>
/// <param name="Before">The formatted value before the change, or <see langword="null" /> for creates.</param>
/// <param name="After">The formatted value after the change, or <see langword="null" /> for deletes.</param>
/// <param name="Label">The human-friendly display label of the field, or <see langword="null" /> to fall back to <paramref name="Field" />.</param>
public sealed record McpFieldDiff(
    string Field,
    string? Before,
    string? After,
    string? Label = null
);

/// <summary>
///     Represents a staged MCP mutation awaiting or having completed human review.
/// </summary>
public sealed record McpChangeRequest
{
    /// <summary>
    ///     Gets the unique identifier of the change request.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    ///     Gets the resource slug (such as <c>"products"</c>).
    /// </summary>
    public required string Resource { get; init; }

    /// <summary>
    ///     Gets the singular display label of the resource.
    /// </summary>
    public required string ResourceSingularLabel { get; init; }

    /// <summary>
    ///     Gets the mutation operation being requested.
    /// </summary>
    public required McpMutationOperation Operation { get; init; }

    /// <summary>
    ///     Gets the target record key for updates and deletes, or <see langword="null" /> for creates.
    /// </summary>
    public string? RecordKey { get; init; }

    /// <summary>
    ///     Gets the target record title at the time the request was staged.
    /// </summary>
    public string? RecordTitle { get; init; }

    /// <summary>
    ///     Gets a human-readable summary of the proposed change.
    /// </summary>
    public required string Summary { get; init; }

    /// <summary>
    ///     Gets the reason supplied by the agent, if any.
    /// </summary>
    public string? Reason { get; init; }

    /// <summary>
    ///     Gets the identity of the caller that staged the request.
    /// </summary>
    public string? RequestedBy { get; init; }

    /// <summary>
    ///     Gets the name of the MCP client that staged the request, if known.
    /// </summary>
    public string? ClientName { get; init; }

    /// <summary>
    ///     Gets the serialized JSON payload to replay when the request is approved.
    /// </summary>
    public string? PayloadJson { get; init; }

    /// <summary>
    ///     Gets the proposed field-level differences for human review.
    /// </summary>
    public IReadOnlyList<McpFieldDiff> FieldDiffs { get; init; } = [];

    /// <summary>
    ///     Gets a snapshot of the target record's field values at stage time for stale-data detection.
    /// </summary>
    public IReadOnlyDictionary<string, string?> OriginalFieldSnapshot { get; init; } =
        new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    ///     Gets the current review status of the request.
    /// </summary>
    public McpApprovalStatus Status { get; init; } = McpApprovalStatus.Pending;

    /// <summary>
    ///     Gets when the request was created.
    /// </summary>
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>
    ///     Gets when the request expires if not reviewed, or <see langword="null" /> if it does not expire.
    /// </summary>
    public DateTimeOffset? ExpiresAt { get; init; }

    /// <summary>
    ///     Gets when a reviewer approved or declined the request.
    /// </summary>
    public DateTimeOffset? ReviewedAt { get; init; }

    /// <summary>
    ///     Gets the identity of the reviewer who approved or declined the request.
    /// </summary>
    public string? ReviewedBy { get; init; }

    /// <summary>
    ///     Gets the optional comment left by the reviewer.
    /// </summary>
    public string? ReviewComment { get; init; }

    /// <summary>
    ///     Gets the resulting record key after approval (including newly created or replacement keys).
    /// </summary>
    public string? AppliedRecordKey { get; init; }

    /// <summary>
    ///     Gets the effective status, treating pending requests past <see cref="ExpiresAt" /> as expired.
    /// </summary>
    /// <param name="now">The current UTC timestamp.</param>
    /// <returns>The effective <see cref="McpApprovalStatus" />.</returns>
    public McpApprovalStatus GetEffectiveStatus(DateTimeOffset now) =>
        Status == McpApprovalStatus.Pending && ExpiresAt is { } expiresAt && now >= expiresAt
            ? McpApprovalStatus.Expired
            : Status;
}
