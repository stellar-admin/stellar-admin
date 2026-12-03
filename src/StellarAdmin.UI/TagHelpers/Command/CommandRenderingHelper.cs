using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Razor.TagHelpers;
using StellarAdmin.UI.Icons;

namespace StellarAdmin.UI;

internal static class CommandRenderingHelper
{
    // A plain item is ui-sdk's command item; a link item is the link it binds with as-child
    public static void RenderItem(
        TagHelperOutput output,
        IconOptions iconOptions,
        string? value,
        string? keywords,
        string? label,
        string? page,
        string? shortcut,
        bool? disabled,
        bool? isChecked
    )
    {
        var isLink = output.TagName == "a";
        output.TagMode = TagMode.StartTagAndEndTag;

        var item = new TagBuilder("ui-command-item");
        item.Attributes["as-child"] = "";

        void SetItemAttribute(string name, string attributeValue)
        {
            if (isLink)
            {
                item.Attributes[name] = attributeValue;
            }
            else
            {
                output.Attributes.SetAttribute(name, attributeValue);
            }
        }

        if (!string.IsNullOrEmpty(value))
        {
            SetItemAttribute("value", value);
        }

        if (!string.IsNullOrEmpty(keywords))
        {
            SetItemAttribute("keywords", keywords);
        }

        if (!string.IsNullOrEmpty(label))
        {
            SetItemAttribute("label", label);
        }

        if (!string.IsNullOrEmpty(page))
        {
            SetItemAttribute("page", page);
        }

        if (!string.IsNullOrEmpty(shortcut))
        {
            SetItemAttribute("shortcut", shortcut);
        }

        if (disabled == true)
        {
            SetItemAttribute("disabled", "");
        }

        if (isChecked == true)
        {
            output.Attributes.SetAttribute("data-checked", "true");
        }

        if (isLink)
        {
            output.PreElement.AppendHtml(item.RenderStartTag());
            output.PostElement.AppendHtml(item.RenderEndTag());
        }

        output.Attributes.SetAttribute(
            "class",
            StellarAdminTagHelperBase.JoinCssClasses(
                "sa-command-item",
                output.GetUserSuppliedClass()
            )
        );

        output.PostContent.AppendHtml(
            iconOptions.RenderIcon(
                SemanticIconRole.MenuItemSelected,
                ("class", "sa-command-item-indicator")
            )
        );
    }
}
