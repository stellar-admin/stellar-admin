namespace StellarAdmin.Mcp.Areas.StellarAdmin.ViewModels;

internal sealed record ApprovalsIndexViewModel(
    string ActiveFilter,
    string? Search,
    int PendingCount,
    int TotalCount,
    IReadOnlyList<ApprovalListItemViewModel> Items
);

internal sealed record ApprovalListItemViewModel(
    string Id,
    string Resource,
    string ResourceSingularLabel,
    McpMutationOperation Operation,
    McpApprovalStatus EffectiveStatus,
    string Summary,
    string? RecordKey,
    string? RecordTitle,
    string? Reason,
    string? RequestedBy,
    string? ClientName,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ExpiresAt,
    int DiffCount
);

internal sealed record ApprovalReviewViewModel(
    McpChangeRequest Request,
    McpApprovalStatus EffectiveStatus,
    McpStaleCheckResult StaleCheck,
    string? ErrorMessage,
    IReadOnlyList<McpValidationError> ValidationErrors
);
