using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Options;
using StellarAdmin.UI.Icons;

namespace StellarAdmin.UI;

/// <summary>
///     Renders an option in an <c>sa-menu-radio-group</c>.
/// </summary>
[HtmlTargetElement("sa-menu-radio-item")]
public sealed class MenuRadioItemTagHelper : StellarAdminTagHelperBase
{
    private readonly IconOptions _iconOptions;

    /// <summary>
    ///     Gets or sets a value that indicates whether choosing the item closes the menu.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if choosing the item closes the menu; otherwise,
    ///     <see langword="false" />. The default is <see langword="false" />.
    /// </value>
    [HtmlAttributeName("close-on-select")]
    public bool? CloseOnSelect { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether the item is disabled.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the item is disabled and can't be chosen; otherwise,
    ///     <see langword="false" />. The default is <see langword="false" />.
    /// </value>
    [HtmlAttributeName("disabled")]
    public bool? Disabled { get; set; }

    /// <summary>
    ///     Gets or sets the text that typing a letter matches, when the item holds more than its
    ///     name.
    /// </summary>
    /// <remarks>
    ///     It isn't the item's accessible name; use <c>aria-label</c> for that.
    /// </remarks>
    [HtmlAttributeName("label")]
    public string? Label { get; set; }

    /// <summary>
    ///     Gets or sets the value of the item.
    /// </summary>
    /// <remarks>
    ///     The item is selected when its value matches the group's <c>value</c>.
    /// </remarks>
    [HtmlAttributeName("value")]
    public string? Value { get; set; }

    /// <summary>
    ///     Initializes a new instance of the <see cref="MenuRadioItemTagHelper" /> class.
    /// </summary>
    /// <param name="iconOptions">The icon options that supply the selection mark.</param>
    public MenuRadioItemTagHelper(IOptions<IconOptions> iconOptions)
    {
        ArgumentNullException.ThrowIfNull(iconOptions);
        _iconOptions = iconOptions.Value;
    }

    /// <inheritdoc />
    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        MenuInternals.RenderRadioItem(output, Value, CloseOnSelect, Disabled);

        if (!string.IsNullOrEmpty(Label))
        {
            output.Attributes.SetAttribute("label", Label);
        }

        var childContent = await output.GetChildContentAsync();
        output.Content.SetHtmlContent(MenuInternals.ItemIndicator(_iconOptions));
        output.Content.AppendHtml(childContent);
    }
}
