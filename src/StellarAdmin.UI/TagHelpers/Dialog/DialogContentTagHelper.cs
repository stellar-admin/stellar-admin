using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders the window of a dialog, which holds its header, content and footer.
/// </summary>
[HtmlTargetElement("sa-dialog-content")]
public sealed class DialogContentTagHelper : StellarAdminTagHelperBase
{
    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        DialogInternals.RenderContent(output, "dialog", "sa-dialog-content");

        return Task.CompletedTask;
    }
}
