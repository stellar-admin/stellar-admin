using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Authorization;

namespace StellarAdmin.Mcp;

/// <summary>
///     Exposes a registered StellarAdmin resource to the MCP server tool pipeline.
/// </summary>
public interface IMcpResourceAdapter
{
    /// <summary>
    ///     Gets the optional description of the resource shown to MCP clients.
    /// </summary>
    string? Description { get; }

    /// <summary>
    ///     Gets a value that indicates whether any mutation on this resource can require human approval.
    /// </summary>
    bool HasApprovals { get; }

    /// <summary>
    ///     Gets the plural display label of the resource.
    /// </summary>
    string PluralLabel { get; }

    /// <summary>
    ///     Gets the singular display label of the resource.
    /// </summary>
    string SingularLabel { get; }

    /// <summary>
    ///     Gets the unique URL-safe slug identifying this resource in MCP tool calls.
    /// </summary>
    string Slug { get; }

    /// <summary>
    ///     Applies a previously staged and human-approved change request to the underlying data store.
    /// </summary>
    /// <param name="request">The approved change request to replay.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The mutation outcome describing the applied change or any error.</returns>
    Task<McpToolOutcome<McpMutationResult>> ApplyApprovedAsync(
        McpChangeRequest request,
        CancellationToken cancellationToken
    );

    /// <summary>
    ///     Determines whether the specified user is authorized to access this resource through MCP.
    /// </summary>
    /// <param name="user">The authenticated user making the request.</param>
    /// <param name="authorizationService">The ASP.NET Core authorization service.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns><see langword="true" /> if the user is authorized; otherwise, <see langword="false" />.</returns>
    Task<bool> AuthorizeAsync(
        ClaimsPrincipal user,
        IAuthorizationService authorizationService,
        CancellationToken cancellationToken
    );

    /// <summary>
    ///     Checks whether the target record of a staged change request has changed since it was staged.
    /// </summary>
    /// <param name="request">The staged change request to check.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The stale-data check result.</returns>
    Task<McpStaleCheckResult> CheckStaleAsync(
        McpChangeRequest request,
        CancellationToken cancellationToken
    );

    /// <summary>
    ///     Creates a new record or stages a create change request when human approval is required.
    /// </summary>
    /// <param name="values">A JSON object containing field values for the new record.</param>
    /// <param name="reason">An optional reason supplied by the caller.</param>
    /// <param name="user">The authenticated user making the request.</param>
    /// <param name="clientName">The resolved MCP client name, if available.</param>
    /// <param name="reviewBaseUrl">The base URL used to construct approval review links, if available.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The mutation outcome describing the created record, staged request, or error.</returns>
    Task<McpToolOutcome<McpMutationResult>> CreateAsync(
        JsonElement values,
        string? reason,
        ClaimsPrincipal user,
        string? clientName,
        string? reviewBaseUrl,
        CancellationToken cancellationToken
    );

    /// <summary>
    ///     Deletes a record by key or stages a delete change request when human approval is required.
    /// </summary>
    /// <param name="key">The string key identifying the record to delete.</param>
    /// <param name="reason">An optional reason supplied by the caller.</param>
    /// <param name="user">The authenticated user making the request.</param>
    /// <param name="clientName">The resolved MCP client name, if available.</param>
    /// <param name="reviewBaseUrl">The base URL used to construct approval review links, if available.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The mutation outcome describing the deletion, staged request, or error.</returns>
    Task<McpToolOutcome<McpMutationResult>> DeleteAsync(
        string key,
        string? reason,
        ClaimsPrincipal user,
        string? clientName,
        string? reviewBaseUrl,
        CancellationToken cancellationToken
    );

    /// <summary>
    ///     Returns the full schema description of this resource for the given caller capabilities.
    /// </summary>
    /// <param name="capabilities">The capabilities granted to the current caller.</param>
    /// <returns>The resource description.</returns>
    McpResourceDescription Describe(McpCapabilities capabilities);

    /// <summary>
    ///     Retrieves a single record by key.
    /// </summary>
    /// <param name="key">The string key identifying the record.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The record outcome or an error if the record was not found.</returns>
    Task<McpToolOutcome<McpRecordResult>> GetAsync(
        string key,
        CancellationToken cancellationToken
    );

