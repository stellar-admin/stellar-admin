using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders the group of indicators that show and select the pages of an
///     <c>&lt;sa-carousel&gt;</c>.
/// </summary>
/// <remarks>
///     Put one <c>&lt;sa-carousel-indicator&gt;</c> per slide inside it. Those past the page count
///     hide themselves. The group is a tablist: one Tab stop, with arrow keys to move between the
///     indicators. Name it with <c>aria-label</c>.
/// </remarks>
[HtmlTargetElement("sa-carousel-indicator-group")]
public sealed class CarouselIndicatorGroupTagHelper : StellarAdminTagHelperBase
{
    /// <summary>
    ///     Gets or sets the <c>id</c> of the carousel these indicators page when they aren't
    ///     inside one.
    /// </summary>
    /// <value>
    ///     The <c>id</c> of an <c>&lt;sa-carousel&gt;</c>, or <see langword="null" /> to page the
    ///     carousel the group is in. The default is <see langword="null" />.
    /// </value>
    [HtmlAttributeName("for")]
    public string? For { get; set; }

    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-carousel-indicator-group";
        output.TagMode = TagMode.StartTagAndEndTag;

        output.Attributes.SetAttribute("data-slot", "carousel-indicator-group");
        CarouselPartRendering.RenderFor(output, For);
        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-carousel-indicator-group", output.GetUserSuppliedClass())
        );

        return Task.CompletedTask;
    }
}
