using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders the keyboard shortcut of a popover trigger, formatted for the user's platform.
/// </summary>
/// <remarks>
///     Inside an <c>&lt;sa-popover-trigger&gt;</c>, displays that trigger's <c>shortcut</c> such as
///     <c>⌘I</c> on Apple platforms and <c>Ctrl+I</c> elsewhere.
/// </remarks>
[HtmlTargetElement("sa-popover-shortcut")]
public sealed class PopoverShortcutTagHelper : StellarAdminTagHelperBase
{
    /// <summary>
    ///     Gets or sets the shortcut keys to display, such as <c>mod+i</c>.
    /// </summary>
    /// <value>
    ///     The keys to format. When omitted inside an <c>&lt;sa-popover-trigger&gt;</c>, the
    ///     trigger's <c>shortcut</c> is shown.
    /// </value>
    [HtmlAttributeName("shortcut")]
    public string? Shortcut { get; set; }

    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-popover-shortcut";
        output.TagMode = TagMode.StartTagAndEndTag;

        if (!string.IsNullOrEmpty(Shortcut))
        {
            output.Attributes.SetAttribute("shortcut", Shortcut);
        }

        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-popover-shortcut", output.GetUserSuppliedClass())
        );

        return Task.CompletedTask;
    }
}
