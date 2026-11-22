using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Wraps a button inside a sheet that closes it.
/// </summary>
/// <remarks>
///     Put a single button inside it, such as an <c>&lt;sa-button&gt;</c>.
/// </remarks>
[HtmlTargetElement("sa-sheet-close")]
public sealed class SheetCloseTagHelper : StellarAdminTagHelperBase
{
    /// <summary>
    ///     Gets or sets the sheet's return value when this button closes it.
    /// </summary>
    /// <value>
    ///     The value that the <c>openchange</c> event and <c>api.open()</c> report as
    ///     <c>returnValue</c>. The default is no value.
    /// </value>
    [HtmlAttributeName("value")]
    public string? Value { get; set; }

    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        DialogInternals.RenderWrapper(output, "ui-dialog-close");
        if (Value != null)
        {
            output.Attributes.SetAttribute("value", Value);
        }

        return Task.CompletedTask;
    }
}
