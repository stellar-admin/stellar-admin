using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders the scrolling area of a message scroller, which holds the transcript.
/// </summary>
/// <remarks>
///     When the viewport overflows and holds nothing focusable, <c>ui-scroll-area-viewport</c>
///     makes it a tab stop so keyboard users can scroll it. Its accessible name is "Messages"
///     unless the element sets <c>aria-label</c> or <c>aria-labelledby</c>.
/// </remarks>
[HtmlTargetElement("sa-message-scroller-viewport")]
public sealed class MessageScrollerViewportTagHelper : StellarAdminTagHelperBase
{
    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-scroll-area-viewport";
        output.TagMode = TagMode.StartTagAndEndTag;

        output.Attributes.SetAttribute("data-slot", "scroll-area-viewport");

        if (!output.Attributes.ContainsName("role"))
        {
            output.Attributes.SetAttribute("role", "region");
        }

        if (
            !output.Attributes.ContainsName("aria-label")
            && !output.Attributes.ContainsName("aria-labelledby")
        )
        {
            output.Attributes.SetAttribute("aria-label", "Messages");
        }

        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-message-scroller-viewport", output.GetUserSuppliedClass())
        );

        return Task.CompletedTask;
    }
}
