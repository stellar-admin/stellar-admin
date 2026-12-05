using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders the content panel of an <c>&lt;sa-accordion-item&gt;</c>.
/// </summary>
[HtmlTargetElement("sa-accordion-panel")]
public sealed class AccordionPanelTagHelper : StellarAdminTagHelperBase
{
    /// <summary>
    ///     Gets or sets a value that indicates whether this closed panel stays findable with
    ///     <c>hidden="until-found"</c>.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> or <see langword="false" /> to override the accordion's setting,
    ///     or <see langword="null" /> to inherit it. The default is <see langword="null" />.
    /// </value>
    [HtmlAttributeName("hidden-until-found")]
    public bool? HiddenUntilFound { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether this closed panel stays in the page, hidden.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> or <see langword="false" /> to override the accordion's setting,
    ///     or <see langword="null" /> to inherit it. The default is <see langword="null" />.
    /// </value>
    [HtmlAttributeName("keep-mounted")]
    public bool? KeepMounted { get; set; }

    /// <inheritdoc />
    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var itemContext = GetContext<AccordionItemContext>(context);
        var isOpen = itemContext?.Open == true;
        var isDisabled = itemContext?.Disabled == true;
        var effectiveHiddenUntilFound = HiddenUntilFound ?? itemContext?.HiddenUntilFound == true;

        output.TagName = "ui-accordion-panel";
        output.TagMode = TagMode.StartTagAndEndTag;

        output.Attributes.SetAttribute("data-slot", "accordion-panel");

        if (KeepMounted is bool keepMounted)
        {
            output.Attributes.SetAttribute("keep-mounted", keepMounted ? "" : "false");
        }

        if (HiddenUntilFound is bool hiddenUntilFound)
        {
            output.Attributes.SetAttribute("hidden-until-found", hiddenUntilFound ? "" : "false");
        }

        if (!isOpen)
        {
            output.Attributes.SetAttribute(
                "hidden",
                effectiveHiddenUntilFound ? "until-found" : ""
            );
        }

        AccordionContext.RenderState(output, isOpen, isDisabled);

        var userClass = output.GetUserSuppliedClass();
        output.Attributes.SetAttribute("class", "sa-accordion-content");

        // Clear accordion contexts while rendering children so nested accordions track their own items
        var hadAccordionContext = context.Items.TryGetValue(
            typeof(AccordionContext),
            out var savedAccordionContext
        );
        var hadItemContext = context.Items.TryGetValue(
            typeof(AccordionItemContext),
            out var savedItemContext
        );
        context.Items.Remove(typeof(AccordionContext));
        context.Items.Remove(typeof(AccordionItemContext));

        TagHelperContent childContent;
        try
        {
            childContent = await output.GetChildContentAsync();
        }
        finally
        {
            if (hadAccordionContext)
            {
                context.Items[typeof(AccordionContext)] = savedAccordionContext!;
            }

            if (hadItemContext)
            {
                context.Items[typeof(AccordionItemContext)] = savedItemContext!;
            }
        }

        var innerTagBuilder = new TagBuilder("div");
        innerTagBuilder.Attributes.Add(
            "class",
            JoinCssClasses("sa-accordion-content-inner", userClass)
        );
        innerTagBuilder.InnerHtml.AppendHtml(childContent);

        output.Content.AppendHtml(innerTagBuilder);
    }
}
