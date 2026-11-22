using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders a modal window over the page.
/// </summary>
/// <remarks>
///     Open it with an <c>&lt;sa-dialog-trigger&gt;</c> whose <c>for</c> names the dialog's
///     <c>id</c>, or from script with the dialog element's <c>open</c> property or
///     <c>api.open()</c>. Close it with an <c>&lt;sa-dialog-close&gt;</c>, or a form with
///     <c>method="dialog"</c>. Requires <c>stellar-admin.js</c>.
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

    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var root = DialogInternals.RenderRoot(
            output,
            "dialog",
            "sa-dialog-content",
            output.Attributes["id"]?.Value?.ToString()
        );

        root.Attributes["close-on-outside-press"] = CloseOnOutsidePress == true ? "true" : "false";
        if (Dismissible == false)
        {
            root.Attributes["dismissible"] = "false";
        }

        DialogInternals.Wrap(output, root, "dialog");

        return Task.CompletedTask;
    }
}
