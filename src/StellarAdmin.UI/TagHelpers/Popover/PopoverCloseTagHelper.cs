using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Wraps a button or link inside a popover that closes it.
/// </summary>
/// <remarks>
///     Put a single button or link inside it, such as an <c>&lt;sa-button&gt;</c>.
/// </remarks>
[HtmlTargetElement("sa-popover-close")]
public sealed class PopoverCloseTagHelper : StellarAdminTagHelperBase
{
    /// <summary>
    ///     Gets or sets the <c>id</c> of the <c>&lt;sa-popover&gt;</c> to close, when placed
    ///     outside it.
    /// </summary>
    [HtmlAttributeName("for")]
    public string? For { get; set; }

    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-popover-close";
        output.TagMode = TagMode.StartTagAndEndTag;

        if (!string.IsNullOrEmpty(For))
        {
            output.Attributes.SetAttribute("for", For);
        }

        return Task.CompletedTask;
    }
}
