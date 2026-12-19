namespace StellarAdmin.UI;

internal sealed class DataGridColumnGroup
{
    public string? Title { get; init; }

    public DataGridColumnGroupAlign Align { get; init; }

    public DataGridColumnFreeze Freeze { get; init; }

    public string? CssClass { get; init; }

    public DataGridColumnGroup? Parent { get; init; }
}