    /// <summary>
    ///     Evaluates which MCP operations the specified user is allowed to invoke on this resource.
    /// </summary>
    /// <param name="user">The authenticated user making the request.</param>
    /// <param name="authorizationService">The ASP.NET Core authorization service, if available.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The caller's effective capabilities for this resource.</returns>
    Task<McpCapabilities> GetCapabilitiesAsync(
        ClaimsPrincipal user,
        IAuthorizationService? authorizationService,
        CancellationToken cancellationToken
    );

    /// <summary>
    ///     Lists records according to the requested scope, search term, filters, sort order, projection, and paging.
    /// </summary>
    /// <param name="request">The list query parameters.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The paged list result or a validation error.</returns>
    Task<McpToolOutcome<McpListResult>> ListAsync(
        McpListRequest request,
        CancellationToken cancellationToken
    );

    /// <summary>
    ///     Updates an existing record with a partial patch or stages an update change request when approval is required.
    /// </summary>
    /// <param name="key">The string key identifying the record to update.</param>
    /// <param name="values">A JSON object containing the fields to update.</param>
    /// <param name="reason">An optional reason supplied by the caller.</param>
    /// <param name="user">The authenticated user making the request.</param>
    /// <param name="clientName">The resolved MCP client name, if available.</param>
    /// <param name="reviewBaseUrl">The base URL used to construct approval review links, if available.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The mutation outcome describing the updated record, staged request, or error.</returns>
    Task<McpToolOutcome<McpMutationResult>> UpdateAsync(
        string key,
        JsonElement values,
        string? reason,
        ClaimsPrincipal user,
        string? clientName,
        string? reviewBaseUrl,
        CancellationToken cancellationToken
    );
}

/// <summary>
///     Represents the result of an MCP adapter operation, containing either a value or a structured error.
/// </summary>
/// <typeparam name="T">The type of the success value.</typeparam>
/// <param name="Value">The result value when the operation succeeded, or <see langword="default" /> on failure.</param>
/// <param name="Error">The error payload when the operation failed, or <see langword="null" /> on success.</param>
public sealed record McpToolOutcome<T>(T? Value, McpError? Error)
{
    /// <summary>
    ///     Gets a value that indicates whether the operation succeeded.
    /// </summary>
    public bool IsSuccess => Error is null;

    /// <summary>
    ///     Creates a failed outcome with the specified error details.
    /// </summary>
    /// <param name="code">The machine-readable error code.</param>
    /// <param name="message">The human-readable error message.</param>
    /// <param name="hint">An optional recovery hint for the caller.</param>
    /// <param name="validationErrors">Optional field-level validation errors.</param>
    /// <returns>A failed <see cref="McpToolOutcome{T}" />.</returns>
    public static McpToolOutcome<T> Fail(
        string code,
        string message,
        string? hint = null,
        IReadOnlyList<McpValidationError>? validationErrors = null
    ) => new(default, new(code, message, hint, validationErrors));

    /// <summary>
    ///     Creates a successful outcome with the specified value.
    /// </summary>
    /// <param name="value">The result value.</param>
    /// <returns>A successful <see cref="McpToolOutcome{T}" />.</returns>
    public static McpToolOutcome<T> Ok(T value) => new(value, null);
}

/// <summary>
///     Represents a structured error returned by an MCP tool call.
/// </summary>
/// <param name="Error">The machine-readable error code.</param>
/// <param name="Message">The human-readable error message.</param>
/// <param name="Hint">An optional recovery hint for the caller.</param>
/// <param name="ValidationErrors">Optional field-level validation errors.</param>
public sealed record McpError(
    string Error,
    string Message,
    string? Hint = null,
    IReadOnlyList<McpValidationError>? ValidationErrors = null
);

/// <summary>
///     Represents a single field-level validation error returned by an MCP mutation.
/// </summary>
/// <param name="Field">The camelCase field path, or <see langword="null" /> for a record-level error.</param>
/// <param name="Message">The validation error message.</param>
public sealed record McpValidationError(string? Field, string Message);

/// <summary>
///     Summarizes a resource returned by <c>list_resources</c>.
/// </summary>
/// <param name="Resource">The resource slug.</param>
/// <param name="SingularLabel">The singular display label.</param>
/// <param name="PluralLabel">The plural display label.</param>
/// <param name="Description">The optional resource description.</param>
/// <param name="Capabilities">The caller's capabilities for this resource.</param>
public sealed record McpResourceSummary(
    string Resource,
    string SingularLabel,
    string PluralLabel,
    string? Description,
    McpCapabilities Capabilities
);

