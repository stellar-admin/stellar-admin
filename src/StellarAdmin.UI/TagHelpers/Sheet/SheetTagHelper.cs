using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Options;
using StellarAdmin.UI.Icons;

namespace StellarAdmin.UI;

/// <summary>
///     Renders a panel that slides in from an edge of the screen.
/// </summary>
/// <remarks>
///     Open it with an <c>&lt;sa-sheet-trigger&gt;</c> whose <c>for</c> names the sheet's
///     <c>id</c>, or from script with the sheet element's <c>open</c> property or
///     <c>api.open()</c>. Close it with an <c>&lt;sa-sheet-close&gt;</c>, or a form with
///     <c>method="dialog"</c>. A sheet opened from inside another sheet or dialog stacks above it.
///     Requires <c>stellar-admin.js</c>.
/// </remarks>
[HtmlTargetElement("sa-sheet")]
public sealed class SheetTagHelper : StellarAdminTagHelperBase
{
    private readonly IconOptions _iconOptions;

    /// <summary>
    ///     Initializes a new instance of the <see cref="SheetTagHelper" /> class.
    /// </summary>
    /// <param name="iconOptions">The icon options that supply the close button's icon.</param>
    public SheetTagHelper(IOptions<IconOptions> iconOptions)
    {
        _iconOptions = iconOptions.Value;
    }

    /// <summary>
    ///     Gets or sets a value that indicates whether clicking outside the sheet closes it.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if clicking outside closes the sheet; otherwise,
    ///     <see langword="false" />. The default is <see langword="false" />.
    /// </value>
    [HtmlAttributeName("close-on-outside-press")]
    public bool? CloseOnOutsidePress { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether pressing Esc or clicking outside can close
    ///     the sheet.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the sheet can be dismissed; otherwise,
    ///     <see langword="false" />, and only its close buttons close it. The default is
    ///     <see langword="true" />.
    /// </value>
    [HtmlAttributeName("dismissible")]
    public bool? Dismissible { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether the sheet shows a close button in its corner.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the sheet shows a close button; otherwise,
    ///     <see langword="false" />. The default is <see langword="true" />.
    /// </value>
    [HtmlAttributeName("show-close-button")]
    public bool? ShowCloseButton { get; set; }

    /// <summary>
    ///     Gets or sets the edge of the screen that the sheet slides in from.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the edge. The default is
    ///     <see cref="SheetSide.Right" />.
    /// </value>
    [HtmlAttributeName("side")]
    public SheetSide? Side { get; set; }

    /// <inheritdoc />
    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var effectiveShowCloseButton = ShowCloseButton ?? true;
        var effectiveSide = Side ?? SheetSide.Right;

        var root = DialogInternals.RenderRoot(
            output,
            "dialog",
            "sa-sheet-content",
            output.Attributes["id"]?.Value?.ToString()
        );
        root.Attributes["close-on-outside-press"] = CloseOnOutsidePress == true ? "true" : "false";
        if (Dismissible == false)
        {
            root.Attributes["dismissible"] = "false";
        }

        // Structural styling (including the per-side placement, keyed off data-side) lives in
        // Client/css/components/sheet.css.
        output.Attributes.SetAttribute("data-side", effectiveSide.GetDataAttributeText());
        DialogInternals.Wrap(output, root, "dialog");

        // Add the close button
        if (effectiveShowCloseButton)
        {
            // Render the icon
            var iconOutput = _iconOptions.RenderIcon(SemanticIconRole.Close, ("class", "size-4"));

            // Render the button. Icon-only, so it carries a visually hidden accessible name.
            var closeButtonOutput = new TagHelperOutput(
                "button",
                [
                    new TagHelperAttribute("type", "button"),
                    new TagHelperAttribute("class", "sa-sheet-close"),
                ],
                (_, _) => Task.FromResult<TagHelperContent>(new DefaultTagHelperContent())
            );
            ButtonRenderingHelper.RenderAttributes(
                closeButtonOutput,
                ButtonVariant.Ghost,
                ButtonSize.IconSmall
            );
            closeButtonOutput.Content.AppendHtml(iconOutput);
            closeButtonOutput.Content.AppendHtml("<span class=\"sr-only\">Close</span>");

            output.Content.AppendHtml("<ui-dialog-close>");
            output.Content.AppendHtml(closeButtonOutput);
            output.Content.AppendHtml("</ui-dialog-close>");
        }

        // Add content wrapper
        var contentTagBuilder = new TagBuilder("div");
        contentTagBuilder.Attributes.Add("class", "sa-sheet-body");
        contentTagBuilder.InnerHtml.AppendHtml(await output.GetChildContentAsync());
        output.Content.AppendHtml(contentTagBuilder);
    }
}
