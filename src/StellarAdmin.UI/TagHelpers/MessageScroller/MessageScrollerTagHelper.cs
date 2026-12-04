using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders a scrolling frame for a conversation, with its transcript and scroll-to-end button.
/// </summary>
/// <remarks>
///     Put an <c>&lt;sa-message-scroller-viewport&gt;</c> inside it, holding an
///     <c>&lt;sa-message-scroller-content&gt;</c> with the <c>&lt;sa-message-scroller-item&gt;</c>
///     rows, and an optional <c>&lt;sa-message-scroller-button&gt;</c>. Script can scroll it with
///     the element's <c>api</c> (<c>scrollToEnd()</c>, <c>scrollToStart()</c>, <c>isAtEnd()</c>,
///     <c>isAtStart()</c>, <c>isSticking()</c>).
/// </remarks>
[HtmlTargetElement("sa-message-scroller")]
public sealed class MessageScrollerTagHelper : StellarAdminTagHelperBase
{
    /// <summary>
    ///     Gets or sets a value that indicates whether the transcript starts at the end and
    ///     follows new messages as content grows.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> to start at the bottom and keep the newest message in view
    ///     until the reader scrolls away, re-sticking when they return; <see langword="false" />
    ///     to start at the top without following. The default is <see langword="true" />.
    /// </value>
    [HtmlAttributeName("stick-to-end")]
    public bool? StickToEnd { get; set; }

    /// <summary>
    ///     Gets or sets the context of the executing view.
    /// </summary>
    [HtmlAttributeNotBound]
    [ViewContext]
    public ViewContext? ViewContext { get; set; }

    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var effectiveStickToEnd = StickToEnd ?? true;

        output.TagName = "ui-scroll-area";
        output.TagMode = TagMode.StartTagAndEndTag;

        output.Attributes.SetAttribute("data-slot", "scroll-area");
        if (effectiveStickToEnd)
        {
            output.Attributes.SetAttribute("stick-to-end", "");
        }

        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-message-scroller", output.GetUserSuppliedClass())
        );

        ModuleScript.AppendOnce(output, ViewContext, "message-scroller.js");

        return Task.CompletedTask;
    }
}
