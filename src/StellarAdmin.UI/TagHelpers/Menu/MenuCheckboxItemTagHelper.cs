using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Options;
using StellarAdmin.UI.Icons;

namespace StellarAdmin.UI;

/// <summary>
///     Renders a menu item that can be checked and unchecked.
/// </summary>
[HtmlTargetElement("sa-menu-checkbox-item")]
public sealed class MenuCheckboxItemTagHelper : StellarAdminTagHelperBase
{
    private readonly IconOptions _iconOptions;

    /// <summary>
    ///     Gets or sets a value that indicates whether the item is checked.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the item is checked; otherwise, <see langword="false" />. The
    ///     default is <see langword="false" />.
    /// </value>
    [HtmlAttributeName("checked")]
    public bool? Checked { get; set; }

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
    ///     Gets or sets a value that indicates whether the item is inset.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the item's text aligns with items that have a leading icon;
    ///     otherwise, <see langword="false" />. The default is <see langword="false" />.
    /// </value>
    [HtmlAttributeName("inset")]
    public bool? Inset { get; set; }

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
    ///     Initializes a new instance of the <see cref="MenuCheckboxItemTagHelper" /> class.
    /// </summary>
    /// <param name="iconOptions">The icon options that supply the check mark.</param>
    public MenuCheckboxItemTagHelper(IOptions<IconOptions> iconOptions)
    {
        ArgumentNullException.ThrowIfNull(iconOptions);
        _iconOptions = iconOptions.Value;
    }

    /// <inheritdoc />
    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-menu-checkbox-item";
        output.TagMode = TagMode.StartTagAndEndTag;

        // ui-sdk names checkbox items by value; an item without one gets a unique value
        if (!output.Attributes.ContainsName("value"))
        {
            output.Attributes.SetAttribute("value", $"sa-menu-checkbox-{GetUniqueId(context)}");
        }

        if (Checked == true)
        {
            output.Attributes.SetAttribute("default-checked", "");
        }

        if (Inset == true)
        {
            output.Attributes.SetAttribute("data-inset", "true");
        }

        if (CloseOnSelect.HasValue)
        {
            output.Attributes.SetAttribute(
                "close-on-select",
                CloseOnSelect.Value ? "true" : "false"
            );
        }

        if (Disabled == true)
        {
            output.Attributes.SetAttribute("disabled", "");
        }

        if (!string.IsNullOrEmpty(Label))
        {
            output.Attributes.SetAttribute("label", Label);
        }

        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-menu-checkbox-item", output.GetUserSuppliedClass())
        );

        var childContent = await output.GetChildContentAsync();
        output.Content.SetHtmlContent(MenuInternals.ItemIndicator(_iconOptions));
        output.Content.AppendHtml(childContent);
    }
}
