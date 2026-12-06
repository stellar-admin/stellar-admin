using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders an option in a segmented control.
/// </summary>
/// <remarks>
///     Must be placed inside an <c>&lt;sa-segmented-control&gt;</c> element.
/// </remarks>
[HtmlTargetElement("sa-segmented-control-item")]
public sealed class SegmentedControlItemTagHelper : StellarAdminTagHelperBase
{
    private readonly IHtmlGenerator _htmlGenerator;

    /// <summary>
    ///     Gets or sets a value that indicates whether the option is disabled.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the option is disabled; otherwise, <see langword="false" />.
    ///     The default is <see langword="false" />.
    /// </value>
    [HtmlAttributeName("disabled")]
    public bool? Disabled { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether the option is selected.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> to select the option, <see langword="false" /> to clear it, or
    ///     <see langword="null" /> to follow the bound or initial value. The default is
    ///     <see langword="null" />.
    /// </value>
    /// <remarks>
    ///     A value posted back to a bound control takes precedence.
    /// </remarks>
    [HtmlAttributeName("selected")]
    public bool? Selected { get; set; }

    /// <summary>
    ///     Gets or sets the value that the control posts when the option is selected.
    /// </summary>
    /// <remarks>
    ///     Required.
    /// </remarks>
    [HtmlAttributeName("value")]
    public string? Value { get; set; }

    /// <summary>
    ///     Gets or sets the context of the executing view.
    /// </summary>
    [HtmlAttributeNotBound]
    [ViewContext]
    public required ViewContext ViewContext { get; set; }

    /// <summary>
    ///     Initializes a new instance of the <see cref="SegmentedControlItemTagHelper" /> class.
    /// </summary>
    /// <param name="htmlGenerator">The generator used to resolve bound option selection.</param>
    public SegmentedControlItemTagHelper(IHtmlGenerator htmlGenerator)
    {
        _htmlGenerator = htmlGenerator;
    }

    /// <inheritdoc />
    /// <exception cref="InvalidOperationException">
    ///     The option isn't inside an <c>sa-segmented-control</c> element, or has no <c>value</c>.
    /// </exception>
    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var group =
            GetContext<SegmentedControlContext>(context)
            ?? throw new InvalidOperationException(
                "sa-segmented-control-item requires a sa-segmented-control parent."
            );
        if (Value == null)
        {
            throw new InvalidOperationException("sa-segmented-control-item requires a value.");
        }

        var isChecked = ResolveChecked(group);
        if (isChecked)
        {
            group.SelectedValue = Value;
        }

        output.TagName = "ui-segmented-control-item";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("value", Value);
        output.Attributes.SetAttribute("data-slot", "segmented-control-item");

        if (isChecked)
        {
            output.Attributes.SetAttribute("data-checked", "");
        }
        else
        {
            output.Attributes.SetAttribute("data-unchecked", "");
        }

        if (Disabled == true)
        {
            output.Attributes.SetAttribute("disabled", "");
        }

        if (group.Disabled || Disabled == true)
        {
            output.Attributes.SetAttribute("data-disabled", "");
        }
        else if (group.ReadOnly)
        {
            output.Attributes.SetAttribute("data-readonly", "");
        }

        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses(
                "sa-segmented-control-item",
                group.ClassNames?.Item,
                output.GetUserSuppliedClass()
            )
        );

        output.Content.SetHtmlContent(await output.GetChildContentAsync());
    }

    private bool ResolveChecked(SegmentedControlContext group)
    {
        if (group.For != null)
        {
            // A posted value decides a bound group's selection, as it does without Selected
            var posted =
                group.Name != null
                && ViewContext.ViewData.ModelState.TryGetValue(group.Name, out var entry)
                && entry.AttemptedValue != null;
            if (Selected is { } selected && !posted)
            {
                return selected;
            }

            var radio = _htmlGenerator.GenerateRadioButton(
                ViewContext,
                group.For.ModelExplorer,
                group.For.Name,
                Value,
                null,
                null
            );

            return radio.Attributes.ContainsKey("checked");
        }

        if (Selected is { } explicitSelected)
        {
            return explicitSelected;
        }

        return string.Equals(group.Value, Value, StringComparison.Ordinal);
    }
}
