using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Wraps the button that opens an alert dialog.
/// </summary>
/// <remarks>
///     Inside the dialog it needs no <c>for</c>; elsewhere on the page, set <c>for</c> to the
///     dialog's <c>id</c>. Put a single button inside it, such as an <c>&lt;sa-button&gt;</c>.
/// </remarks>
[HtmlTargetElement("sa-alert-dialog-trigger")]
public sealed class AlertDialogTriggerTagHelper : StellarAdminTagHelperBase
{
    /// <summary>
    ///     Gets or sets the id of the alert dialog the trigger opens, when the trigger isn't inside
    ///     it.
    /// </summary>
    [HtmlAttributeName("for")]
    public string? For { get; set; }

    /// <summary>
    ///     Gets or sets a keyboard shortcut that opens the dialog, such as <c>mod+k</c>.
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
        DialogInternals.RenderWrapper(output, "ui-alert-dialog-trigger");
        if (!string.IsNullOrEmpty(For))
        {
            output.Attributes.SetAttribute("for", For);
        }

        if (!string.IsNullOrEmpty(Shortcut))
        {
            output.Attributes.SetAttribute("shortcut", Shortcut);
        }

        return Task.CompletedTask;
    }
}
