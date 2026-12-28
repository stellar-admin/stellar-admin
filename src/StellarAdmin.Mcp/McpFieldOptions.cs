using StellarAdmin.Resources;

namespace StellarAdmin.Mcp;

/// <summary>
///     Configures how a single resource field is exposed through MCP.
/// </summary>
public sealed class McpFieldOptions
{
    /// <summary>
    ///     Gets or sets the subset of filter operators allowed when <see cref="Filterable" /> is enabled.
    /// </summary>
    /// <value>
    ///     The allowed operators, or <see langword="null" /> to allow the default operators for the field's type.
    /// </value>
    public IReadOnlyList<ResourceFilterOperator>? AllowedOperators { get; set; }

    /// <summary>
    ///     Gets or sets a short description of the field shown to MCP agents in <c>describe_resource</c>.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    ///     Gets or sets whether callers may filter <c>list_records</c> on this field.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> or <see langword="false" />, or <see langword="null" /> to use the default for the field's type.
    /// </value>
    public bool? Filterable { get; set; }

    /// <summary>
    ///     Gets or sets whether callers may sort <c>list_records</c> by this field.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> or <see langword="false" />, or <see langword="null" /> to use the default for the field's type.
    /// </value>
    public bool? Sortable { get; set; }
}
