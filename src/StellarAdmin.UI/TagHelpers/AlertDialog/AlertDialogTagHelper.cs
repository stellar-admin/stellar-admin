using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders a modal dialog that asks the user to confirm an important action.
/// </summary>
/// <remarks>
///     Put an <c>&lt;sa-alert-dialog-content&gt;</c> inside it with the dialog's content, and an
///     <c>&lt;sa-alert-dialog-trigger&gt;</c> to open it. A trigger elsewhere on the page opens it
///     with <c>for</c> set to the dialog's <c>id</c>. Script can open it with the dialog element's
///     <c>open</c> property or <c>api.open()</c>. Pressing Esc closes it, but clicking outside it
///     doesn't. Requires <c>stellar-admin.js</c>.
/// </remarks>
[HtmlTargetElement("sa-alert-dialog")]
public sealed class AlertDialogTagHelper : StellarAdminTagHelperBase
{
    /// <summary>
    ///     Gets or sets a value that indicates whether pressing Esc can close the dialog.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if Esc closes the dialog; otherwise, <see langword="false" />,
    ///     and only its buttons close it. The default is <see langword="true" />.
    /// </value>
    [HtmlAttributeName("dismissible")]
    public bool? Dismissible { get; set; }

    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        DialogInternals.RenderDialogRoot(output, "alert-dialog");

        if (Dismissible == false)
        {
            output.Attributes.SetAttribute("dismissible", "false");
        }

        return Task.CompletedTask;
    }
}
