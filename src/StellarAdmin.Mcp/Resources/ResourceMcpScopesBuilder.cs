namespace StellarAdmin.Mcp;

/// <summary>
///     Configures named scopes for MCP <c>list_records</c> calls on a non-EF Core resource.
/// </summary>
public sealed class ResourceMcpScopesBuilder
{
    private readonly Action<ResourceMcpScope> _addScope;
    private readonly Action<string?> _setDefaultScope;

    internal ResourceMcpScopesBuilder(
        Action<ResourceMcpScope> addScope,
        Action<string?> setDefaultScope
    )
    {
        _addScope = addScope;
        _setDefaultScope = setDefaultScope;
    }

    /// <summary>
    ///     Sets the scope key applied when a caller omits <c>scope</c>.
    /// </summary>
    public string? DefaultScope
    {
        set => _setDefaultScope(value);
    }

    /// <summary>
    ///     Adds a named scope passed through to the data source via <c>ResourceListRequest.Scope</c>.
    /// </summary>
    /// <param name="key">The scope key passed by MCP callers.</param>
    /// <param name="label">The human-readable label for the scope.</param>
    /// <param name="configure">An optional delegate that configures scope metadata.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    public ResourceMcpScopesBuilder Add(
        string key,
        string label,
        Action<McpScopeOptions>? configure = null
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentException.ThrowIfNullOrWhiteSpace(label);
        var scopeOptions = new McpScopeOptions();
        configure?.Invoke(scopeOptions);
        _addScope(new(key, label, scopeOptions.Description));

        return this;
    }
}
