namespace StellarAdmin.Mcp;

/// <summary>
///     Configures MCP search metadata for a resource.
/// </summary>
public sealed class McpSearchOptions
{
    /// <summary>
    ///     Gets or sets a short description of what the <c>search</c> parameter matches, shown to MCP agents in <c>describe_resource</c>.
    /// </summary>
    public string? Description { get; set; }
}
