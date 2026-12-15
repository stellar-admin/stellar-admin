using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Wraps a button inside an alert dialog that closes it.
/// </summary>
/// <remarks>
///     Put a single button inside it, such as an <c>&lt;sa-button&gt;</c>. Set <c>value</c> to
///     <c>confirm</c> on the close part of the button that confirms.
/// </remarks>
[HtmlTargetElement("sa-alert-dialog-close")]
public sealed class AlertDialogCloseTagHelper : StellarAdminTagHelperBase
{
    /// <summary>
    ///     Gets or sets a value that indicates whether the dialog waits for an action before it
    ///     closes.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if pressing the button raises a non-bubbling <c>action</c>
    ///     event on this part, and the dialog stays open until the promise passed to
    ///     <c>event.detail.waitUntil()</c> resolves; otherwise, <see langword="false" />. While
    ///     the promise is pending, the part has <c>data-pending</c> and nothing else closes the
    ///     dialog. A rejected promise keeps the dialog open. The default is
    ///     <see langword="false" />.
    /// </value>
    [HtmlAttributeName("action")]
    public bool? Action { get; set; }

    /// <summary>
    ///     Gets or sets the dialog's return value when this button closes it.
    /// </summary>
    /// <value>
    ///     The value that the <c>openchange</c> event and <c>api.open()</c> report as
    ///     <c>returnValue</c>. <c>alertDialog().confirmAsync()</c> resolves to <c>true</c> for
    ///     any value other than <c>cancel</c>. The default is no value.
    /// </value>
    [HtmlAttributeName("value")]
    public string? Value { get; set; }

    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        DialogInternals.RenderWrapper(output, "ui-alert-dialog-close");
        if (Action == true)
        {
            output.Attributes.SetAttribute(new TagHelperAttribute("action"));
        }

        if (Value != null)
        {
            output.Attributes.SetAttribute("value", Value);
        }

        return Task.CompletedTask;
    }
}
