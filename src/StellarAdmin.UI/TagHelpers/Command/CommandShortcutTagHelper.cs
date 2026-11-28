using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders the keyboard shortcut of a command menu item, at the item's end.
/// </summary>
/// <remarks>
///     Shows the item's <c>shortcut</c> in the keys of the user's platform, such as <c>⌘P</c> on
///     Apple platforms and <c>Ctrl+P</c> elsewhere.
/// </remarks>
[HtmlTargetElement("sa-command-shortcut")]
public sealed class CommandShortcutTagHelper : StellarAdminTagHelperBase
{
    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-command-shortcut";
        output.TagMode = TagMode.StartTagAndEndTag;

        output.Attributes.SetAttribute("data-slot", "command-shortcut");
        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-command-shortcut", output.GetUserSuppliedClass())
        );

        return Task.CompletedTask;
    }
}
