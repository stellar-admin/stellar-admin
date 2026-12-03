using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

internal sealed class CollapsibleContext
{
    public bool Open { get; init; }

    public bool Disabled { get; init; }

    // ui-sdk's state attributes, written for the first paint; ui-sdk owns them once it upgrades
    public static void RenderState(TagHelperOutput output, bool open, bool disabled)
    {
        output.Attributes.SetAttribute(open ? "data-open" : "data-closed", "");
        if (disabled)
        {
            output.Attributes.SetAttribute("data-disabled", "");
        }
    }
}
