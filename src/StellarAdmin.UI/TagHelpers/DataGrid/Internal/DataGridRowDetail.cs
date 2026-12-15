namespace StellarAdmin.UI;

internal sealed class DataGridRowDetail
{
    public required DataGridRowDetailToggle Toggle { get; init; }

    public required TableRowDetailSettings Settings { get; init; }

    public required IReadOnlySet<string> ExpandedKeys { get; init; }
}
