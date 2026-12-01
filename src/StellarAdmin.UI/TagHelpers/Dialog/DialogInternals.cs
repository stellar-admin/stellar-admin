using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

internal static class DialogInternals
{
    // Dialog and Alert Dialog: the author's tag renders ui-sdk's root, which carries the id, so a
    // trigger inside it needs no for and one elsewhere opens it with for="id"
    public static void RenderDialogRoot(TagHelperOutput output, string prefix)
    {
        output.TagName = $"ui-{prefix}";
        output.TagMode = TagMode.StartTagAndEndTag;
    }

    public static void RenderContent(TagHelperOutput output, string prefix, string contentClass)
    {
        output.TagName = $"ui-{prefix}-content";
        output.TagMode = TagMode.StartTagAndEndTag;

        // Closed until the script upgrades it; ui-sdk owns the attribute from then on
        output.Attributes.SetAttribute("hidden", "");
        output.Attributes.SetAttribute(
            "class",
            StellarAdminTagHelperBase.JoinCssClasses(contentClass, output.GetUserSuppliedClass())
        );
    }

    // Sheet: still renders the content with the root and backdrop around it, until its own pass
    public static TagBuilder RenderRoot(
        TagHelperOutput output,
        string prefix,
        string contentClass,
        string? id
    )
    {
        var root = new TagBuilder($"ui-{prefix}");
        if (!string.IsNullOrEmpty(id))
        {
            root.Attributes["id"] = id;
        }

        output.Attributes.RemoveAll("id");

        output.TagName = $"ui-{prefix}-content";
        output.TagMode = TagMode.StartTagAndEndTag;

        // Closed until the script upgrades it; ui-sdk owns the attribute from then on
        output.Attributes.SetAttribute("hidden", "");
        output.Attributes.SetAttribute(
            "class",
            StellarAdminTagHelperBase.JoinCssClasses(contentClass, output.GetUserSuppliedClass())
        );

        return root;
    }

    public static void Wrap(TagHelperOutput output, TagBuilder root, string prefix)
    {
        output.PreElement.AppendHtml(root.RenderStartTag());
        output.PreElement.AppendHtml(
            $"<ui-{prefix}-backdrop class=\"sa-dialog-overlay\" hidden></ui-{prefix}-backdrop>"
        );
        output.PostElement.AppendHtml(root.RenderEndTag());
    }

    // Triggers and close parts wrap the author's button, which ui-sdk binds to
    public static void RenderWrapper(TagHelperOutput output, string tagName)
    {
        output.TagName = tagName;
        output.TagMode = TagMode.StartTagAndEndTag;
    }
}
