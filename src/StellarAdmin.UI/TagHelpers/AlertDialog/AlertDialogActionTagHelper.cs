using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders the button that confirms an alert dialog.
/// </summary>
/// <remarks>
///     The button closes the dialog with the return value <c>confirm</c>, unless it sets its own
///     <c>value</c>. Set <c>type="submit"</c> to make it submit the form it's in instead, such
///     as a form that posts the action.
/// </remarks>
[HtmlTargetElement("sa-alert-dialog-action")]
public sealed class AlertDialogActionTagHelper : StellarAdminTagHelperBase
{
    /// <summary>
    ///     Gets or sets the visual style of the button.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the style. The default is
    ///     <see cref="ButtonVariant.Default" />.
    /// </value>
    [HtmlAttributeName("variant")]
    public ButtonVariant? Variant { get; set; }

    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var effectiveVariant = Variant ?? ButtonVariant.Default;

        output.TagName = "button";
        output.TagMode = TagMode.StartTagAndEndTag;

        // An explicit submit button posts its form, so it isn't a close part: ui-sdk would make
        // a close part's button type="button"
        var submits = output.Attributes["type"]?.Value?.ToString() == "submit";
        output.Attributes.SetAttribute("type", submits ? "submit" : "button");
        if (!output.Attributes.ContainsName("value"))
        {
            output.Attributes.SetAttribute("value", "confirm");
        }

        if (!submits)
        {
            // ui-sdk's close part closes the dialog with the button's value as its return value
            var close = new TagBuilder("ui-alert-dialog-close");
            close.Attributes["value"] = output.Attributes["value"].Value?.ToString() ?? "confirm";
            output.PreElement.AppendHtml(close.RenderStartTag());
            output.PostElement.AppendHtml(close.RenderEndTag());
        }

        // Override Button's data-slot and fold in the alert-dialog-action token
        // *after* the button classes (RenderAttributes folds GetUserSuppliedClass last).
        output.Attributes.SetAttribute("data-slot", "alert-dialog-action");
        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-alert-dialog-action", output.GetUserSuppliedClass())
        );

        ButtonRenderingHelper.RenderAttributes(output, effectiveVariant, ButtonSize.Default);

        return Task.CompletedTask;
    }
}
