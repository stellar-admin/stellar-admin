using System.Linq.Expressions;
using StellarAdmin.EntityFrameworkCore;
using StellarAdmin.Resources;

namespace StellarAdmin.Mcp.EntityFrameworkCore;

internal sealed class EfCoreResourceMcpOptions<TEntity>
    where TEntity : class
{
    internal List<object> AuthorizationMetadata { get; } = [];

    internal EfCoreMcpCreateOptions<TEntity>? Create { get; set; }

    internal int? DefaultPageSize { get; set; }

    internal string? DefaultScope { get; set; }

    internal EfCoreMcpSort? DefaultSort { get; set; }

    internal EfCoreMcpDeleteOptions<TEntity>? Delete { get; set; }

    internal string? Description { get; set; }

    internal EfCoreMcpEditOptions<TEntity>? Edit { get; set; }

    internal HashSet<string> ExcludedPaths { get; } = new(StringComparer.OrdinalIgnoreCase);

    internal List<EfCoreMcpExplicitField> ExplicitFields { get; } = [];

    internal Dictionary<string, List<Action<McpFieldOptions>>> FieldConfigurations { get; } =
        new(StringComparer.OrdinalIgnoreCase);

    internal bool HasScopesOverride { get; set; }

    internal bool IncludeAllScalarFields { get; set; }

    internal int? MaxPageSize { get; set; }

    internal List<EfCoreMcpScope<TEntity>> Scopes { get; } = [];

    internal bool ScopesDisabled { get; set; }

    internal EfCoreMcpSearch<TEntity>? Search { get; set; }

    internal bool SearchDisabled { get; set; }
}

internal sealed class EfCoreMcpWriteFieldSet
{
    internal HashSet<string> ExcludedPaths { get; } = new(StringComparer.OrdinalIgnoreCase);

    internal List<EfCoreMcpExplicitWriteField> ExplicitFields { get; } = [];

    internal Dictionary<string, List<Action<McpWriteFieldOptions>>> FieldConfigurations { get; } =
        new(StringComparer.OrdinalIgnoreCase);

    internal bool IncludeAllScalarFields { get; set; }
}

internal sealed record EfCoreMcpExplicitWriteField(
    string PropertyPath,
    LambdaExpression Selector,
    Action<McpWriteFieldOptions>? Configure
);

internal sealed class EfCoreMcpCreateOptions<TEntity>
    where TEntity : class
{
    internal TimeSpan? ApprovalExpiration { get; set; }

    internal Func<McpCreateApprovalContext<TEntity>, bool>? ApprovalPredicate { get; set; }

    internal Func<McpCreateApprovalContext<TEntity>, string>? ApprovalSummary { get; set; }

    internal List<object> AuthorizationMetadata { get; } = [];

    internal EfCoreCreateEvents<TEntity, TEntity>? Events { get; set; }

    internal EfCoreMcpWriteFieldSet Fields { get; } = new();

    internal bool RequireApproval { get; set; }

    internal bool RequireReason { get; set; }

    internal string ApprovalMode =>
        RequireApproval ? "always"
        : ApprovalPredicate is not null ? "conditional"
        : "never";
}

internal sealed class EfCoreMcpEditOptions<TEntity>
    where TEntity : class
{
    internal TimeSpan? ApprovalExpiration { get; set; }

    internal Func<McpEditApprovalContext<TEntity>, bool>? ApprovalPredicate { get; set; }

    internal Func<McpEditApprovalContext<TEntity>, string>? ApprovalSummary { get; set; }

    internal List<object> AuthorizationMetadata { get; } = [];

    internal EfCoreEditEvents<TEntity, TEntity>? Events { get; set; }

    internal EfCoreMcpWriteFieldSet Fields { get; } = new();

    internal bool RequireApproval { get; set; }

    internal bool RequireReason { get; set; }

    internal string ApprovalMode =>
        RequireApproval ? "always"
        : ApprovalPredicate is not null ? "conditional"
        : "never";
}

internal sealed class EfCoreMcpDeleteOptions<TEntity>
    where TEntity : class
{
    internal TimeSpan? ApprovalExpiration { get; set; }

    internal Func<McpDeleteApprovalContext<TEntity>, bool>? ApprovalPredicate { get; set; }

    internal Func<McpDeleteApprovalContext<TEntity>, string>? ApprovalSummary { get; set; }

    internal List<object> AuthorizationMetadata { get; } = [];

    internal EfCoreDeleteEvents<TEntity>? Events { get; set; }

    internal bool RequireApproval { get; set; }

    internal bool RequireReason { get; set; }

    internal string ApprovalMode =>
        RequireApproval ? "always"
        : ApprovalPredicate is not null ? "conditional"
        : "never";
}

internal sealed record EfCoreMcpSort(
    string PropertyPath,
    LambdaExpression Selector,
    ResourceSortDirection Direction
);

internal sealed record EfCoreMcpExplicitField(
    string PropertyPath,
    LambdaExpression Selector,
    Action<McpFieldOptions>? Configure
);

internal sealed record EfCoreMcpScope<TEntity>(
    string Key,
    string Label,
    Expression<Func<TEntity, bool>>? Filter,
    string? Description
);

internal sealed record EfCoreMcpSearch<TEntity>(
    Func<string, Expression<Func<TEntity, bool>>> Predicate,
    string? Description
);
