namespace StellarAdmin.Mcp;

/// <summary>
///     Configures an MCP scope's metadata.
/// </summary>
public sealed class McpScopeOptions
{
    /// <summary>
    ///     Gets or sets a short description of the scope shown to MCP agents in <c>describe_resource</c>.
    /// </summary>
    public string? Description { get; set; }
}
