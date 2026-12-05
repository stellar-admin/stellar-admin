using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

internal sealed class AccordionContext
{
    private readonly List<string> _openValues = [];
    private readonly HashSet<string> _openValueSet = new(StringComparer.Ordinal);
    private int _itemCount;

    public bool Collapsible { get; init; } = true;

    public bool Disabled { get; init; }

    public int HeadingLevel { get; init; } = 3;

    public bool HiddenUntilFound { get; init; }

    public bool KeepMounted { get; init; }

    public bool Multiple { get; init; }

    public IReadOnlyList<string> OpenValues => _openValues;

    public AccordionContext(string? defaultValue, bool multiple)
    {
        Multiple = multiple;

        if (string.IsNullOrWhiteSpace(defaultValue))
        {
            return;
        }

        foreach (var part in defaultValue.Split(',', StringSplitOptions.TrimEntries))
        {
            if (part.Length == 0 || !_openValueSet.Add(part))
            {
                continue;
            }

            _openValues.Add(part);

            if (!multiple)
            {
                break;
            }
        }
    }

    // ui-sdk's state attributes, written for the first paint; ui-sdk owns them once it upgrades
    public static void RenderState(TagHelperOutput output, bool open, bool disabled)
    {
        output.Attributes.SetAttribute(open ? "data-open" : "data-closed", "");

        if (disabled)
        {
            output.Attributes.SetAttribute("data-disabled", "");
        }
    }

    public string NextValue()
    {
        return $"item-{++_itemCount}";
    }

    public bool RegisterItem(string value, bool open)
    {
        if (_openValueSet.Contains(value))
        {
            return true;
        }

        if (open && (Multiple || _openValues.Count == 0))
        {
            _openValueSet.Add(value);
            _openValues.Add(value);

            return true;
        }

        return false;
    }
}
