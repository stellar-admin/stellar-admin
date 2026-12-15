using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Options;
using StellarAdmin.UI.Icons;

namespace StellarAdmin.UI;

/// <summary>
///     Renders the panel of a sheet, which holds its header, content and footer.
/// </summary>
[HtmlTargetElement("sa-sheet-content")]
public sealed class SheetContentTagHelper : StellarAdminTagHelperBase
{
    private readonly IconOptions _iconOptions;

    /// <summary>
    ///     Initializes a new instance of the <see cref="SheetContentTagHelper" /> class.
    /// </summary>
    /// <param name="iconOptions">The icon options that supply the close button's icon.</param>
    public SheetContentTagHelper(IOptions<IconOptions> iconOptions)
    {
        ArgumentNullException.ThrowIfNull(iconOptions);
        _iconOptions = iconOptions.Value;
    }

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

        DialogInternals.RenderContent(output, "dialog", "sa-sheet-content");

        // sheet.css places the sheet against its edge from data-side
        output.Attributes.SetAttribute("data-side", effectiveSide.GetDataAttributeText());

        if (effectiveShowCloseButton)
        {
            var iconOutput = _iconOptions.RenderIcon(SemanticIconRole.Close, ("class", "size-4"));

            // Icon-only, so it carries a visually hidden accessible name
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

        // The body stretches, so the footer sits at the bottom
        var body = new TagBuilder("div");
        body.Attributes.Add("class", "sa-sheet-body");
        body.InnerHtml.AppendHtml(await output.GetChildContentAsync());
        output.Content.AppendHtml(body);
    }
}
