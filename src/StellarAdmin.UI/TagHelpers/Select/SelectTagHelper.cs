using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Options;
using StellarAdmin.UI.Icons;

namespace StellarAdmin.UI;

/// <summary>
///     Renders a composable custom select for choosing one or more options from a popup list.
/// </summary>
/// <remarks>
///     <para>
///         Bind it with <c>asp-for</c>, set <c>name</c> to post its value with a form, or omit both
///         for a client-only control. Populate options with <c>asp-items</c> for shorthand rendering,
///         or compose <c>&lt;sa-select-trigger&gt;</c> and <c>&lt;sa-select-content&gt;</c> with
///         <c>&lt;sa-select-item&gt;</c>, <c>&lt;sa-select-group&gt;</c>,
///         <c>&lt;sa-select-input&gt;</c>, <c>&lt;sa-select-clear&gt;</c>, and other select parts.
///     </para>
/// </remarks>
[HtmlTargetElement("sa-select")]
public sealed class SelectTagHelper : FieldInputBaseTagHelper<SelectClassNames>
{
    private const string DefaultClearLabel = "Clear selection";

    private readonly IconOptions _iconOptions;

    /// <summary>
    ///     Initializes a new instance of the <see cref="SelectTagHelper" /> class.
    /// </summary>
    /// <param name="htmlGenerator">The generator that renders the field's label and messages.</param>
    /// <param name="iconOptions">The icon options that supply the dropdown, check and clear icons.</param>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="htmlGenerator" /> is <see langword="null" />.
    /// </exception>
    public SelectTagHelper(IHtmlGenerator htmlGenerator, IOptions<IconOptions> iconOptions)
        : base(htmlGenerator)
    {
        _iconOptions = iconOptions.Value;
    }

