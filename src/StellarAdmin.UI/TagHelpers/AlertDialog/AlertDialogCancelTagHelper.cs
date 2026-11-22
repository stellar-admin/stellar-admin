using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders the button that cancels an alert dialog.
/// </summary>
/// <remarks>
///     The button closes the dialog with the return value <c>cancel</c>, unless it sets its own
///     <c>value</c>.
/// </remarks>
[HtmlTargetElement("sa-alert-dialog-cancel")]
public sealed class AlertDialogCancelTagHelper : StellarAdminTagHelperBase
{
    /// <summary>
    ///     Gets or sets the visual style of the button.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the style. The default is
    ///     <see cref="ButtonVariant.Outline" />.
    /// </value>
    [HtmlAttributeName("variant")]
    public ButtonVariant? Variant { get; set; }

    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var effectiveVariant = Variant ?? ButtonVariant.Outline;

        output.TagName = "button";
        output.TagMode = TagMode.StartTagAndEndTag;

        output.Attributes.SetAttribute("type", "button");
        if (!output.Attributes.ContainsName("value"))
        {
            output.Attributes.SetAttribute("value", "cancel");
        }

        // ui-sdk's close part closes the dialog with the button's value as its return value
        var close = new TagBuilder("ui-alert-dialog-close");
        close.Attributes["value"] = output.Attributes["value"].Value?.ToString() ?? "cancel";
        output.PreElement.AppendHtml(close.RenderStartTag());
        output.PostElement.AppendHtml(close.RenderEndTag());

        // Override Button's data-slot and fold in the alert-dialog-cancel token
        // *after* the button classes (RenderAttributes folds GetUserSuppliedClass last).
        output.Attributes.SetAttribute("data-slot", "alert-dialog-cancel");
        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-alert-dialog-cancel", output.GetUserSuppliedClass())
        );

        ButtonRenderingHelper.RenderAttributes(output, effectiveVariant, ButtonSize.Default);

        return Task.CompletedTask;
    }
}
