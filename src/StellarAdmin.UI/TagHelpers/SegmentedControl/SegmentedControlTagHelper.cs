using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders a single-choice segmented control with a sliding selection indicator.
/// </summary>
/// <remarks>
///     Bind it with <c>asp-for</c>, set <c>name</c> to post its value with a form, or omit both for
///     a client-only control. Add the options as <c>&lt;sa-segmented-control-item&gt;</c> elements.
/// </remarks>
[HtmlTargetElement("sa-segmented-control")]
public sealed class SegmentedControlTagHelper : FieldInputBaseTagHelper<SegmentedControlClassNames>
{
    /// <summary>
    ///     Gets or sets a value that indicates whether every option is disabled.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if every option is disabled; otherwise, <see langword="false" />.
    ///     The default is <see langword="false" />.
    /// </value>
    [HtmlAttributeName("disabled")]
    public bool? Disabled { get; set; }

    /// <summary>
    ///     Gets or sets the <c>id</c> of the form that the control's value posts with.
    /// </summary>
    /// <remarks>
    ///     Use it when the segmented control isn't inside the form.
    /// </remarks>
    [HtmlAttributeName("form")]
    public string? FormName { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether arrow keys wrap from the last option to the
    ///     first.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> to wrap around; <see langword="false" /> to stop at the ends.
    ///     The default is <see langword="true" />.
    /// </value>
    [HtmlAttributeName("loop")]
    public bool? Loop { get; set; }

    /// <summary>
    ///     Gets or sets the direction in which the options are arranged.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the direction. The default is
    ///     <see cref="SegmentedControlOrientation.Horizontal" />.
    /// </value>
    [HtmlAttributeName("orientation")]
    public SegmentedControlOrientation? Orientation { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether the selection can't be changed.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the selection can't be changed; otherwise,
    ///     <see langword="false" />. The default is <see langword="false" />.
    /// </value>
    /// <remarks>
    ///     A read-only control looks like an editable one and can still be focused, and its
    ///     selection is posted.
    /// </remarks>
    [HtmlAttributeName("readonly")]
    public bool? ReadOnly { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether an option must be selected before the form
    ///     is submitted.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if an option must be selected; otherwise,
    ///     <see langword="false" />. The default is whether the bound property is required.
    /// </value>
    [HtmlAttributeName("required")]
    public bool? Required { get; set; }

    /// <summary>
    ///     Gets or sets the selected value when the control isn't bound with <c>asp-for</c>.
    /// </summary>
    /// <remarks>
    ///     Ignored when bound with <c>asp-for</c>.
    /// </remarks>
    [HtmlAttributeName("value")]
    public string? Value { get; set; }

    /// <summary>
    ///     Initializes a new instance of the <see cref="SegmentedControlTagHelper" /> class.
    /// </summary>
    /// <param name="htmlGenerator">The generator that renders the field's label and messages.</param>
    public SegmentedControlTagHelper(IHtmlGenerator htmlGenerator)
        : base(htmlGenerator) { }

    /// <inheritdoc />
    protected override async Task<FieldLayout> RenderInput(
        TagHelperContext context,
        TagHelperOutput output,
        IDictionary<string, object?>? htmlAttributes
    )
    {
        var name = ResolveName();
        var effectiveDisabled = Disabled == true;
        var effectiveReadOnly = !effectiveDisabled && ReadOnly == true;
        var effectiveRequired = Required ?? For?.Metadata.IsRequired ?? false;
        var effectiveOrientation = Orientation ?? SegmentedControlOrientation.Horizontal;
        var orientationText = effectiveOrientation.GetDataAttributeText();
        var invalid =
            !string.IsNullOrEmpty(Error)
            || name != null
                && ViewContext.ViewData.ModelState.TryGetValue(name, out var entry)
                && entry.Errors.Count > 0;

        var group = new SegmentedControlContext
        {
            ClassNames = ClassNames,
            Disabled = effectiveDisabled,
            For = For,
            Name = name,
            ReadOnly = effectiveReadOnly,
            Value = Value,
        };
        SetContext(context, group);

        output.TagName = "ui-segmented-control";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.RemoveAll("name");
        output.Attributes.SetAttribute("role", "radiogroup");
        output.Attributes.SetAttribute("data-slot", "segmented-control");
        output.Attributes.SetAttribute("data-orientation", orientationText);

        if (name != null)
        {
            output.Attributes.SetAttribute("name", name);
        }

        if (effectiveOrientation != SegmentedControlOrientation.Horizontal)
        {
            output.Attributes.SetAttribute("orientation", orientationText);
        }

        if (!string.IsNullOrEmpty(FormName))
        {
            output.Attributes.SetAttribute("form", FormName);
        }

        if (Loop == false)
        {
            output.Attributes.SetAttribute("loop", "false");
        }

        if (effectiveDisabled)
        {
            output.Attributes.SetAttribute("disabled", "");
            output.Attributes.SetAttribute("data-disabled", "");
        }
        else if (effectiveReadOnly)
        {
            output.Attributes.SetAttribute("read-only", "");
            output.Attributes.SetAttribute("data-readonly", "");
            output.Attributes.SetAttribute("aria-readonly", "true");
        }

        if (effectiveRequired)
        {
            output.Attributes.SetAttribute("required", "");
            output.Attributes.SetAttribute("data-required", "");
        }

        if (invalid)
        {
            output.Attributes.SetAttribute("aria-invalid", "true");
        }

        ApplyFieldAttributes(context, output.Attributes, FieldLayout.Stacked);
        LabelGroup(output.Attributes, $"sa-{GetUniqueId(context)}");

        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses(
                "sa-segmented-control",
                ClassNames?.Control,
                output.GetUserSuppliedClass()
            )
        );

        var childContent = await output.GetChildContentAsync();

        if (group.SelectedValue != null)
        {
            output.Attributes.SetAttribute("default-value", group.SelectedValue);
        }

        var indicator = new TagBuilder("ui-segmented-control-indicator");
        indicator.Attributes.Add("data-slot", "segmented-control-indicator");
        indicator.Attributes.Add("data-orientation", orientationText);
        indicator.Attributes.Add("data-activation-direction", "none");
        indicator.Attributes.Add(
            "class",
            JoinCssClasses("sa-segmented-control-indicator", ClassNames?.Indicator)
        );

        output.Content.SetHtmlContent(indicator);
        output.Content.AppendHtml(childContent);
        ModuleScript.AppendOnce(output, ViewContext, "segmented-control.js");

        return FieldLayout.Stacked;
    }

    private string? ResolveName()
    {
        if (!string.IsNullOrEmpty(Name))
        {
            return Name;
        }

        if (For != null)
        {
            var fullName = ViewContext.ViewData.TemplateInfo.GetFullHtmlFieldName(For.Name);

            return string.IsNullOrEmpty(fullName) ? null : fullName;
        }

        return null;
    }
}
