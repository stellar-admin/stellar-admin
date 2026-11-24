using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

internal static class TabsInternals
{
    // ui-sdk writes the tab's state on the button or link inside ui-tabs-tab once it upgrades;
    // the server writes the first, so the selected tab looks selected before the script runs
    public static void WriteState(TagHelperOutput trigger, bool isSelected, bool isDisabled)
    {
        trigger.Attributes.SetAttribute("data-slot", "tabs-tab");
        if (isSelected)
        {
            trigger.Attributes.SetAttribute("data-selected", "");
        }

        if (isDisabled)
        {
            trigger.Attributes.SetAttribute("data-disabled", "");
        }
    }
}