    /// <summary>
    ///     Gets or sets a hint for browser autofill, such as <c>country</c>.
    /// </summary>
    [HtmlAttributeName("auto-complete")]
    public string? AutoComplete { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether shorthand rendering includes a button to clear
    ///     the selection.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> to render a clear button beside the auto-generated trigger;
    ///     otherwise, <see langword="false" />. The default is <see langword="false" />.
    /// </value>
    /// <remarks>
    ///     Ignored when you render your own <c>&lt;sa-select-trigger&gt;</c>; add
    ///     <c>&lt;sa-select-clear&gt;</c> beside it instead.
    /// </remarks>
    [HtmlAttributeName("clearable")]
    public bool? Clearable { get; set; }

    /// <summary>
    ///     Gets or sets the accessible label of the auto-generated clear button.
    /// </summary>
    /// <value>
    ///     The label text. The default is <c>"Clear selection"</c>.
    /// </value>
    [HtmlAttributeName("clear-label")]
    public string? ClearLabel { get; set; }

    /// <summary>
    ///     Gets or sets a CSS selector for the element that hosts the popup instead of rendering it
    ///     in place.
    /// </summary>
    [HtmlAttributeName("container")]
    public string? Container { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether the select is disabled.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the select is disabled and can't be focused or changed;
    ///     otherwise, <see langword="false" />. The default is <see langword="false" />.
    /// </value>
    /// <remarks>
    ///     A disabled select's value isn't posted.
    /// </remarks>
    [HtmlAttributeName("disabled")]
    public bool? Disabled { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether Escape, a press outside the popup, or focus
    ///     leaving it can close the list.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the list can be dismissed; otherwise, <see langword="false" />.
    ///     The default is <see langword="true" />.
    /// </value>
    [HtmlAttributeName("dismissible")]
    public bool? Dismissible { get; set; }

    /// <summary>
    ///     Gets or sets how a searchable select filters its items as the user types.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the filter mode. The default is
    ///     <see cref="SelectFilter.Contains" />.
    /// </value>
    [HtmlAttributeName("filter")]
    public SelectFilter? Filter { get; set; }

    /// <summary>
    ///     Gets or sets the <c>id</c> of the form that the select's value posts with.
    /// </summary>
    /// <remarks>
    ///     Use it when the select isn't inside the form.
    /// </remarks>
    [HtmlAttributeName("form")]
    public string? FormName { get; set; }

    /// <summary>
    ///     Gets or sets the options to render when using shorthand mode.
    /// </summary>
    /// <remarks>
    ///     When no <c>&lt;sa-select-content&gt;</c> is rendered inside the select, the items (and any
    ///     <see cref="SelectListGroup" /> groupings) render automatically inside a popup panel.
    /// </remarks>
    [HtmlAttributeName("asp-items")]
    public IEnumerable<SelectListItem>? Items { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether arrow keys wrap from the last item to the
    ///     first.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> to wrap around; <see langword="false" /> to stop at the ends.
    ///     The default is <see langword="true" />.
    /// </value>
    [HtmlAttributeName("loop")]
    public bool? Loop { get; set; }

    /// <summary>
    ///     Gets or sets how the open select treats the rest of the page.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the modality. The default is
    ///     <see cref="SelectModal.Pointer" />.
    /// </value>
    [HtmlAttributeName("modal")]
    public SelectModal? Modal { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether more than one item can be selected.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> to allow multiple selections; otherwise, <see langword="false" />.
    ///     The default is <see langword="true" /> when bound with <c>asp-for</c> to a collection
    ///     property, and <see langword="false" /> otherwise.
    /// </value>
    [HtmlAttributeName("multiple")]
    public bool? Multiple { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether the list starts open.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the list starts open; otherwise, <see langword="false" />.
    ///     The default is <see langword="false" />.
    /// </value>
    [HtmlAttributeName("open")]
    public bool? Open { get; set; }

    /// <summary>
    ///     Gets or sets the text shown in the trigger when nothing is selected.
    /// </summary>
    [HtmlAttributeName("placeholder")]
    public string? Placeholder { get; set; }

    /// <summary>
    ///     Gets or sets how the select presents its list.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the presentation. The default is
    ///     <see cref="SelectPresentation.Popover" />.
    /// </value>
    [HtmlAttributeName("presentation")]
    public SelectPresentation? Presentation { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether the selection can't be changed.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the selection can't be changed; otherwise,
    ///     <see langword="false" />. The default is <see langword="false" />.
    /// </value>
    /// <remarks>
    ///     A read-only select hides its dropdown indicator, stays focusable, and posts its value.
    /// </remarks>
    [HtmlAttributeName("readonly")]
    public bool? ReadOnly { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether an option must be selected before the form is
    ///     submitted.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if a selection is required; otherwise, <see langword="false" />.
    ///     The default is whether the bound property is required.
    /// </value>
    [HtmlAttributeName("required")]
    public bool? Required { get; set; }

    /// <summary>
    ///     Gets or sets the size of the trigger.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the size. The default is
    ///     <see cref="SelectSize.Default" />.
    /// </value>
    [HtmlAttributeName("size")]
    public SelectSize? Size { get; set; }

    /// <summary>
    ///     Gets or sets the loading state of the options.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the status. The default is
    ///     <see cref="SelectStatus.Idle" />.
    /// </value>
    [HtmlAttributeName("status")]
    public SelectStatus? Status { get; set; }

    /// <summary>
    ///     Gets or sets the selected value when the select isn't bound with <c>asp-for</c>.
    /// </summary>
    /// <remarks>
    ///     For a multi-select, separate values with commas (for example, <c>en, ja</c>). Ignored when
    ///     bound with <c>asp-for</c>.
    /// </remarks>
    [HtmlAttributeName("value")]
    public string? Value { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether focus stays on the trigger while the list is
    ///     open.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> to keep focus on the trigger with <c>aria-activedescendant</c>;
    ///     otherwise, <see langword="false" />. The default is <see langword="false" />.
    /// </value>
    [HtmlAttributeName("virtual-focus")]
    public bool? VirtualFocus { get; set; }

    /// <inheritdoc />
    protected override async Task<FieldLayout> RenderInput(
        TagHelperContext context,
        TagHelperOutput output,
        IDictionary<string, object?>? htmlAttributes
    )
    {
        var name = ResolveName();
        var effectiveSize = Size ?? SelectSize.Default;
        var effectiveDisabled = Disabled == true;
        var effectiveReadOnly = !effectiveDisabled && ReadOnly == true;
        var effectiveRequired = Required ?? For?.Metadata.IsRequired ?? false;
        var effectiveMultiple =
            Multiple
            ?? (For != null && ChoiceGroupValue.ElementType(For.Metadata.ModelType) != null);
        var valueType =
            For == null
                ? null
                : ChoiceGroupValue.ElementType(For.Metadata.ModelType) ?? For.Metadata.ModelType;

        var (targetSelectedValues, rawFallbackValues, hasExplicitState) = ResolveSelectedValues(
            name,
            effectiveMultiple,
            valueType
        );

        var uniqueId = GetUniqueId(context);
        var triggerId = $"sa-{uniqueId}-trigger";

        // The trigger button is the focusable combobox a screen reader reaches, so field labels,
        // descriptions, and invalid state target it rather than the host custom element.
        var triggerAttributes = new TagHelperAttributeList();
        foreach (
            var attrName in new[]
            {
                "aria-describedby",
                "aria-invalid",
                "aria-label",
                "aria-labelledby",
            }
        )
        {
            if (output.Attributes[attrName] is { } attribute)
            {
                triggerAttributes.Add(attribute);
                output.Attributes.Remove(attribute);
            }
        }

        ApplyFieldAttributes(context, triggerAttributes, FieldLayout.Stacked);

        if (WillRenderFieldLabel())
        {
            LabelForId = triggerId;
        }

        var selectContext = new SelectContext
        {
            ClassNames = ClassNames,
            Disabled = effectiveDisabled,
            Multiple = effectiveMultiple,
            Placeholder = Placeholder,
            ReadOnly = effectiveReadOnly,
            Required = effectiveRequired,
            Size = effectiveSize,
            TargetSelectedValues = targetSelectedValues,
            TriggerId = triggerId,
            UseItemSelectedFlag = !hasExplicitState,
            ValueType = valueType,
        };
        foreach (var attribute in triggerAttributes)
        {
            selectContext.TriggerAttributes.Add(attribute);
        }

        SetContext(context, selectContext);

        output.TagName = "ui-select";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.RemoveAll("name");
        output.Attributes.SetAttribute("data-slot", "select");
        output.Attributes.SetAttribute("data-size", effectiveSize.GetDataAttributeText());

        if (name != null)
        {
            output.Attributes.SetAttribute("name", name);
        }

        if (effectiveMultiple)
        {
            output.Attributes.SetAttribute("multiple", "");
        }

        if (!string.IsNullOrEmpty(Placeholder))
        {
            output.Attributes.SetAttribute("placeholder", Placeholder);
        }

        if (Open == true)
        {
            output.Attributes.SetAttribute("default-open", "");
        }

        if (Filter.HasValue)
        {
            output.Attributes.SetAttribute("filter", Filter.Value.GetDataAttributeText());
        }

        if (Status.HasValue)
        {
            output.Attributes.SetAttribute("status", Status.Value.GetDataAttributeText());
        }

        if (Loop == false)
        {
            output.Attributes.SetAttribute("loop", "false");
        }

        if (VirtualFocus == true)
        {
            output.Attributes.SetAttribute("virtual-focus", "");
        }

        if (Modal.HasValue)
        {
            output.Attributes.SetAttribute("modal", Modal.Value.GetAttributeText());
        }

        if (Presentation.HasValue)
        {
            output.Attributes.SetAttribute(
                "presentation",
                Presentation.Value.GetDataAttributeText()
            );
        }

        if (Dismissible.HasValue)
        {
            output.Attributes.SetAttribute("dismissible", Dismissible.Value ? "true" : "false");
        }

        if (!string.IsNullOrEmpty(Container))
        {
            output.Attributes.SetAttribute("container", Container);
        }

        if (!string.IsNullOrEmpty(FormName))
        {
            output.Attributes.SetAttribute("form", FormName);
        }

        if (!string.IsNullOrEmpty(AutoComplete))
        {
            output.Attributes.SetAttribute("auto-complete", AutoComplete);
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
        }

        if (effectiveRequired)
        {
            output.Attributes.SetAttribute("required", "");
            output.Attributes.SetAttribute("data-required", "");
        }

        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-select", ClassNames?.Control, output.GetUserSuppliedClass())
        );

        var childContent = await output.GetChildContentAsync();

        // Shorthand rendering: build the trigger (and optional clear button) if none was composed,
        // and build the popup panel from asp-items if no <sa-select-content> was composed.
        var renderedContent = new HtmlContentBuilder();
        if (!selectContext.HasTrigger)
        {
            renderedContent.AppendHtml(RenderDefaultTrigger(selectContext));
            if (Clearable == true)
            {
                renderedContent.AppendHtml(RenderDefaultClear(selectContext));
            }
        }

        renderedContent.AppendHtml(childContent);

        if (!selectContext.HasContent && Items != null)
        {
            renderedContent.AppendHtml(RenderItemsContent(selectContext, Items));
        }

        // Write default-value after children and shorthand items have resolved exact wire values.
        // Model-bound selects emit default-value only when a rendered item matched so an unassigned
        // value type (such as 0 for an int foreign key) displays the placeholder instead.
        var defaultValues =
            selectContext.MatchedValues.Count > 0
                ? selectContext.MatchedValues
                : For == null && !selectContext.HasContent && Items == null
                    ? rawFallbackValues
                    : [];
        if (defaultValues.Count > 0)
        {
            var defaultValue = effectiveMultiple
                ? string.Join(", ", defaultValues)
                : defaultValues[0];
            output.Attributes.SetAttribute("default-value", defaultValue);
        }

        // A cleared ui-select omits its name from the form post; the marker tells model binding to
        // bind an empty collection (multiple) or empty value (single) rather than keeping prior
        // values.
        if (name != null)
        {
            var markerPrefix = effectiveMultiple
                ? EmptyCollectionModelBinderProvider.MarkerPrefix
                : SelectEmptyValueProviderFactory.MarkerPrefix;
            var marker = new TagBuilder("input") { TagRenderMode = TagRenderMode.SelfClosing };
            marker.Attributes.Add("type", "hidden");
            marker.Attributes.Add("name", markerPrefix + name);
            marker.Attributes.Add("value", "true");
            if (!string.IsNullOrEmpty(FormName))
            {
                marker.Attributes.Add("form", FormName);
            }

            if (effectiveDisabled)
            {
                marker.Attributes.Add("disabled", "disabled");
            }

            renderedContent.AppendHtml(marker);
        }

        output.Content.SetHtmlContent(renderedContent);

        ModuleScript.AppendOnce(output, ViewContext, "select.js");

        return FieldLayout.Stacked;
    }

    private TagBuilder RenderDefaultClear(SelectContext selectContext)
    {
        var button = new TagHelperOutput(
            "button",
            [
                new TagHelperAttribute("type", "button"),
                new TagHelperAttribute("data-size", selectContext.Size.GetDataAttributeText()),
                new TagHelperAttribute("class", "sa-select-clear"),
            ],
            (_, _) => Task.FromResult<TagHelperContent>(new DefaultTagHelperContent())
        );
        ButtonRenderingHelper.RenderAttributes(
            button,
            ButtonVariant.Ghost,
            ButtonSize.IconExtraSmall
        );
        button.Attributes.SetAttribute(
            "aria-label",
            string.IsNullOrEmpty(ClearLabel) ? DefaultClearLabel : ClearLabel
        );
        button.Content.AppendHtml(
            _iconOptions.RenderIcon(SemanticIconRole.Close, ("aria-hidden", "true"))
        );

        var clear = new TagBuilder("ui-select-clear");
        clear.Attributes.Add("data-slot", "select-clear");
        clear.InnerHtml.AppendHtml(button);
        return clear;
    }

    private TagBuilder RenderDefaultTrigger(SelectContext selectContext)
    {
        var button = new TagBuilder("button");
        button.Attributes.Add("type", "button");
        if (selectContext.TriggerId != null)
        {
            button.Attributes.Add("id", selectContext.TriggerId);
        }

        button.Attributes.Add("data-slot", "select-trigger");
        button.Attributes.Add("data-size", selectContext.Size.GetDataAttributeText());
        button.Attributes.Add(
            "class",
            JoinCssClasses("sa-select-trigger", selectContext.ClassNames?.Trigger)
        );

        foreach (var attribute in selectContext.TriggerAttributes)
        {
            button.Attributes[attribute.Name] = attribute.Value?.ToString() ?? string.Empty;
        }

        if (selectContext.Disabled)
        {
            button.Attributes["disabled"] = "disabled";
            button.Attributes["data-disabled"] = string.Empty;
        }
        else if (selectContext.ReadOnly)
        {
            button.Attributes["data-readonly"] = string.Empty;
            button.Attributes["aria-readonly"] = "true";
        }

        if (selectContext.Required)
        {
            button.Attributes["data-required"] = string.Empty;
        }

        var value = new TagBuilder("ui-select-value");
        value.Attributes.Add("data-slot", "select-value");
        value.Attributes.Add("class", "sa-select-value");
        button.InnerHtml.AppendHtml(value);
        button.InnerHtml.AppendHtml(
            _iconOptions.RenderIcon(
                SemanticIconRole.DropdownIndicator,
                ("class", "sa-select-trigger-icon"),
                ("aria-hidden", "true")
            )
        );

        var trigger = new TagBuilder("ui-select-trigger");
        if (selectContext.Disabled)
        {
            trigger.Attributes.Add("disabled", string.Empty);
        }

        trigger.InnerHtml.AppendHtml(button);
        return trigger;
    }

    private TagBuilder RenderItemsContent(
        SelectContext selectContext,
        IEnumerable<SelectListItem> items
    )
    {
        var content = new TagBuilder("ui-select-content");
        content.Attributes.Add("hidden", string.Empty);
        content.Attributes.Add("data-slot", "select-content");
        content.Attributes.Add(
            "class",
            JoinCssClasses("sa-select-content", selectContext.ClassNames?.Popover)
        );

        var itemList = items.ToList();
        var index = 0;
        while (index < itemList.Count)
        {
            var currentGroup = itemList[index].Group;
            if (currentGroup == null)
            {
                content.InnerHtml.AppendHtml(
                    RenderSelectListItem(selectContext, itemList[index], groupDisabled: false)
                );
                index++;
                continue;
            }

            var groupTag = new TagBuilder("ui-select-group");
            groupTag.Attributes.Add("data-slot", "select-group");
            groupTag.Attributes.Add("class", "sa-select-group");

            if (!string.IsNullOrEmpty(currentGroup.Name))
            {
                var label = new TagBuilder("ui-select-group-label");
                label.Attributes.Add("data-slot", "select-group-label");
                label.Attributes.Add("class", "sa-select-group-label");
                label.InnerHtml.Append(currentGroup.Name);
                groupTag.InnerHtml.AppendHtml(label);
            }

            while (index < itemList.Count && ReferenceEquals(itemList[index].Group, currentGroup))
            {
                groupTag.InnerHtml.AppendHtml(
                    RenderSelectListItem(
                        selectContext,
                        itemList[index],
                        groupDisabled: currentGroup.Disabled
                    )
                );
                index++;
            }

            content.InnerHtml.AppendHtml(groupTag);
        }

        return content;
    }

    private TagBuilder RenderSelectListItem(
        SelectContext selectContext,
        SelectListItem item,
        bool groupDisabled
    )
    {
        var itemValue = item.Value ?? item.Text ?? string.Empty;
        var selected = selectContext.TrySelect(itemValue, item.Selected);

        var option = new TagBuilder("ui-select-item");
        option.Attributes.Add("value", itemValue);
        option.Attributes.Add("data-slot", "select-item");
        option.Attributes.Add(
            "class",
            JoinCssClasses("sa-select-item", selectContext.ClassNames?.Item)
        );

        if (item.Disabled || groupDisabled)
        {
            option.Attributes.Add("disabled", string.Empty);
            option.Attributes.Add("data-disabled", string.Empty);
        }

        if (selected)
        {
            option.Attributes.Add("data-selected", string.Empty);
        }

        option.InnerHtml.Append(item.Text ?? string.Empty);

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
        option.InnerHtml.AppendHtml(indicator);

        return option;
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

    private (
        HashSet<string> NormalizedTargets,
        List<string> RawFallbacks,
        bool HasExplicitState
    ) ResolveSelectedValues(string? name, bool multiple, Type? valueType)
    {
        var normalized = new HashSet<string>(StringComparer.Ordinal);
        var raw = new List<string>();

        if (For != null)
        {
            if (
                name != null
                && ViewContext.ViewData.ModelState.TryGetValue(name, out var entry)
                && entry.RawValue != null
            )
            {
                foreach (var item in ChoiceGroupValue.Values(entry.RawValue))
                {
                    if (item == null)
                    {
                        continue;
                    }

                    var text = ChoiceGroupValue.Format(item);
                    if (text.Length > 0)
                    {
                        raw.Add(text);
                    }

                    normalized.Add(ChoiceGroupValue.Normalize(text, valueType));
                }

                return (normalized, raw, true);
            }

            foreach (var item in ChoiceGroupValue.Values(For.Model))
            {
                if (item == null)
                {
                    continue;
                }

                var text = ChoiceGroupValue.Format(item);
                raw.Add(text);
                normalized.Add(ChoiceGroupValue.Normalize(text, valueType));
            }

            return (normalized, raw, true);
        }

        if (Value != null)
        {
            var parts = multiple
                ? Value.Split(
                    ',',
                    StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries
                )
                : [Value];
            foreach (var part in parts)
            {
                raw.Add(part);
                normalized.Add(part);
            }

            return (normalized, raw, true);
        }

        return (normalized, raw, false);
    }
}