/// <summary>
///     Describes which MCP operations are enabled and authorized for a resource.
/// </summary>
/// <param name="Read">Whether read tools are available.</param>
/// <param name="Create">Whether <c>create_record</c> is available.</param>
/// <param name="Update">Whether <c>update_record</c> is available.</param>
/// <param name="Delete">Whether <c>delete_record</c> is available.</param>
public sealed record McpCapabilities(bool Read, bool Create, bool Update, bool Delete);

/// <summary>
///     Describes a resource's schema, query capabilities, and mutation metadata for <c>describe_resource</c>.
/// </summary>
/// <param name="Resource">The resource slug.</param>
/// <param name="SingularLabel">The singular display label.</param>
/// <param name="PluralLabel">The plural display label.</param>
/// <param name="Description">The optional resource description.</param>
/// <param name="Capabilities">The caller's capabilities for this resource.</param>
/// <param name="Scopes">The configured query scopes.</param>
/// <param name="Search">The search capability description.</param>
/// <param name="DefaultSort">The default sort order, if configured.</param>
/// <param name="DefaultPageSize">The default page size for <c>list_records</c>.</param>
/// <param name="MaxPageSize">The maximum page size for <c>list_records</c>.</param>
/// <param name="Fields">The readable fields exposed by this resource.</param>
/// <param name="Create">The create operation schema when creation is available.</param>
/// <param name="Update">The update operation schema when editing is available.</param>
/// <param name="Delete">The delete operation metadata when deletion is available.</param>
public sealed record McpResourceDescription(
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
    McpWriteOperationDescription? Update = null,
    McpDeleteOperationDescription? Delete = null
);

/// <summary>
///     Describes a query scope exposed by a resource.
/// </summary>
/// <param name="Key">The scope identifier.</param>
/// <param name="Label">The display label of the scope.</param>
/// <param name="Description">The optional description of the scope.</param>
/// <param name="IsDefault">Whether this scope is applied by default when none is requested.</param>
public sealed record McpScopeDescription(
    string Key,
    string Label,
    string? Description,
    bool IsDefault
);

/// <summary>
///     Describes whether text search is enabled for a resource.
/// </summary>
/// <param name="Enabled">Whether text search is enabled.</param>
/// <param name="Description">The optional description of what search matches.</param>
public sealed record McpSearchDescription(bool Enabled, string? Description);

/// <summary>
///     Describes a sort field and direction.
/// </summary>
/// <param name="Field">The camelCase field name.</param>
/// <param name="Direction">The sort direction (<c>"asc"</c> or <c>"desc"</c>).</param>
public sealed record McpSortDescription(string Field, string Direction);

/// <summary>
///     Describes a readable resource field in <c>describe_resource</c>.
/// </summary>
/// <param name="Name">The camelCase JSON field name.</param>
/// <param name="Label">The display label.</param>
/// <param name="Type">The JSON schema type name.</param>
/// <param name="Format">An optional format hint such as <c>"date-time"</c> or <c>"email"</c>.</param>
/// <param name="Nullable">Whether the field can be null.</param>
/// <param name="Description">The optional field description.</param>
/// <param name="EnumValues">Allowed enum member names when the field is an enum.</param>
/// <param name="ReferenceResource">The referenced resource slug when the field is a reference.</param>
/// <param name="Filterable">Whether callers may filter on this field.</param>
/// <param name="FilterOperators">The filter operators allowed on this field.</param>
/// <param name="Sortable">Whether callers may sort by this field.</param>
public sealed record McpFieldDescription(
    string Name,
    string Label,
    string Type,
    string? Format,
    bool Nullable,
    string? Description,
    IReadOnlyList<string>? EnumValues,
    string? ReferenceResource,
    bool Filterable,
    IReadOnlyList<string> FilterOperators,
    bool Sortable
);

/// <summary>
///     Describes the writable fields and approval policy of a create or update operation.
/// </summary>
/// <param name="Fields">The allowlisted writable fields.</param>
/// <param name="ApprovalMode">The approval mode (<c>"never"</c>, <c>"conditional"</c>, or <c>"always"</c>).</param>
/// <param name="RequireReason">Whether callers must supply a reason.</param>
public sealed record McpWriteOperationDescription(
    IReadOnlyList<McpWriteFieldDescription> Fields,
    string ApprovalMode = "never",
    bool RequireReason = false
);

