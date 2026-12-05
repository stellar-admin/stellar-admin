using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders a vertical stack of items that each expand to show their content.
/// </summary>
/// <remarks>
///     Place <c>&lt;sa-accordion-item&gt;</c> elements inside it, each with an
///     <c>&lt;sa-accordion-trigger&gt;</c> and an <c>&lt;sa-accordion-panel&gt;</c>. Only one item
///     stays open at a time unless <see cref="Multiple" /> is <see langword="true" />. Script can
///     drive it with the element's <c>value</c> property or <c>api</c> methods (<c>open()</c>,
///     <c>close()</c>, <c>toggle()</c>, <c>openAll()</c>, <c>closeAll()</c>), and listen for the
///     non-bubbling <c>valuechange</c> event.
/// </remarks>
[HtmlTargetElement("sa-accordion")]
public sealed class AccordionTagHelper : StellarAdminTagHelperBase
{
    /// <summary>
    ///     Gets or sets a value that indicates whether the open item can close when only one item
    ///     may be open.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> to allow closing the open item; <see langword="false" /> to keep
    ///     an open item expanded until another item opens. The default is <see langword="true" />.
    /// </value>
    [HtmlAttributeName("collapsible")]
    public bool? Collapsible { get; set; }

    /// <summary>
    ///     Gets or sets the values of items that start open, separated by commas.
    /// </summary>
    /// <value>
    ///     A comma-separated list of item values, or <see langword="null" /> to start with no items
    ///     selected at the root. The default is <see langword="null" />.
    /// </value>
    [HtmlAttributeName("default-value")]
    public string? DefaultValue { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether every item in the accordion is disabled.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> to prevent items from opening or closing; otherwise,
    ///     <see langword="false" />. Triggers stay focusable. The default is
    ///     <see langword="false" />.
    /// </value>
    [HtmlAttributeName("disabled")]
    public bool? Disabled { get; set; }

    /// <summary>
    ///     Gets or sets the HTML heading level rendered around each item's trigger.
    /// </summary>
    /// <value>
    ///     A heading level from <c>1</c> to <c>6</c>, rendering <c>&lt;h1&gt;</c> through
    ///     <c>&lt;h6&gt;</c>. The default is <c>3</c>.
    /// </value>
    [HtmlAttributeName("heading-level")]
    public int? HeadingLevel { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether closed panels stay findable with
    ///     <c>hidden="until-found"</c>.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> so browser find in page and hash links can open matching closed
    ///     panels; otherwise, <see langword="false" />. The default is <see langword="false" />.
    /// </value>
    [HtmlAttributeName("hidden-until-found")]
    public bool? HiddenUntilFound { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether closed panels stay in the page, hidden.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> to keep closed panels mounted in the DOM; otherwise,
    ///     <see langword="false" />. The default is <see langword="false" />.
    /// </value>
    [HtmlAttributeName("keep-mounted")]
    public bool? KeepMounted { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether several items can stay open at once.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> to let items expand and collapse independently;
    ///     <see langword="false" /> to close other items when one opens. The default is
    ///     <see langword="false" />.
    /// </value>
    [HtmlAttributeName("multiple")]
    public bool? Multiple { get; set; }

    /// <summary>
    ///     Gets or sets the visual style of the accordion.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the style. The default is
    ///     <see cref="AccordionVariant.Default" />.
    /// </value>
    [HtmlAttributeName("variant")]
    public AccordionVariant? Variant { get; set; }

    /// <summary>
    ///     Gets or sets the context of the executing view.
    /// </summary>
    [HtmlAttributeNotBound]
    [ViewContext]
    public ViewContext? ViewContext { get; set; }

    /// <inheritdoc />
    /// <exception cref="ArgumentOutOfRangeException">
    ///     <see cref="HeadingLevel" /> is less than <c>1</c> or greater than <c>6</c>.
    /// </exception>
    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var effectiveHeadingLevel = HeadingLevel ?? 3;
        if (effectiveHeadingLevel is < 1 or > 6)
        {
            throw new ArgumentOutOfRangeException(
                nameof(HeadingLevel),
                HeadingLevel,
                "Heading level must be between 1 and 6."
            );
        }

        var effectiveVariant = Variant ?? AccordionVariant.Default;
        var isMultiple = Multiple == true;
        var isCollapsible = Collapsible ?? true;
        var isDisabled = Disabled == true;
        var keepMounted = KeepMounted == true;
        var hiddenUntilFound = HiddenUntilFound == true;

        var accordionContext = new AccordionContext(DefaultValue, isMultiple)
        {
            Collapsible = isCollapsible,
            Disabled = isDisabled,
            HeadingLevel = effectiveHeadingLevel,
            HiddenUntilFound = hiddenUntilFound,
            KeepMounted = keepMounted,
        };
        SetContext(context, accordionContext);

        output.TagName = "ui-accordion";
        output.TagMode = TagMode.StartTagAndEndTag;

        output.Attributes.SetAttribute("data-slot", "accordion");
        output.Attributes.SetAttribute("data-variant", effectiveVariant.GetDataAttributeText());

        if (isMultiple)
        {
            output.Attributes.SetAttribute("multiple", "");
        }

        if (!isCollapsible)
        {
            output.Attributes.SetAttribute("collapsible", "false");
        }

        if (isDisabled)
        {
            output.Attributes.SetAttribute("disabled", "");
            output.Attributes.SetAttribute("data-disabled", "");
        }

        if (keepMounted)
        {
            output.Attributes.SetAttribute("keep-mounted", "");
        }

        if (hiddenUntilFound)
        {
            output.Attributes.SetAttribute("hidden-until-found", "");
        }

        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses(
                "sa-accordion",
                effectiveVariant == AccordionVariant.Contained
                    ? "sa-accordion-variant-contained"
                    : null,
                output.GetUserSuppliedClass()
            )
        );

        output.Content.SetHtmlContent(await output.GetChildContentAsync());

        if (accordionContext.OpenValues.Count > 0)
        {
            output.Attributes.SetAttribute(
                "default-value",
                string.Join(",", accordionContext.OpenValues)
            );
        }

        ModuleScript.AppendOnce(output, ViewContext, "accordion.js");
    }
}
