namespace StellarAdmin.UI;

internal sealed class DataGridColumnContext
{
    public DataGridRowContext? CurrentRow { get; init; }

    public bool Collecting => CurrentRow is null;

    public bool Editing { get; init; }

    public bool HasEditTemplate { get; set; }

    public bool HasItemTemplate { get; set; }

    public string? EditContent { get; set; }

    public string? HeaderContent { get; set; }

    public string? ItemContent { get; set; }
}
