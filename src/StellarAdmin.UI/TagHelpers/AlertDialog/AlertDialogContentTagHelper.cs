using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders the window of an alert dialog, which holds its header and footer.
/// </summary>
[HtmlTargetElement("sa-alert-dialog-content")]
public sealed class AlertDialogContentTagHelper : StellarAdminTagHelperBase
{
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

        DialogInternals.RenderContent(output, "alert-dialog", "sa-alert-dialog-content");
        output.Attributes.SetAttribute("data-size", effectiveSize.GetDataAttributeText());

        return Task.CompletedTask;
    }
}
