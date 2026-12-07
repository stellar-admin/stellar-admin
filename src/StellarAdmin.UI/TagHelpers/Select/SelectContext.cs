using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

internal sealed class SelectContext
{
    public SelectClassNames? ClassNames { get; init; }

    public bool Disabled { get; init; }

    public bool HasContent { get; set; }

    public bool HasTrigger { get; set; }

    public List<string> MatchedValues { get; } = [];

    public bool Multiple { get; init; }

    public string? Placeholder { get; init; }

    public bool ReadOnly { get; init; }

    public bool Required { get; init; }

    public SelectSize Size { get; init; }

    public required IReadOnlySet<string> TargetSelectedValues { get; init; }

    public TagHelperAttributeList TriggerAttributes { get; } = [];

    public string? TriggerId { get; init; }

    public bool UseItemSelectedFlag { get; init; }

    public Type? ValueType { get; init; }

    public bool TrySelect(string value, bool itemSelectedFlag = false)
    {
        var matches =
            (UseItemSelectedFlag && itemSelectedFlag)
            || TargetSelectedValues.Contains(ChoiceGroupValue.Normalize(value, ValueType));

        if (!matches)
        {
            return false;
        }

        if (!Multiple && MatchedValues.Count > 0)
        {
            return false;
        }

        if (!MatchedValues.Contains(value, StringComparer.Ordinal))
        {
            MatchedValues.Add(value);
        }

        return true;
    }
}
