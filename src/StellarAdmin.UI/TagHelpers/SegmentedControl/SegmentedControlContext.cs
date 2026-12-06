using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace StellarAdmin.UI;

internal sealed class SegmentedControlContext
{
    public required SegmentedControlClassNames? ClassNames { get; init; }
    public required bool Disabled { get; init; }
    public required ModelExpression? For { get; init; }
    public required string? Name { get; init; }
    public required bool ReadOnly { get; init; }
    public string? SelectedValue { get; set; }
    public required string? Value { get; init; }
}
