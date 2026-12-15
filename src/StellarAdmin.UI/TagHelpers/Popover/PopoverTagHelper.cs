using System.Globalization;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders a floating panel of content anchored to its trigger.
/// </summary>
/// <remarks>
///     Put an <c>&lt;sa-popover-trigger&gt;</c> around the trigger button and an
///     <c>&lt;sa-popover-content&gt;</c> with the panel's content inside it. A trigger elsewhere on
///     the page opens it with <c>for</c> set to the popover's <c>id</c>.
/// </remarks>
[HtmlTargetElement("sa-popover")]
public sealed class PopoverTagHelper : StellarAdminTagHelperBase
{
    /// <summary>
    ///     Gets or sets how long the popover stays open after the pointer leaves the trigger and
    ///     content, when <see cref="OpenOnHover" /> is enabled.
    /// </summary>
    /// <value>
    ///     The delay in milliseconds. The default is 0.
    /// </value>
    [HtmlAttributeName("close-delay")]
    public int? CloseDelay { get; set; }

    /// <summary>
    ///     Gets or sets a CSS selector for the element that hosts the popover's content instead of
    ///     rendering it in place.
    /// </summary>
    [HtmlAttributeName("container")]
    public string? Container { get; set; }

    /// <summary>
    ///     Gets or sets how long the pointer rests on the trigger before the popover opens, when
    ///     <see cref="OpenOnHover" /> is enabled.
    /// </summary>
    /// <value>
    ///     The delay in milliseconds. The default is 300.
    /// </value>
    [HtmlAttributeName("delay")]
    public int? Delay { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether pressing Esc, clicking outside, or moving
    ///     focus out closes the popover.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the popover can be dismissed; otherwise,
    ///     <see langword="false" />, and only the trigger, <c>&lt;sa-popover-close&gt;</c>, or
    ///     script can close it. The default is <see langword="true" />.
    /// </value>
    /// <remarks>
    ///     Raises a <c>dismissattempt</c> event when a dismissal is refused.
    /// </remarks>
    [HtmlAttributeName("dismissible")]
    public bool? Dismissible { get; set; }

    /// <summary>
    ///     Gets or sets how the open popover treats the rest of the page.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the modality. The default is
    ///     <see cref="PopoverModal.NonModal" />.
    /// </value>
    [HtmlAttributeName("modal")]
    public PopoverModal? Modal { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether the popover starts open.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the popover starts open; otherwise, <see langword="false" />.
    ///     The default is <see langword="false" />.
    /// </value>
    [HtmlAttributeName("open")]
    public bool? Open { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether resting the pointer on the trigger opens the
    ///     popover.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> to open on hover as well as click and keyboard press; otherwise,
    ///     <see langword="false" />. The default is <see langword="false" />.
    /// </value>
    [HtmlAttributeName("open-on-hover")]
    public bool? OpenOnHover { get; set; }

    /// <summary>
    ///     Gets or sets how the popover presents its panel.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the presentation. The default is
    ///     <see cref="PopoverPresentation.Popover" />.
    /// </value>
    [HtmlAttributeName("presentation")]
    public PopoverPresentation? Presentation { get; set; }

    /// <summary>
    ///     Gets or sets the context of the executing view.
    /// </summary>
    [HtmlAttributeNotBound]
    [ViewContext]
    public ViewContext? ViewContext { get; set; }

    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-popover";
        output.TagMode = TagMode.StartTagAndEndTag;

        if (Open == true)
        {
            output.Attributes.SetAttribute("open", "");
        }

        if (Modal.HasValue)
        {
            output.Attributes.SetAttribute("modal", Modal.Value.GetDataAttributeText());
        }

        if (Dismissible.HasValue)
        {
            output.Attributes.SetAttribute("dismissible", Dismissible.Value ? "true" : "false");
        }

        if (OpenOnHover == true)
        {
            output.Attributes.SetAttribute("open-on-hover", "");
        }

        if (Delay.HasValue)
        {
            output.Attributes.SetAttribute(
                "delay",
                Delay.Value.ToString(CultureInfo.InvariantCulture)
            );
        }

        if (CloseDelay.HasValue)
        {
            output.Attributes.SetAttribute(
                "close-delay",
                CloseDelay.Value.ToString(CultureInfo.InvariantCulture)
            );
        }

        if (Presentation.HasValue)
        {
            output.Attributes.SetAttribute(
                "presentation",
                Presentation.Value.GetDataAttributeText()
            );
        }

        if (!string.IsNullOrEmpty(Container))
        {
            output.Attributes.SetAttribute("container", Container);
        }

        ModuleScript.AppendOnce(output, ViewContext, "popover.js");

        return Task.CompletedTask;
    }
}
