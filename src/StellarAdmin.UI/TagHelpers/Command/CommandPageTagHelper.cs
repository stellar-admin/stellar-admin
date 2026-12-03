using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders a page of a command menu, which shows its items in place of the others.
/// </summary>
/// <remarks>
///     Place the pages in the <c>&lt;sa-command-list&gt;</c>. An item whose <c>page</c> matches a
///     page's <c>value</c> opens it, and Backspace in the empty search goes back.
/// </remarks>
[HtmlTargetElement("sa-command-page")]
public sealed class CommandPageTagHelper : StellarAdminTagHelperBase
{
    /// <summary>
    ///     Gets or sets the name that an item's <c>page</c> opens.
    /// </summary>
    /// <value>
    ///     The page's name. Leave it out for the first page.
    /// </value>
    [HtmlAttributeName("value")]
    public string? Value { get; set; }

    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-command-page";
        output.TagMode = TagMode.StartTagAndEndTag;

        if (!string.IsNullOrEmpty(Value))
        {
            output.Attributes.SetAttribute("value", Value);
        }

        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-command-page", output.GetUserSuppliedClass())
        );

        return Task.CompletedTask;
    }
}
