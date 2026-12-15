namespace StellarAdmin.Mcp;

/// <summary>
///     Configures an individual field exposed for MCP create or update operations.
/// </summary>
public sealed class McpWriteFieldOptions
{
    /// <summary>
    ///     Gets or sets a short description of the field shown to MCP agents in <c>describe_resource</c>.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    ///     Gets or sets whether the field is required when invoking the operation.
    /// </summary>
    /// <value>
    ///     <see langword="null" /> to infer requirement from entity metadata on create (or optional on update),
    ///     or an explicit <see langword="true" /> / <see langword="false" /> override.
    /// </value>
    public bool? Required { get; set; }
}
