using System.Linq.Expressions;
using StellarAdmin.Resources;

namespace StellarAdmin.Mcp;

internal sealed class ResourceMcpOptions<TResource>
    where TResource : class
{
    internal List<object> AuthorizationMetadata { get; } = [];

    internal ResourceMcpCreateOptions<TResource>? Create { get; set; }

    internal int? DefaultPageSize { get; set; }

    internal string? DefaultScope { get; set; }

    internal ResourceMcpSort? DefaultSort { get; set; }

    internal ResourceMcpDeleteOptions<TResource>? Delete { get; set; }

    internal string? Description { get; set; }

    internal ResourceMcpEditOptions<TResource>? Edit { get; set; }

    internal HashSet<string> ExcludedPaths { get; } = new(StringComparer.OrdinalIgnoreCase);

    internal List<ResourceMcpExplicitField> ExplicitFields { get; } = [];

    internal Dictionary<string, List<Action<McpFieldOptions>>> FieldConfigurations { get; } =
        new(StringComparer.OrdinalIgnoreCase);

    internal bool HasScopesOverride { get; set; }

    internal bool IncludeAllScalarFields { get; set; }

    internal int? MaxPageSize { get; set; }

    internal List<ResourceMcpScope> Scopes { get; } = [];

    internal bool ScopesDisabled { get; set; }

    internal ResourceMcpSearch? Search { get; set; }

    internal bool SearchDisabled { get; set; }

    internal Type? ViewHandlerType { get; set; }
}

internal sealed class ResourceMcpWriteFieldSet
{
    internal HashSet<string> ExcludedPaths { get; } = new(StringComparer.OrdinalIgnoreCase);

    internal List<ResourceMcpExplicitWriteField> ExplicitFields { get; } = [];

    internal Dictionary<string, List<Action<McpWriteFieldOptions>>> FieldConfigurations { get; } =
        new(StringComparer.OrdinalIgnoreCase);

    internal bool IncludeAllScalarFields { get; set; }
}

internal sealed record ResourceMcpExplicitWriteField(
    string PropertyPath,
    LambdaExpression Selector,
    Action<McpWriteFieldOptions>? Configure
);

internal sealed class ResourceMcpCreateOptions<TResource>
    where TResource : class
{
    internal TimeSpan? ApprovalExpiration { get; set; }

    internal Func<McpCreateApprovalContext<TResource>, bool>? ApprovalPredicate { get; set; }

    internal Func<McpCreateApprovalContext<TResource>, string>? ApprovalSummary { get; set; }

    internal List<object> AuthorizationMetadata { get; } = [];

    internal ResourceMcpWriteFieldSet Fields { get; } = new();

    internal Type? HandlerType { get; set; }

    internal bool RequireApproval { get; set; }

    internal bool RequireReason { get; set; }

    internal string ApprovalMode =>
        RequireApproval ? "always"
        : ApprovalPredicate is not null ? "conditional"
        : "never";
}

internal sealed class ResourceMcpEditOptions<TResource>
    where TResource : class
{
    internal TimeSpan? ApprovalExpiration { get; set; }

    internal Func<McpEditApprovalContext<TResource>, bool>? ApprovalPredicate { get; set; }

    internal Func<McpEditApprovalContext<TResource>, string>? ApprovalSummary { get; set; }

    internal List<object> AuthorizationMetadata { get; } = [];

    internal ResourceMcpWriteFieldSet Fields { get; } = new();

    internal Type? HandlerType { get; set; }

    internal bool RequireApproval { get; set; }

    internal bool RequireReason { get; set; }

    internal string ApprovalMode =>
        RequireApproval ? "always"
        : ApprovalPredicate is not null ? "conditional"
        : "never";
}

internal sealed class ResourceMcpDeleteOptions<TResource>
    where TResource : class
{
    internal TimeSpan? ApprovalExpiration { get; set; }

    internal Func<McpDeleteApprovalContext<TResource>, bool>? ApprovalPredicate { get; set; }

    internal Func<McpDeleteApprovalContext<TResource>, string>? ApprovalSummary { get; set; }

    internal List<object> AuthorizationMetadata { get; } = [];

    internal Type? HandlerType { get; set; }

    internal bool RequireApproval { get; set; }

    internal bool RequireReason { get; set; }

    internal string ApprovalMode =>
        RequireApproval ? "always"
        : ApprovalPredicate is not null ? "conditional"
        : "never";
}

internal sealed record ResourceMcpSort(
    string PropertyPath,
    LambdaExpression Selector,
    ResourceSortDirection Direction
);

internal sealed record ResourceMcpExplicitField(
    string PropertyPath,
    LambdaExpression Selector,
    Action<McpFieldOptions>? Configure
);

internal sealed record ResourceMcpScope(string Key, string Label, string? Description);

internal sealed record ResourceMcpSearch(string? Description);
