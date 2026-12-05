using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders a collapsible item in an <c>&lt;sa-accordion&gt;</c>.
/// </summary>
/// <remarks>
///     Place an <c>&lt;sa-accordion-trigger&gt;</c> and an <c>&lt;sa-accordion-panel&gt;</c> inside
///     it. The item raises non-bubbling <c>openchange</c> (cancelable) and
///     <c>openchangecomplete</c> events with the open state in <c>detail.value</c>.
/// </remarks>
[HtmlTargetElement("sa-accordion-item")]
public sealed class AccordionItemTagHelper : StellarAdminTagHelperBase
{
    /// <summary>
    ///     Gets or sets a value that indicates whether the item is disabled.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> to prevent the item from opening or closing; otherwise,
    ///     <see langword="false" />. Its trigger stays focusable. The default is
    ///     <see langword="false" />.
    /// </value>
    [HtmlAttributeName("disabled")]
    public bool? Disabled { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether the item starts open.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> to expand the item on load; otherwise, <see langword="false" />.
    ///     The default is <see langword="false" />.
    /// </value>
    [HtmlAttributeName("open")]
    public bool? Open { get; set; }

    /// <summary>
    ///     Gets or sets the unique value that identifies this item within its accordion.
    /// </summary>
    /// <value>
    ///     The item's value, or <see langword="null" /> to generate a sequential value such as
    ///     <c>item-1</c>. The default is <see langword="null" />.
    /// </value>
    [HtmlAttributeName("value")]
    public string? Value { get; set; }

    /// <inheritdoc />
    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var accordionContext = GetContext<AccordionContext>(context);
        var itemValue = !string.IsNullOrWhiteSpace(Value)
            ? Value.Trim()
            : accordionContext?.NextValue() ?? $"item-{GetUniqueId(context)}";
        var isOpen = accordionContext is not null
            ? accordionContext.RegisterItem(itemValue, Open == true)
            : Open == true;
        var isDisabled = Disabled == true || accordionContext?.Disabled == true;
        var nonCollapsibleOpen =
            isOpen && accordionContext is { Multiple: false, Collapsible: false };

        SetContext(
            context,
            new AccordionItemContext
            {
                Disabled = isDisabled,
                HeadingLevel = accordionContext?.HeadingLevel ?? 3,
                HiddenUntilFound = accordionContext?.HiddenUntilFound == true,
                KeepMounted = accordionContext?.KeepMounted == true,
                NonCollapsibleOpen = nonCollapsibleOpen,
                Open = isOpen,
            }
        );

        output.TagName = "ui-accordion-item";
        output.TagMode = TagMode.StartTagAndEndTag;

        output.Attributes.SetAttribute("value", itemValue);
        output.Attributes.SetAttribute("data-slot", "accordion-item");

        if (Disabled == true)
        {
            output.Attributes.SetAttribute("disabled", "");
        }

        AccordionContext.RenderState(output, isOpen, isDisabled);

        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-accordion-item", output.GetUserSuppliedClass())
        );

        output.Content.SetHtmlContent(await output.GetChildContentAsync());
    }
}
