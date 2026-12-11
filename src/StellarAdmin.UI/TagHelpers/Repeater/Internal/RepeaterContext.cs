using Microsoft.AspNetCore.Html;

namespace StellarAdmin.UI;

internal static class RepeaterConsts
{
    public const string ItemKey = "__sa_repeater_item";
}

internal sealed class RepeaterColumnDefinition
{
    public RepeaterColumnAlign Align { get; init; }
    public string? CssClass { get; init; }
    public string? Title { get; init; }
}

internal sealed class RepeaterContext
{
    public List<RepeaterColumnDefinition> Columns { get; } = [];
    public List<(RepeaterColumnDefinition Column, IHtmlContent Content)> CurrentRowCells { get; } =
        [];
    public bool Collecting { get; set; }
}
