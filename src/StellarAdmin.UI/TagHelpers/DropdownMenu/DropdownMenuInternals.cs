using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Razor.TagHelpers;
using StellarAdmin.UI.Icons;

namespace StellarAdmin.UI;

/// <summary>
///     Shared helpers for the Dropdown Menu family: content, item, indicator, shortcut and
///     separator rendering, also used by components that draw a menu of their own.
/// </summary>
/// <remarks>
///     The parts render ui-sdk's <c>ui-menu-*</c> elements, which write their own roles, ARIA
///     state and <c>data-slot</c>; the styles target the <c>sa-dropdown-menu-*</c> classes.
/// </remarks>
internal static class DropdownMenuInternals
{
    // The gap between a menu and its trigger, in pixels: ui-sdk positions the panel itself.
    private const string SideOffset = "8";

    // Plain and link items: ui-sdk binds the item to the native button or link inside it
    public static void RenderItem(
        TagHelperOutput output,
        DropdownMenuItemVariant? variant,
        bool? inset,
        bool? closeOnClick,
        bool? disabled
    )
    {
        var item = new TagBuilder("ui-menu-item");
        item.Attributes["as-child"] = "";
        if (variant == DropdownMenuItemVariant.Destructive)
        {
            item.Attributes["destructive"] = "";
        }

        if (closeOnClick.HasValue)
        {
            item.Attributes["close-on-select"] = closeOnClick.Value ? "true" : "false";
        }

        if (disabled == true)
        {
            item.Attributes["disabled"] = "";
        }

        output.PreElement.AppendHtml(item.RenderStartTag());
        output.PostElement.AppendHtml(item.RenderEndTag());

        output.Attributes.SetAttribute(
            "data-variant",
            (variant ?? DropdownMenuItemVariant.Default).GetDataAttributeText()
        );
        if (inset == true)
        {
            output.Attributes.SetAttribute("data-inset", "true");
        }

        output.Attributes.SetAttribute(
            "class",
            StellarAdminTagHelperBase.JoinCssClasses(
                "sa-dropdown-menu-item",
                output.GetUserSuppliedClass()
            )
        );
    }

    public static void RenderContent(
        TagHelperOutput output,
        DropdownMenuSide side,
        DropdownMenuAlign align,
        bool isSubmenu = false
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
            output.Attributes.SetAttribute("side-offset", SideOffset);
        }

        output.Attributes.SetAttribute(
            "class",
            StellarAdminTagHelperBase.JoinCssClasses(
                isSubmenu ? "sa-dropdown-menu-sub-content" : "sa-dropdown-menu-content",
                output.GetUserSuppliedClass()
            )
        );
    }

    public static void RenderRadioItem(
        TagHelperOutput output,
        string? value,
        bool? closeOnClick,
        bool? disabled
    )
    {
        output.TagName = "ui-menu-radio-item";
        output.TagMode = TagMode.StartTagAndEndTag;

        if (value != null)
        {
            output.Attributes.SetAttribute("value", value);
        }

        if (closeOnClick.HasValue)
        {
            output.Attributes.SetAttribute(
                "close-on-select",
                closeOnClick.Value ? "true" : "false"
            );
        }

        if (disabled == true)
        {
            output.Attributes.SetAttribute("disabled", "");
        }

        output.Attributes.SetAttribute(
            "class",
            StellarAdminTagHelperBase.JoinCssClasses(
                "sa-dropdown-menu-radio-item",
                output.GetUserSuppliedClass()
            )
        );
    }

    // The check mark that shows when a checkbox or radio item is checked
    public static TagBuilder ItemIndicator(IconOptions iconOptions)
    {
        var indicator = new TagBuilder("ui-menu-item-indicator");
        indicator.Attributes["class"] = "sa-dropdown-menu-item-indicator";
        indicator.InnerHtml.AppendHtml(
            iconOptions.RenderIcon(SemanticIconRole.MenuItemSelected, ("class", "size-4"))
        );

        return indicator;
    }

    public static void RenderShortcut(TagHelperOutput output)
    {
        output.TagName = "span";
        output.TagMode = TagMode.StartTagAndEndTag;

        output.Attributes.SetAttribute("data-slot", "dropdown-menu-shortcut");
        output.Attributes.SetAttribute(
            "class",
            StellarAdminTagHelperBase.JoinCssClasses(
                "sa-dropdown-menu-shortcut",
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
                "sa-dropdown-menu-separator",
                output.GetUserSuppliedClass()
            )
        );
    }
}
