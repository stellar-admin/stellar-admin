using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders the icon of a command menu item.
/// </summary>
/// <remarks>
///     Place an <c>&lt;sa-icon&gt;</c> inside it. Items without an icon line up with the items
///     that have one.
/// </remarks>
[HtmlTargetElement("sa-command-item-icon")]
public sealed class CommandItemIconTagHelper : StellarAdminTagHelperBase
{
    /// <summary>
    ///     Gets or sets a value that indicates whether the icon flips horizontally in
    ///     right-to-left text.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> for icons that point a way, such as arrows and chevrons;
    ///     otherwise, <see langword="false" />. The default is <see langword="false" />.
    /// </value>
    [HtmlAttributeName("mirror")]
    public bool? Mirror { get; set; }

    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-command-item-icon";
        output.TagMode = TagMode.StartTagAndEndTag;

        if (Mirror == true)
        {
            output.Attributes.SetAttribute("mirror", "");
        }

        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-command-item-icon", output.GetUserSuppliedClass())
        );

        return Task.CompletedTask;
    }
}
