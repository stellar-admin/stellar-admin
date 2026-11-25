using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders a menu item that performs an action.
/// </summary>
/// <remarks>
///     Choosing the item raises a <c>select</c> event on it and an <c>action</c> event on the
///     menu, with the item's <c>value</c> in <c>detail.value</c>. With <c>as-child</c>, the item
///     binds to the element inside it instead, such as a link or a form's submit button.
/// </remarks>
[HtmlTargetElement("sa-menu-item")]
public sealed class MenuItemTagHelper : StellarAdminTagHelperBase
{
    /// <summary>
    ///     Gets or sets a value that indicates whether the item binds to the element inside it.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the item's first child, such as a link or a button, becomes
    ///     the item; otherwise, <see langword="false" />. The default is <see langword="false" />.
    /// </value>
    [HtmlAttributeName("as-child")]
    public bool? AsChild { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether choosing the item closes the menu.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if choosing the item closes the menu; otherwise,
    ///     <see langword="false" />. The default is <see langword="true" />.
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
    ///     Gets or sets the keyboard shortcut shown at the end of the item, such as
    ///     <c>mod+s</c>.
    /// </summary>
    /// <remarks>
    ///     <c>mod</c> shows as Command on Apple platforms and Ctrl elsewhere. The shortcut is a hint
    ///     only: the page handles the keys itself.
    /// </remarks>
    [HtmlAttributeName("shortcut")]
    public string? Shortcut { get; set; }

    /// <summary>
    ///     Gets or sets the value that identifies the item in the menu's <c>action</c> event.
    /// </summary>
    [HtmlAttributeName("value")]
    public string? Value { get; set; }

    /// <summary>
    ///     Gets or sets the visual style of the item.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the visual style. The default is
    ///     <see cref="MenuItemVariant.Default" />.
    /// </value>
    [HtmlAttributeName("variant")]
    public MenuItemVariant? Variant { get; set; }

    /// <inheritdoc />
    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-menu-item";
        output.TagMode = TagMode.StartTagAndEndTag;

        if (AsChild == true)
        {
            output.Attributes.SetAttribute("as-child", "");
        }

        if (Value != null)
        {
            output.Attributes.SetAttribute("value", Value);
        }

        if (!string.IsNullOrEmpty(Shortcut))
        {
            output.Attributes.SetAttribute("shortcut", Shortcut);
        }

        if (Variant == MenuItemVariant.Destructive)
        {
            output.Attributes.SetAttribute("destructive", "");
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

        if (Inset == true)
        {
            output.Attributes.SetAttribute("data-inset", "true");
        }

        if (!string.IsNullOrEmpty(Label))
        {
            output.Attributes.SetAttribute("label", Label);
        }

        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-menu-item", output.GetUserSuppliedClass())
        );
    }
}
