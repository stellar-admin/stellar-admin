using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders a tooltip's keyboard shortcut hint, formatted for the user's platform.
/// </summary>
/// <remarks>
///     Inside an <c>&lt;sa-tooltip-content&gt;</c>, displays the enclosing
///     <c>&lt;sa-tooltip&gt;</c>'s <c>shortcut</c> such as <c>⌘S</c> on Apple platforms and
///     <c>Ctrl+S</c> elsewhere.
/// </remarks>
[HtmlTargetElement("sa-tooltip-shortcut")]
public sealed class TooltipShortcutTagHelper : StellarAdminTagHelperBase
{
    /// <summary>
    ///     Gets or sets the shortcut keys to display, such as <c>mod+s</c>.
    /// </summary>
    /// <value>
    ///     The keys to format. When omitted, the enclosing <c>&lt;sa-tooltip&gt;</c>'s
    ///     <c>shortcut</c> is shown.
    /// </value>
    [HtmlAttributeName("shortcut")]
    public string? Shortcut { get; set; }

    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-tooltip-shortcut";
        output.TagMode = TagMode.StartTagAndEndTag;

        if (!string.IsNullOrEmpty(Shortcut))
        {
            output.Attributes.SetAttribute("shortcut", Shortcut);
        }

        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-tooltip-shortcut", output.GetUserSuppliedClass())
        );

        return Task.CompletedTask;
    }
}
