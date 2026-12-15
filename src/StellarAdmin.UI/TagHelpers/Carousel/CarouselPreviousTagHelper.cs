using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Options;
using StellarAdmin.UI.Icons;

namespace StellarAdmin.UI;

/// <summary>
///     Renders the control that shows the previous page of an <c>&lt;sa-carousel&gt;</c>.
/// </summary>
/// <remarks>
///     Put a single button inside it, or leave it empty for an outline button with an arrow icon.
///     The button stays focusable when there's no page that way, with <c>aria-disabled</c> and
///     <c>data-disabled</c>.
/// </remarks>
[HtmlTargetElement("sa-carousel-previous")]
public sealed class CarouselPreviousTagHelper : StellarAdminTagHelperBase
{
    private readonly IconOptions _iconOptions;

    /// <summary>
    ///     Gets or sets the <c>id</c> of the carousel this control pages when it isn't inside
    ///     one.
    /// </summary>
    /// <value>
    ///     The <c>id</c> of an <c>&lt;sa-carousel&gt;</c>, or <see langword="null" /> to page the
    ///     carousel the control is in. The default is <see langword="null" />.
    /// </value>
    [HtmlAttributeName("for")]
    public string? For { get; set; }

    /// <summary>
    ///     Gets or sets the size of the button the control renders when it's empty.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the size of the button. The default is
    ///     <see cref="ButtonSize.IconSmall" />.
    /// </value>
    [HtmlAttributeName("size")]
    public ButtonSize? Size { get; set; }

    /// <summary>
    ///     Gets or sets the visual style of the button the control renders when it's empty.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the visual style of the button. The
    ///     default is <see cref="ButtonVariant.Outline" />.
    /// </value>
    [HtmlAttributeName("variant")]
    public ButtonVariant? Variant { get; set; }

    /// <summary>
    ///     Initializes a new instance of the <see cref="CarouselPreviousTagHelper" /> class.
    /// </summary>
    /// <param name="iconOptions">The icon options that supply the arrow icon.</param>
    public CarouselPreviousTagHelper(IOptions<IconOptions> iconOptions)
    {
        ArgumentNullException.ThrowIfNull(iconOptions);
        _iconOptions = iconOptions.Value;
    }

    /// <inheritdoc />
    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-carousel-previous";
        output.TagMode = TagMode.StartTagAndEndTag;

        output.Attributes.SetAttribute("data-slot", "carousel-previous");
        CarouselPartRendering.RenderFor(output, For);
        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-carousel-previous", output.GetUserSuppliedClass())
        );

        await CarouselPartRendering.RenderStepAsync(
            output,
            GetContext<CarouselContext>(context),
            _iconOptions,
            SemanticIconRole.CarouselPrevious,
            "Previous slide",
            Variant ?? ButtonVariant.Outline,
            Size ?? ButtonSize.IconSmall
        );
    }
}
