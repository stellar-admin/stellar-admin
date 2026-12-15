namespace StellarAdmin.UI;

internal sealed class DataGridRowContext
{
    public required object? Item { get; init; }

    public required int RowIndex { get; init; }

    public bool Editing { get; init; }

    public bool IsNew { get; init; }

    public List<DataGridCell> Cells { get; } = [];

    public string? DetailHtml { get; set; }
}
