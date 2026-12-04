using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Wraps the button that opens and closes a popover.
/// </summary>
/// <remarks>
///     Inside an <c>&lt;sa-popover&gt;</c> it needs no <c>for</c>; elsewhere on the page, set
///     <c>for</c> to the popover's <c>id</c>. Put a single button inside it, such as an
///     <c>&lt;sa-button&gt;</c>.
/// </remarks>
[HtmlTargetElement("sa-popover-trigger")]
public sealed class PopoverTriggerTagHelper : StellarAdminTagHelperBase
{
    /// <summary>
    ///     Gets or sets a value that indicates whether the trigger can't open its popover.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the trigger is disabled; otherwise, <see langword="false" />.
    ///     The default is <see langword="false" />.
    /// </value>
    [HtmlAttributeName("disabled")]
    public bool? Disabled { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether a disabled trigger stays in the tab order
    ///     using <c>aria-disabled</c>.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> to keep a disabled trigger focusable; otherwise,
    ///     <see langword="false" />. The default is <see langword="false" />.
    /// </value>
    [HtmlAttributeName("focusable-when-disabled")]
    public bool? FocusableWhenDisabled { get; set; }

    /// <summary>
    ///     Gets or sets the <c>id</c> of the <c>&lt;sa-popover&gt;</c> that the trigger opens from
    ///     outside it.
    /// </summary>
    [HtmlAttributeName("for")]
    public string? For { get; set; }

    /// <summary>
    ///     Gets or sets a keyboard shortcut that toggles the popover from anywhere on the page,
    ///     such as <c>mod+i</c>.
    /// </summary>
    /// <value>
    ///     The keys, where <c>mod</c> is Command on Apple platforms and Control elsewhere. The
    ///     default is no shortcut.
    /// </value>
    [HtmlAttributeName("shortcut")]
    public string? Shortcut { get; set; }

    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-popover-trigger";
        output.TagMode = TagMode.StartTagAndEndTag;

        if (!string.IsNullOrEmpty(For))
        {
            output.Attributes.SetAttribute("for", For);
        }

        if (!string.IsNullOrEmpty(Shortcut))
        {
            output.Attributes.SetAttribute("shortcut", Shortcut);
        }

        if (Disabled == true)
        {
            output.Attributes.SetAttribute("disabled", "");
        }

        if (FocusableWhenDisabled == true)
        {
            output.Attributes.SetAttribute("focusable-when-disabled", "");
        }

        return Task.CompletedTask;
    }
}
