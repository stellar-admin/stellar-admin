using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Wraps the element that shows a tooltip on hover and keyboard focus.
/// </summary>
/// <remarks>
///     Inside an <c>&lt;sa-tooltip&gt;</c> it needs no <c>for</c>; elsewhere on the page, set
///     <c>for</c> to the tooltip's <c>id</c>. Wrap a single trigger element such as an
///     <c>&lt;sa-button&gt;</c> or <c>&lt;sa-link-button&gt;</c>.
/// </remarks>
[HtmlTargetElement("sa-tooltip-trigger")]
public sealed class TooltipTriggerTagHelper : StellarAdminTagHelperBase
{
    /// <summary>
    ///     Gets or sets the <c>id</c> of the <c>&lt;sa-tooltip&gt;</c> that the trigger shows from
    ///     outside it.
    /// </summary>
    [HtmlAttributeName("for")]
    public string? For { get; set; }

    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-tooltip-trigger";
        output.TagMode = TagMode.StartTagAndEndTag;

        if (!string.IsNullOrEmpty(For))
        {
            output.Attributes.SetAttribute("for", For);
        }

        return Task.CompletedTask;
    }
}
