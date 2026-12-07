using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders the leading icon of a select option without affecting its accessible name, typeahead,
///     or search text.
/// </summary>
/// <remarks>
///     Place an <c>&lt;sa-icon&gt;</c> inside it. Add <c>&lt;sa-select-value-icon&gt;</c> inside
///     <c>&lt;sa-select-trigger&gt;</c> to display the selected item's icon in the trigger too.
/// </remarks>
[HtmlTargetElement("sa-select-item-icon")]
public sealed class SelectItemIconTagHelper : StellarAdminTagHelperBase
{
    /// <summary>
    ///     Gets or sets a value that indicates whether the icon flips horizontally in right-to-left
    ///     text.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> for directional icons such as arrows; otherwise,
    ///     <see langword="false" />. The default is <see langword="false" />.
    /// </value>
    [HtmlAttributeName("mirror")]
    public bool? Mirror { get; set; }

    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-select-item-icon";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("data-slot", "select-item-icon");

        if (Mirror == true)
        {
            output.Attributes.SetAttribute("mirror", "");
        }

        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-select-item-icon", output.GetUserSuppliedClass())
        );

        return Task.CompletedTask;
    }
}
