using System.Globalization;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Razor.TagHelpers;
using StellarAdmin.UI.Icons;

namespace StellarAdmin.UI;

/// <summary>
///     Shared helpers for the Menu family: content, radio item, indicator and separator
///     rendering, also used by components that draw a menu of their own.
/// </summary>
/// <remarks>
///     The parts render ui-sdk's <c>ui-menu-*</c> elements, which write their own roles, ARIA
///     state and <c>data-slot</c>; the styles target the <c>sa-menu-*</c> classes.
/// </remarks>
internal static class MenuInternals
{
    // The gap between a menu and its trigger, in pixels: ui-sdk positions the panel itself.
    private const int DefaultSideOffset = 8;

    public static void RenderContent(
        TagHelperOutput output,
        MenuSide side,
        MenuAlign align,
        bool isSubmenu = false,
        int? sideOffset = null
    )
    {
        output.TagName = isSubmenu ? "ui-menu-sub-content" : "ui-menu-content";
        output.TagMode = TagMode.StartTagAndEndTag;

        // Closed until the script upgrades it; ui-sdk owns the attribute from then on
        output.Attributes.SetAttribute("hidden", "");
        output.Attributes.SetAttribute("side", side.GetDataAttributeText());
        output.Attributes.SetAttribute("align", align.GetDataAttributeText());
        if (!isSubmenu)
        {
            output.Attributes.SetAttribute(
                "side-offset",
                (sideOffset ?? DefaultSideOffset).ToString(CultureInfo.InvariantCulture)
            );
        }

        output.Attributes.SetAttribute(
            "class",
            StellarAdminTagHelperBase.JoinCssClasses(
                isSubmenu ? "sa-menu-sub-content" : "sa-menu-content",
                output.GetUserSuppliedClass()
            )
        );
    }

    public static void RenderRadioItem(
        TagHelperOutput output,
        string? value,
        bool? closeOnSelect,
        bool? disabled
    )
    {
        output.TagName = "ui-menu-radio-item";
        output.TagMode = TagMode.StartTagAndEndTag;

        if (value != null)
        {
            output.Attributes.SetAttribute("value", value);
        }

        if (closeOnSelect.HasValue)
        {
            output.Attributes.SetAttribute(
                "close-on-select",
                closeOnSelect.Value ? "true" : "false"
            );
        }

        if (disabled == true)
        {
            output.Attributes.SetAttribute("disabled", "");
        }

        output.Attributes.SetAttribute(
            "class",
            StellarAdminTagHelperBase.JoinCssClasses(
                "sa-menu-radio-item",
                output.GetUserSuppliedClass()
            )
        );
    }

    // The check mark that shows when a checkbox or radio item is checked
    public static TagBuilder ItemIndicator(IconOptions iconOptions)
    {
        var indicator = new TagBuilder("ui-menu-item-indicator");
        indicator.Attributes["class"] = "sa-menu-item-indicator";
        indicator.InnerHtml.AppendHtml(
            iconOptions.RenderIcon(SemanticIconRole.MenuItemSelected, ("class", "size-4"))
        );

        return indicator;
    }

    // The rich text editor's key hints; menu items show theirs through ui-sdk's shortcut attribute
    public static void RenderShortcut(TagHelperOutput output)
    {
        output.TagName = "span";
        output.TagMode = TagMode.StartTagAndEndTag;

        output.Attributes.SetAttribute("data-slot", "menu-shortcut");
        output.Attributes.SetAttribute(
            "class",
            StellarAdminTagHelperBase.JoinCssClasses(
                "sa-menu-shortcut",
                output.GetUserSuppliedClass()
            )
        );
    }

    public static void RenderSeparator(TagHelperOutput output)
    {
        output.TagName = "ui-menu-separator";
        output.TagMode = TagMode.StartTagAndEndTag;

        output.Attributes.SetAttribute(
            "class",
            StellarAdminTagHelperBase.JoinCssClasses(
                "sa-menu-separator",
                output.GetUserSuppliedClass()
            )
        );
    }
}
