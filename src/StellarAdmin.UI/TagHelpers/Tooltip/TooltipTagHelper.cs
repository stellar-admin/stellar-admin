using System.Globalization;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders a small hint that appears when the pointer rests on or keyboard focus reaches its
///     trigger.
/// </summary>
/// <remarks>
///     Put an <c>&lt;sa-tooltip-trigger&gt;</c> around the trigger element and an
///     <c>&lt;sa-tooltip-content&gt;</c> with the hint inside it. A trigger elsewhere on the page
///     opens it with <c>for</c> set to the tooltip's <c>id</c>.
/// </remarks>
[HtmlTargetElement("sa-tooltip")]
public sealed class TooltipTagHelper : StellarAdminTagHelperBase
{
    /// <summary>
    ///     Gets or sets how long the tooltip stays open after the pointer leaves the trigger and
    ///     content.
    /// </summary>
    /// <value>
    ///     The delay in milliseconds. The default is 0.
    /// </value>
    [HtmlAttributeName("close-delay")]
    public int? CloseDelay { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether pressing the trigger closes the tooltip.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> to close the tooltip when the trigger is pressed;
    ///     <see langword="false" /> to keep it open (for example, a copy button whose hint updates
    ///     to "Copied"). The default is <see langword="true" />.
    /// </value>
    [HtmlAttributeName("close-on-press")]
    public bool? CloseOnPress { get; set; }

    /// <summary>
    ///     Gets or sets a CSS selector for the element that hosts the tooltip's content instead of
    ///     rendering it in place.
    /// </summary>
    [HtmlAttributeName("container")]
    public string? Container { get; set; }

    /// <summary>
    ///     Gets or sets how long the pointer rests on the trigger before the tooltip opens.
    /// </summary>
    /// <value>
    ///     The delay in milliseconds. The default is 600.
    /// </value>
    [HtmlAttributeName("delay")]
    public int? Delay { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether the tooltip is prevented from opening while
    ///     its trigger keeps working.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> to disable the tooltip; otherwise, <see langword="false" />. The
    ///     default is <see langword="false" />.
    /// </value>
    [HtmlAttributeName("disabled")]
    public bool? Disabled { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether the tooltip starts open.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the tooltip starts open; otherwise, <see langword="false" />.
    ///     The default is <see langword="false" />.
    /// </value>
    [HtmlAttributeName("open")]
    public bool? Open { get; set; }

    /// <summary>
    ///     Gets or sets the keyboard shortcut of the trigger's action, such as <c>mod+s</c>, as a
    ///     hint.
    /// </summary>
    /// <value>
    ///     The keys, where <c>mod</c> is Command on Apple platforms and Control elsewhere. Shown by
    ///     an <c>&lt;sa-tooltip-shortcut&gt;</c> inside the content and added to the trigger as
    ///     <c>aria-keyshortcuts</c>. The tooltip doesn't bind the keys itself.
    /// </value>
    [HtmlAttributeName("shortcut")]
    public string? Shortcut { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether pressing the trigger opens and closes the
    ///     tooltip, so touch screens can show it too.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> for an info button whose only job is showing the hint;
    ///     otherwise, <see langword="false" />. The default is <see langword="false" />.
    /// </value>
    [HtmlAttributeName("toggleable")]
    public bool? Toggleable { get; set; }

    /// <summary>
    ///     Gets or sets whether the tooltip names its trigger or describes it for screen readers.
    /// </summary>
    /// <value>
    ///     One of the enumeration values. When omitted, the tooltip names a trigger without a name
    ///     of its own (such as an icon-only button) and describes any other.
    /// </value>
    [HtmlAttributeName("type")]
    public TooltipType? Type { get; set; }

    /// <summary>
    ///     Gets or sets the context of the executing view.
    /// </summary>
    [HtmlAttributeNotBound]
    [ViewContext]
    public ViewContext? ViewContext { get; set; }

    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-tooltip";
        output.TagMode = TagMode.StartTagAndEndTag;

        if (Open == true)
        {
            output.Attributes.SetAttribute("open", "");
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

        if (Disabled == true)
        {
            output.Attributes.SetAttribute("disabled", "");
        }

        if (Toggleable == true)
        {
            output.Attributes.SetAttribute("toggleable", "");
        }

        if (CloseOnPress.HasValue)
        {
            output.Attributes.SetAttribute("close-on-press", CloseOnPress.Value ? "true" : "false");
        }

        if (Type.HasValue)
        {
            output.Attributes.SetAttribute("type", Type.Value.GetDataAttributeText());
        }

        if (!string.IsNullOrEmpty(Shortcut))
        {
            output.Attributes.SetAttribute("shortcut", Shortcut);
        }

        if (!string.IsNullOrEmpty(Container))
        {
            output.Attributes.SetAttribute("container", Container);
        }

        ModuleScript.AppendOnce(output, ViewContext, "tooltip.js");

        return Task.CompletedTask;
    }
}
