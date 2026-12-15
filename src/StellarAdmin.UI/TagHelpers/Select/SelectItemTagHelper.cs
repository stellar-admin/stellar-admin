using System.Globalization;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Options;
using StellarAdmin.UI.Icons;

namespace StellarAdmin.UI;

/// <summary>
///     Renders an option inside a select's popup list.
/// </summary>
[HtmlTargetElement("sa-select-item")]
public sealed class SelectItemTagHelper : StellarAdminTagHelperBase
{
    private readonly IconOptions _iconOptions;

    /// <summary>
    ///     Initializes a new instance of the <see cref="SelectItemTagHelper" /> class.
    /// </summary>
    /// <param name="iconOptions">The icon options that supply the selection check mark.</param>
    public SelectItemTagHelper(IOptions<IconOptions> iconOptions)
    {
        ArgumentNullException.ThrowIfNull(iconOptions);
        _iconOptions = iconOptions.Value;
    }

    /// <summary>
    ///     Gets or sets a value that indicates whether the option is disabled.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the option can't be highlighted or chosen; otherwise,
    ///     <see langword="false" />. The default is <see langword="false" />.
    /// </value>
    [HtmlAttributeName("disabled")]
    public bool? Disabled { get; set; }

    /// <summary>
    ///     Gets or sets the option's position among all items, for virtualized lists that render only
    ///     visible rows.
    /// </summary>
    [HtmlAttributeName("index")]
    public int? Index { get; set; }

    /// <summary>
    ///     Gets or sets the text the trigger shows and typeahead matches when the item's content isn't
    ///     plain text.
    /// </summary>
    /// <remarks>
    ///     It isn't the item's accessible name; use <c>aria-label</c> for that.
    /// </remarks>
    [HtmlAttributeName("label")]
    public string? Label { get; set; }

    /// <summary>
    ///     Gets or sets the value that the select adopts when this option is chosen.
    /// </summary>
    [HtmlAttributeName("value")]
    public string? Value { get; set; }

    /// <inheritdoc />
    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var selectContext = GetContext<SelectContext>(context);
        var childContent = await output.GetChildContentAsync();
        var itemValue = Value ?? childContent.GetContent().Trim();
        var selected = selectContext?.TrySelect(itemValue) == true;

        output.TagName = "ui-select-item";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("value", itemValue);
        output.Attributes.SetAttribute("data-slot", "select-item");

        if (!string.IsNullOrEmpty(Label))
        {
            output.Attributes.SetAttribute("label", Label);
        }

        if (Disabled == true)
        {
            output.Attributes.SetAttribute("disabled", "");
            output.Attributes.SetAttribute("data-disabled", "");
        }

        if (Index.HasValue)
        {
            output.Attributes.SetAttribute(
                "index",
                Index.Value.ToString(CultureInfo.InvariantCulture)
            );
        }

        if (selected)
        {
            output.Attributes.SetAttribute("data-selected", "");
        }

        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses(
                "sa-select-item",
                selectContext?.ClassNames?.Item,
                output.GetUserSuppliedClass()
            )
        );

        var indicator = new TagBuilder("ui-select-item-indicator");
        indicator.Attributes.Add("data-slot", "select-item-indicator");
        indicator.Attributes.Add("class", "sa-select-item-indicator");
        if (selected)
        {
            indicator.Attributes.Add("data-selected", string.Empty);
        }

        indicator.InnerHtml.AppendHtml(
            _iconOptions.RenderIcon(SemanticIconRole.MenuItemSelected, ("aria-hidden", "true"))
        );

        output.Content.SetHtmlContent(childContent);
        output.Content.AppendHtml(indicator);
    }
}
