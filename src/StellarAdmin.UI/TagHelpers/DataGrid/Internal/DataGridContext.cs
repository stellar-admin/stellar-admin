using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ViewEngines;

namespace StellarAdmin.UI;

internal sealed class DataGridContext
{
    public Type? ItemType { get; init; }

    public string? KeyField { get; init; }

    public DataGridRowContext? CurrentRow { get; set; }

    public Dictionary<string, IView> CompactDisplayTemplates { get; } = [];

    public Dictionary<string, ModelMetadata?> FieldMetadata { get; } = [];

    public bool Collecting => CurrentRow is null;

    public DataGridColumnGroup? CurrentGroup { get; set; }

    public List<DataGridColumn> Columns { get; } = [];

    public DataGridAddRow? AddRow { get; set; }

    public string? EmptyContent { get; set; }

    public string? PagerContent { get; set; }

    public DataGridSortTagHelper? Sort { get; set; }

    public DataGridSelection? Selection { get; set; }

    public DataGridRowDetail? RowDetail { get; set; }
}