/// <summary>
///     Describes the approval policy of a delete operation.
/// </summary>
/// <param name="ApprovalMode">The approval mode (<c>"never"</c>, <c>"conditional"</c>, or <c>"always"</c>).</param>
/// <param name="RequireReason">Whether callers must supply a reason.</param>
public sealed record McpDeleteOperationDescription(
    string ApprovalMode = "never",
    bool RequireReason = false
);

/// <summary>
///     Describes a writable field for a create or update operation.
/// </summary>
/// <param name="Name">The camelCase JSON field name.</param>
/// <param name="Label">The display label.</param>
/// <param name="Type">The JSON schema type name.</param>
/// <param name="Format">An optional format hint.</param>
/// <param name="Nullable">Whether the field accepts null.</param>
/// <param name="Required">Whether the field must be provided.</param>
/// <param name="Description">The optional field description.</param>
/// <param name="EnumValues">Allowed enum member names when the field is an enum.</param>
/// <param name="ReferenceResource">The referenced resource slug when the field is a reference.</param>
/// <param name="Constraints">Optional DataAnnotations validation constraints.</param>
public sealed record McpWriteFieldDescription(
    string Name,
    string Label,
    string Type,
    string? Format,
    bool Nullable,
    bool Required,
    string? Description,
    IReadOnlyList<string>? EnumValues,
    string? ReferenceResource,
    McpFieldConstraints? Constraints = null
);

/// <summary>
///     Describes validation constraints extracted from DataAnnotations attributes on a field.
/// </summary>
/// <param name="MinLength">The minimum string or collection length, if constrained.</param>
/// <param name="MaxLength">The maximum string or collection length, if constrained.</param>
/// <param name="Minimum">The minimum numeric value, if constrained.</param>
/// <param name="Maximum">The maximum numeric value, if constrained.</param>
/// <param name="Pattern">The regular expression pattern, if constrained.</param>
public sealed record McpFieldConstraints(
    int? MinLength = null,
    int? MaxLength = null,
    object? Minimum = null,
    object? Maximum = null,
    string? Pattern = null
);

/// <summary>
///     Represents the query arguments passed to <see cref="IMcpResourceAdapter.ListAsync" />.
/// </summary>
/// <param name="Scope">The requested scope key, or <see langword="null" />.</param>
/// <param name="Search">The requested search term, or <see langword="null" />.</param>
/// <param name="Filters">The requested filter criteria, or <see langword="null" />.</param>
/// <param name="Sort">The requested sort order, or <see langword="null" />.</param>
/// <param name="Fields">The subset of fields to project, or <see langword="null" /> for all fields.</param>
/// <param name="Page">The requested 1-based page number, or <see langword="null" />.</param>
/// <param name="PageSize">The requested page size, or <see langword="null" />.</param>
public sealed record McpListRequest(
    string? Scope,
    string? Search,
    IReadOnlyList<McpFilterCriterion>? Filters,
    McpSortRequest? Sort,
    IReadOnlyList<string>? Fields,
    int? Page,
    int? PageSize
);

/// <summary>
///     Represents a single JSON filter criterion sent by an MCP caller.
/// </summary>
/// <param name="Field">The field name to filter on.</param>
/// <param name="Op">The operator name such as <c>"eq"</c>, <c>"contains"</c>, or <c>"in"</c>.</param>
/// <param name="Value">The raw JSON filter value.</param>
public sealed record McpFilterCriterion(string Field, string Op, JsonElement? Value);

/// <summary>
///     Represents a sort request sent by an MCP caller.
/// </summary>
/// <param name="Field">The field name to sort by.</param>
/// <param name="Direction">The sort direction (<c>"asc"</c> or <c>"desc"</c>), or <see langword="null" /> for ascending.</param>
public sealed record McpSortRequest(string Field, string? Direction);

