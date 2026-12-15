using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Options;
using StellarAdmin.UI.Icons;

namespace StellarAdmin.UI;

/// <summary>
///     Renders the button that opens and closes a select's popup list.
/// </summary>
/// <remarks>
///     When empty, renders an <c>&lt;sa-select-value&gt;</c> and dropdown indicator automatically.
///     Place <c>&lt;sa-select-value-icon&gt;</c> and <c>&lt;sa-select-value&gt;</c> inside to
///     customize the trigger display.
/// </remarks>
[HtmlTargetElement("sa-select-trigger")]
public sealed class SelectTriggerTagHelper : StellarAdminTagHelperBase
{
    private readonly IconOptions _iconOptions;

    /// <summary>
    ///     Initializes a new instance of the <see cref="SelectTriggerTagHelper" /> class.
    /// </summary>
    /// <param name="iconOptions">The icon options that supply the dropdown indicator.</param>
    public SelectTriggerTagHelper(IOptions<IconOptions> iconOptions)
    {
        ArgumentNullException.ThrowIfNull(iconOptions);
        _iconOptions = iconOptions.Value;
    }

    /// <summary>
    ///     Gets or sets a value that indicates whether the trigger is disabled.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the trigger can't open the list; otherwise,
    ///     <see langword="false" />. The default is <see langword="false" />.
    /// </value>
    [HtmlAttributeName("disabled")]
    public bool? Disabled { get; set; }

    /// <summary>
    ///     Gets or sets the <c>id</c> of the <c>&lt;sa-select&gt;</c> that the trigger opens from
    ///     outside it.
    /// </summary>
    [HtmlAttributeName("for")]
    public string? For { get; set; }

    /// <summary>
    ///     Gets or sets the size of the trigger.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the size. The default is the enclosing
    ///     select's size, or <see cref="SelectSize.Default" />.
    /// </value>
    [HtmlAttributeName("size")]
    public SelectSize? Size { get; set; }

    /// <inheritdoc />
    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var selectContext = GetContext<SelectContext>(context);
        if (selectContext != null)
        {
            selectContext.HasTrigger = true;
        }

        var effectiveSize = Size ?? selectContext?.Size ?? SelectSize.Default;
        var effectiveDisabled = Disabled == true || selectContext?.Disabled == true;
        var effectiveReadOnly = !effectiveDisabled && selectContext?.ReadOnly == true;
        var effectiveRequired = selectContext?.Required == true;

        output.TagName = "button";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("type", "button");
        output.Attributes.SetAttribute("data-slot", "select-trigger");
        output.Attributes.SetAttribute("data-size", effectiveSize.GetDataAttributeText());

        if (selectContext != null)
        {
            if (selectContext.TriggerId != null && !output.Attributes.ContainsName("id"))
            {
                output.Attributes.SetAttribute("id", selectContext.TriggerId);
            }

            foreach (var attribute in selectContext.TriggerAttributes)
            {
                if (!output.Attributes.ContainsName(attribute.Name))
                {
                    output.Attributes.SetAttribute(attribute);
                }
            }
        }

        if (effectiveDisabled)
        {
            output.Attributes.SetAttribute("disabled", "disabled");
            output.Attributes.SetAttribute("data-disabled", "");
        }
        else if (effectiveReadOnly)
        {
            output.Attributes.SetAttribute("data-readonly", "");
            output.Attributes.SetAttribute("aria-readonly", "true");
        }

        if (effectiveRequired)
        {
            output.Attributes.SetAttribute("data-required", "");
        }

        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses(
                "sa-select-trigger",
                selectContext?.ClassNames?.Trigger,
                output.GetUserSuppliedClass()
            )
        );

        var childContent = await output.GetChildContentAsync();
        if (childContent.IsEmptyOrWhiteSpace)
        {
            var value = new TagBuilder("ui-select-value");
            value.Attributes.Add("data-slot", "select-value");
            value.Attributes.Add("class", "sa-select-value");
            output.Content.AppendHtml(value);
        }
        else
        {
            output.Content.SetHtmlContent(childContent);
        }

        output.Content.AppendHtml(
            _iconOptions.RenderIcon(
                SemanticIconRole.DropdownIndicator,
                ("class", "sa-select-trigger-icon"),
                ("aria-hidden", "true")
            )
        );

        var wrapper = new TagBuilder("ui-select-trigger");
        if (!string.IsNullOrEmpty(For))
        {
            wrapper.Attributes["for"] = For;
        }

        if (Disabled == true || selectContext?.Disabled == true)
        {
            wrapper.Attributes["disabled"] = string.Empty;
        }

        output.PreElement.AppendHtml(wrapper.RenderStartTag());
        output.PostElement.AppendHtml("</ui-select-trigger>");
    }
}
