using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Authorization;

namespace StellarAdmin.Mcp;

internal interface IMcpResourceAdapter
{
    string Slug { get; }

    string SingularLabel { get; }

    string PluralLabel { get; }

    string? Description { get; }

    Task<bool> AuthorizeAsync(
        ClaimsPrincipal user,
        IAuthorizationService authorizationService,
        CancellationToken cancellationToken
    );

    Task<McpCapabilities> GetCapabilitiesAsync(
        ClaimsPrincipal user,
        IAuthorizationService? authorizationService,
        CancellationToken cancellationToken
    );

    McpResourceDescription Describe(McpCapabilities capabilities);

    Task<McpToolOutcome<McpListResult>> ListAsync(
        McpListRequest request,
        CancellationToken cancellationToken
    );

    Task<McpToolOutcome<McpRecordResult>> GetAsync(
        string key,
        CancellationToken cancellationToken
    );

    Task<McpToolOutcome<McpMutationResult>> CreateAsync(
        JsonElement values,
        CancellationToken cancellationToken
    );

    Task<McpToolOutcome<McpMutationResult>> UpdateAsync(
        string key,
        JsonElement values,
        CancellationToken cancellationToken
    );

    Task<McpToolOutcome<McpMutationResult>> DeleteAsync(
        string key,
        CancellationToken cancellationToken
    );
}

internal sealed record McpToolOutcome<T>(T? Value, McpError? Error)
{
    internal bool IsSuccess => Error is null;

    internal static McpToolOutcome<T> Ok(T value) => new(value, null);

    internal static McpToolOutcome<T> Fail(
        string code,
        string message,
        string? hint = null,
        IReadOnlyList<McpValidationError>? validationErrors = null
    ) => new(default, new(code, message, hint, validationErrors));
}

internal sealed record McpError(
    string Error,
    string Message,
    string? Hint = null,
    IReadOnlyList<McpValidationError>? ValidationErrors = null
);

internal sealed record McpValidationError(string? Field, string Message);

internal sealed record McpResourceSummary(
    string Resource,
    string SingularLabel,
    string PluralLabel,
    string? Description,
    McpCapabilities Capabilities
);

internal sealed record McpCapabilities(bool Read, bool Create, bool Update, bool Delete);

internal sealed record McpResourceDescription(
    string Resource,
    string SingularLabel,
    string PluralLabel,
    string? Description,
    McpCapabilities Capabilities,
    IReadOnlyList<McpScopeDescription> Scopes,
    McpSearchDescription Search,
    McpSortDescription? DefaultSort,
    int DefaultPageSize,
    int MaxPageSize,
    IReadOnlyList<McpFieldDescription> Fields,
    McpWriteOperationDescription? Create = null,
    McpWriteOperationDescription? Update = null
);

internal sealed record McpScopeDescription(
    string Key,
    string Label,
    string? Description,
    bool IsDefault
);

internal sealed record McpSearchDescription(bool Enabled, string? Description);

internal sealed record McpSortDescription(string Field, string Direction);

internal sealed record McpFieldDescription(
    string Name,
    string Type,
    bool Nullable,
    string? Description,
    IReadOnlyList<string>? EnumValues,
    string? ReferenceResource,
    bool Filterable,
    IReadOnlyList<string> FilterOperators,
    bool Sortable
);

internal sealed record McpWriteOperationDescription(
    IReadOnlyList<McpWriteFieldDescription> Fields
);

internal sealed record McpWriteFieldDescription(
    string Name,
    string Type,
    bool Nullable,
    bool Required,
    string? Description,
    IReadOnlyList<string>? EnumValues,
    string? ReferenceResource
);

internal sealed record McpListRequest(
    string? Scope,
    string? Search,
    IReadOnlyList<McpFilterCriterion>? Filters,
    McpSortRequest? Sort,
    IReadOnlyList<string>? Fields,
    int? Page,
    int? PageSize
);

internal sealed record McpFilterCriterion(string Field, string Op, JsonElement? Value);

internal sealed record McpSortRequest(string Field, string? Direction);

internal sealed record McpListResult(
    string Resource,
    string? Scope,
    int Page,
    int PageSize,
    long TotalCount,
    bool HasMore,
    IReadOnlyList<JsonObject> Records
);

internal sealed record McpRecordResult(
    string Resource,
    string Key,
    string? Title,
    JsonObject Record
);

internal sealed record McpMutationResult(
    string Resource,
    string Status,
    string Key,
    string? Title,
    JsonObject? Record
);
