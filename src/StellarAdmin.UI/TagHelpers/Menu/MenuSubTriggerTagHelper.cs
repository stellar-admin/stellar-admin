using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Options;
using StellarAdmin.UI.Icons;

namespace StellarAdmin.UI;

/// <summary>
///     Renders the menu item that opens a submenu.
/// </summary>
[HtmlTargetElement("sa-menu-sub-trigger")]
public sealed class MenuSubTriggerTagHelper : StellarAdminTagHelperBase
{
    private readonly IconOptions _iconOptions;

    /// <summary>
    ///     Gets or sets a value that indicates whether the trigger is inset.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the trigger's text aligns with items that have a leading
    ///     icon; otherwise, <see langword="false" />. The default is <see langword="false" />.
    /// </value>
    [HtmlAttributeName("inset")]
    public bool? Inset { get; set; }

    /// <summary>
    ///     Initializes a new instance of the <see cref="MenuSubTriggerTagHelper" /> class.
    /// </summary>
    /// <param name="iconOptions">The icon options that supply the submenu arrow.</param>
    public MenuSubTriggerTagHelper(IOptions<IconOptions> iconOptions)
    {
        ArgumentNullException.ThrowIfNull(iconOptions);
        _iconOptions = iconOptions.Value;
    }

    /// <inheritdoc />
    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-menu-sub-trigger";
        output.TagMode = TagMode.StartTagAndEndTag;

        if (Inset == true)
        {
            output.Attributes.SetAttribute("data-inset", "true");
        }

        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-menu-sub-trigger", output.GetUserSuppliedClass())
        );

        var childContent = await output.GetChildContentAsync();
        output.Content.SetHtmlContent(childContent);
        output.Content.AppendHtml(
            _iconOptions.RenderIcon(SemanticIconRole.SubmenuIndicator, ("class", "size-4"))
        );
    }
}
