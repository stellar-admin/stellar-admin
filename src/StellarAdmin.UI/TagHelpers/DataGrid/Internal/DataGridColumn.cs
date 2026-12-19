using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace StellarAdmin.UI;

internal sealed class DataGridColumn
{
    public string? Title { get; init; }

    public string? HeaderHtml { get; init; }

    public string? CssClass { get; init; }

    public DataGridColumnAlign Align { get; init; }

    public DataGridColumnFreeze Freeze { get; init; }

    public DataGridColumnGroup? Group { get; init; }

    public bool Sortable { get; init; }

    public string? SortField { get; init; }

    public bool HasEditTemplate { get; init; }

    public Func<object, object?>? ComputedValue { get; init; }

    public ModelMetadata? ComputedMetadata { get; init; }
}
