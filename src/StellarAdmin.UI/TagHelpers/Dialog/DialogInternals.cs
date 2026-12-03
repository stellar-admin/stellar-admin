using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

internal static class DialogInternals
{
    // Dialog, Alert Dialog and Sheet: the author's tag renders ui-sdk's root, which carries the id, so a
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

    // Triggers and close parts wrap the author's button, which ui-sdk binds to
    public static void RenderWrapper(TagHelperOutput output, string tagName)
    {
        output.TagName = tagName;
        output.TagMode = TagMode.StartTagAndEndTag;
    }
}
