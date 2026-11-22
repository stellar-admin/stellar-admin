using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders a modal dialog that asks the user to confirm an important action.
/// </summary>
/// <remarks>
///     Open it with an <c>&lt;sa-alert-dialog-trigger&gt;</c> whose <c>for</c> names the dialog's
///     <c>id</c>, or from script with the dialog element's <c>open</c> property or
///     <c>api.open()</c>. Pressing Esc closes it, but clicking outside it doesn't. Requires
///     <c>stellar-admin.js</c>.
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

    /// <summary>
    ///     Gets or sets the size of the dialog.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the size. The default is
    ///     <see cref="AlertDialogSize.Default" />.
    /// </value>
    [HtmlAttributeName("size")]
    public AlertDialogSize? Size { get; set; }

    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var effectiveSize = Size ?? AlertDialogSize.Default;

        var root = DialogInternals.RenderRoot(
            output,
            "alert-dialog",
            "sa-alert-dialog-content",
            output.Attributes["id"]?.Value?.ToString()
        );

        if (Dismissible == false)
        {
            root.Attributes["dismissible"] = "false";
        }

        output.Attributes.SetAttribute("data-size", effectiveSize.GetDataAttributeText());

        DialogInternals.Wrap(output, root, "alert-dialog");

        return Task.CompletedTask;
    }
}
