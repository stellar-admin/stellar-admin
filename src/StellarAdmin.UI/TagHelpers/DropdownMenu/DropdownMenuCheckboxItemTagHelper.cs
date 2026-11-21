using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Options;
using StellarAdmin.UI.Icons;

namespace StellarAdmin.UI;

/// <summary>
///     Renders a dropdown menu item that can be checked and unchecked.
/// </summary>
[HtmlTargetElement("sa-dropdown-menu-checkbox-item")]
public sealed class DropdownMenuCheckboxItemTagHelper : StellarAdminTagHelperBase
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
    ///     Gets or sets a value that indicates whether clicking the item closes the menu.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if clicking the item closes the menu; otherwise,
    ///     <see langword="false" />. The default is <see langword="false" />.
    /// </value>
    [HtmlAttributeName("close-on-click")]
    public bool? CloseOnClick { get; set; }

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
    ///     Initializes a new instance of the <see cref="DropdownMenuCheckboxItemTagHelper" /> class.
    /// </summary>
    /// <param name="iconOptions">The icon options that supply the check mark.</param>
    public DropdownMenuCheckboxItemTagHelper(IOptions<IconOptions> iconOptions)
    {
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
            output.Attributes.SetAttribute(
                "value",
                $"sa-dropdown-menu-checkbox-{GetUniqueId(context)}"
            );
        }

        if (Checked == true)
        {
            output.Attributes.SetAttribute("default-checked", "");
        }

        if (Inset == true)
        {
            output.Attributes.SetAttribute("data-inset", "true");
        }

        if (CloseOnClick.HasValue)
        {
            output.Attributes.SetAttribute(
                "close-on-select",
                CloseOnClick.Value ? "true" : "false"
            );
        }

        if (Disabled == true)
        {
            output.Attributes.SetAttribute("disabled", "");
        }

        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-dropdown-menu-checkbox-item", output.GetUserSuppliedClass())
        );

        var childContent = await output.GetChildContentAsync();
        output.Content.SetHtmlContent(DropdownMenuInternals.ItemIndicator(_iconOptions));
        output.Content.AppendHtml(childContent);
    }
}