/// <summary>
///     Represents a paged list of serialized records returned by <c>list_records</c>.
/// </summary>
/// <param name="Resource">The resource slug.</param>
/// <param name="Scope">The effective scope key applied to the query, if any.</param>
/// <param name="Page">The 1-based page number returned.</param>
/// <param name="PageSize">The effective page size used.</param>
/// <param name="TotalCount">The total number of matching records.</param>
/// <param name="HasMore">Whether additional pages follow the returned page.</param>
/// <param name="Records">The projected JSON records for the current page.</param>
public sealed record McpListResult(
    string Resource,
    string? Scope,
    int Page,
    int PageSize,
    long TotalCount,
    bool HasMore,
    IReadOnlyList<JsonObject> Records
);

/// <summary>
///     Represents a single serialized record returned by <c>get_record</c>.
/// </summary>
/// <param name="Resource">The resource slug.</param>
/// <param name="Key">The string key of the record.</param>
/// <param name="Title">The display title of the record, if available.</param>
/// <param name="Record">The projected JSON record.</param>
public sealed record McpRecordResult(
    string Resource,
    string Key,
    string? Title,
    JsonObject Record
);

/// <summary>
///     Represents the result of a create, update, or delete MCP tool call.
/// </summary>
/// <param name="Resource">The resource slug.</param>
/// <param name="Status">The mutation status such as <c>"created"</c>, <c>"updated"</c>, <c>"deleted"</c>, or <c>"pending_approval"</c>.</param>
/// <param name="Key">The affected record key, if applicable.</param>
/// <param name="Title">The affected record title, if available.</param>
/// <param name="Record">The projected JSON record after the mutation, if applicable.</param>
/// <param name="ChangeRequestId">The staged change request identifier when approval is required.</param>
/// <param name="ReviewUrl">The admin panel review URL when approval is required.</param>
/// <param name="Summary">The human-readable summary of the staged change request.</param>
/// <param name="ExpiresAt">When the staged change request expires, if applicable.</param>
public sealed record McpMutationResult(
    string Resource,
    string Status,
    string? Key = null,
    string? Title = null,
    JsonObject? Record = null,
    string? ChangeRequestId = null,
    string? ReviewUrl = null,
    string? Summary = null,
    DateTimeOffset? ExpiresAt = null
);

/// <summary>
///     Represents the result of checking whether a staged change request's target record has drifted.
/// </summary>
/// <param name="IsStale">Whether the target record has changed or disappeared since staging.</param>
/// <param name="RecordMissing">Whether the target record no longer exists.</param>
/// <param name="ChangedFields">The field names whose current values differ from the staged snapshot.</param>
public sealed record McpStaleCheckResult(
    bool IsStale,
    bool RecordMissing,
    IReadOnlyList<string> ChangedFields
);

/// <summary>
///     Represents the serialized status of a staged change request returned by approval tools.
/// </summary>
/// <param name="Id">The change request identifier.</param>
/// <param name="Resource">The resource slug.</param>
/// <param name="Operation">The operation name (<c>"create"</c>, <c>"update"</c>, or <c>"delete"</c>).</param>
/// <param name="Status">The effective lifecycle status.</param>
/// <param name="Summary">The human-readable summary.</param>
/// <param name="RecordKey">The target record key, if applicable.</param>
/// <param name="RecordTitle">The target record title, if available.</param>
/// <param name="Reason">The caller-supplied reason, if any.</param>
/// <param name="RequestedBy">The caller identity, if available.</param>
/// <param name="ClientName">The MCP client name, if known.</param>
/// <param name="CreatedAt">When the change request was created.</param>
/// <param name="ExpiresAt">When the change request expires, if applicable.</param>
/// <param name="ReviewedAt">When the change request was reviewed, if applicable.</param>
/// <param name="ReviewedBy">The reviewer identity, if reviewed.</param>
/// <param name="ReviewComment">The reviewer comment, if any.</param>
/// <param name="AppliedRecordKey">The resulting record key after approval, if applicable.</param>
/// <param name="ReviewUrl">The admin panel review URL, if available.</param>
/// <param name="FieldDiffs">The field-level differences proposed by the change request.</param>
public sealed record McpChangeRequestResult(
    string Id,
    string Resource,
    string Operation,
    string Status,
    string Summary,
    string? RecordKey,
    string? RecordTitle,
    string? Reason,
    string? RequestedBy,
    string? ClientName,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ExpiresAt,
    DateTimeOffset? ReviewedAt,
    string? ReviewedBy,
    string? ReviewComment,
    string? AppliedRecordKey,
    string? ReviewUrl,
    IReadOnlyList<McpFieldDiff> FieldDiffs
);
