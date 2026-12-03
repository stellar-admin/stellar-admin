using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders the title of an alert dialog.
/// </summary>
[HtmlTargetElement("sa-alert-dialog-title")]
public sealed class AlertDialogTitleTagHelper : StellarAdminTagHelperBase
{
    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-alert-dialog-title";
        output.TagMode = TagMode.StartTagAndEndTag;

        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-alert-dialog-title", output.GetUserSuppliedClass())
        );

        return Task.CompletedTask;
    }
}
