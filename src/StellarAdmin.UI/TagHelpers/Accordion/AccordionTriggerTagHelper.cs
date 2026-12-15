using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Options;
using StellarAdmin.UI.Icons;

namespace StellarAdmin.UI;

/// <summary>
///     Renders the heading and trigger button of an <c>&lt;sa-accordion-item&gt;</c>.
/// </summary>
[HtmlTargetElement("sa-accordion-trigger")]
public sealed class AccordionTriggerTagHelper : StellarAdminTagHelperBase
{
    private readonly IconOptions _iconOptions;

    /// <summary>
    ///     Gets or sets a value that indicates whether this trigger is disabled.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> to prevent the trigger from opening or closing its item;
    ///     otherwise, <see langword="false" />. The trigger stays focusable. The default is
    ///     <see langword="false" />.
    /// </value>
    [HtmlAttributeName("disabled")]
    public bool? Disabled { get; set; }

    /// <summary>
    ///     Gets or sets the name of an icon shown in a tile before the trigger label.
    /// </summary>
    /// <value>
    ///     The name of the icon, or <see langword="null" /> to show no icon. The default is
    ///     <see langword="null" />.
    /// </value>
    /// <remarks>
    ///     The item's panel content is indented to line up with the title.
    /// </remarks>
    [HtmlAttributeName("icon")]
    public string? Icon { get; set; }

    /// <summary>
    ///     Initializes a new instance of the <see cref="AccordionTriggerTagHelper" /> class.
    /// </summary>
    /// <param name="iconOptions">The icon options that supply the expand indicator.</param>
    public AccordionTriggerTagHelper(IOptions<IconOptions> iconOptions)
    {
        ArgumentNullException.ThrowIfNull(iconOptions);
        _iconOptions = iconOptions.Value;
    }

    /// <inheritdoc />
    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var itemContext = GetContext<AccordionItemContext>(context);
        var isOpen = itemContext?.Open == true;
        var isDisabled = Disabled == true || itemContext?.Disabled == true;
        var isAriaDisabled = isDisabled || itemContext?.NonCollapsibleOpen == true;
        var headingTag = $"h{itemContext?.HeadingLevel ?? 3}";

        output.TagName = "button";
        output.TagMode = TagMode.StartTagAndEndTag;

        output.Attributes.SetAttribute("type", "button");
        output.Attributes.SetAttribute("data-slot", "accordion-trigger");
        output.Attributes.SetAttribute("aria-expanded", isOpen ? "true" : "false");

        if (isAriaDisabled)
        {
            output.Attributes.SetAttribute("aria-disabled", "true");
        }

        AccordionContext.RenderState(output, isOpen, isDisabled);

        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-accordion-trigger", output.GetUserSuppliedClass())
        );

        var header = new TagBuilder("ui-accordion-header");
        var heading = new TagBuilder(headingTag);
        heading.AddCssClass("sa-accordion-header");
        heading.Attributes["data-slot"] = "accordion-header";
        heading.Attributes[isOpen ? "data-open" : "data-closed"] = "";

        if (isDisabled)
        {
            heading.Attributes["data-disabled"] = "";
        }

        var trigger = new TagBuilder("ui-accordion-trigger");
        if (Disabled == true)
        {
            trigger.Attributes["disabled"] = "";
        }

        output.PreElement.AppendHtml(header.RenderStartTag());
        output.PreElement.AppendHtml(heading.RenderStartTag());
        output.PreElement.AppendHtml(trigger.RenderStartTag());

        output.PostElement.AppendHtml(trigger.RenderEndTag());
        output.PostElement.AppendHtml(heading.RenderEndTag());
        output.PostElement.AppendHtml(header.RenderEndTag());

        // Render the content, after the icon's tile when there is one
        var content = await output.GetChildContentAsync();
        if (string.IsNullOrWhiteSpace(Icon))
        {
            output.Content.AppendHtml(content);
        }
        else
        {
            var mediaTagBuilder = new TagBuilder("span");
            mediaTagBuilder.AddCssClass("sa-accordion-trigger-media");
            mediaTagBuilder.InnerHtml.AppendHtml(_iconOptions.RenderIcon(Icon));

            var labelTagBuilder = new TagBuilder("span");
            labelTagBuilder.AddCssClass("sa-accordion-trigger-label");
            labelTagBuilder.InnerHtml.AppendHtml(mediaTagBuilder);
            labelTagBuilder.InnerHtml.AppendHtml(content);
            output.Content.AppendHtml(labelTagBuilder);
        }

        // Render the expand indicator
        var iconTagBuilder = new TagBuilder("span");
        iconTagBuilder.AddCssClass("sa-accordion-trigger-icon");
        iconTagBuilder.Attributes["aria-hidden"] = "true";
        iconTagBuilder.InnerHtml.AppendHtml(
            _iconOptions.RenderIcon(SemanticIconRole.AccordionIndicator)
        );
        output.Content.AppendHtml(iconTagBuilder);
    }
}
