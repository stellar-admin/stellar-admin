using System.Globalization;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders an indicator that shows and selects a page of an <c>&lt;sa-carousel&gt;</c>.
/// </summary>
/// <remarks>
///     Put it inside an <c>&lt;sa-carousel-indicator-group&gt;</c>. Leave it empty for a dot
///     button, named by the indicator's <c>aria-label</c>, or put a single button inside it. The
///     current page's button has <c>aria-selected</c> and <c>data-selected</c>.
/// </remarks>
[HtmlTargetElement("sa-carousel-indicator")]
public sealed class CarouselIndicatorTagHelper : StellarAdminTagHelperBase
{
    /// <summary>
    ///     Gets or sets the page the indicator shows and selects.
    /// </summary>
    /// <value>
    ///     The page, from 1, or <see langword="null" /> to infer it from the indicators' order.
    ///     The default is <see langword="null" />.
    /// </value>
    [HtmlAttributeName("page")]
    public int? Page { get; set; }

    /// <inheritdoc />
    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-carousel-indicator";
        output.TagMode = TagMode.StartTagAndEndTag;

        output.Attributes.SetAttribute("data-slot", "carousel-indicator");
        if (Page is { } page)
        {
            output.Attributes.SetAttribute("page", page.ToString(CultureInfo.InvariantCulture));
        }

        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-carousel-indicator", output.GetUserSuppliedClass())
        );

        var carouselContext = GetContext<CarouselContext>(context);
        var effectivePage = Page;
        if (carouselContext is not null)
        {
            carouselContext.IndicatorCount++;
            effectivePage ??= carouselContext.IndicatorCount;
        }

        var content = await output.GetChildContentAsync();
        if (!content.IsEmptyOrWhiteSpace)
        {
            output.Content.SetHtmlContent(content);
            return;
        }

        var button = CarouselPartRendering.CreateButton(output, "sa-carousel-indicator-dot", null);

        // ui-sdk's selected state, written for the first paint; ui-sdk owns it once it upgrades
        var selected = effectivePage == carouselContext?.DefaultPage;
        button.Attributes["aria-selected"] = selected ? "true" : "false";
        if (selected)
        {
            button.Attributes["data-selected"] = "";
        }

        output.Content.SetHtmlContent(button);
    }
}
