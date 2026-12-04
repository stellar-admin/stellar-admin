using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders a modal window over the page.
/// </summary>
/// <remarks>
///     Put an <c>&lt;sa-dialog-content&gt;</c> inside it with the dialog's content, and an
///     <c>&lt;sa-dialog-trigger&gt;</c> to open it. A trigger elsewhere on the page opens it with
///     <c>for</c> set to the dialog's <c>id</c>. Script can open it with the dialog element's
///     <c>open</c> property or <c>api.open()</c>.
/// </remarks>
[HtmlTargetElement("sa-dialog")]
public sealed class DialogTagHelper : StellarAdminTagHelperBase
{
    /// <summary>
    ///     Gets or sets a value that indicates whether clicking outside the dialog closes it.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if clicking outside closes the dialog; otherwise,
    ///     <see langword="false" />. The default is <see langword="false" />.
    /// </value>
    [HtmlAttributeName("close-on-outside-press")]
    public bool? CloseOnOutsidePress { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether pressing Esc or clicking outside can close
    ///     the dialog.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the dialog can be dismissed; otherwise,
    ///     <see langword="false" />, and only its close buttons close it. The default is
    ///     <see langword="true" />.
    /// </value>
    [HtmlAttributeName("dismissible")]
    public bool? Dismissible { get; set; }

    /// <summary>
    ///     Gets or sets the context of the executing view.
    /// </summary>
    [HtmlAttributeNotBound]
    [ViewContext]
    public ViewContext? ViewContext { get; set; }

    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        DialogInternals.RenderDialogRoot(output, "dialog");

        output.Attributes.SetAttribute(
            "close-on-outside-press",
            CloseOnOutsidePress == true ? "true" : "false"
        );
        if (Dismissible == false)
        {
            output.Attributes.SetAttribute("dismissible", "false");
        }

        ModuleScript.AppendOnce(output, ViewContext, "dialog.js");

        return Task.CompletedTask;
    }
}
