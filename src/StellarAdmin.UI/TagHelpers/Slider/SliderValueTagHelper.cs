using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders the current value of a slider, which updates as the slider moves.
/// </summary>
/// <remarks>
///     Place it inside a <c>&lt;sa-slider&gt;</c>. A range shows its values joined with a dash.
///     Values are formatted in the slider's <c>locale</c>. Requires <c>stellar-admin.js</c>.
/// </remarks>
[HtmlTargetElement("sa-slider-value", TagStructure = TagStructure.WithoutEndTag)]
public sealed class SliderValueTagHelper : StellarAdminTagHelperBase
{
    /// <inheritdoc />
    /// <exception cref="InvalidOperationException">
    ///     The value isn't inside a <c>&lt;sa-slider&gt;</c>.
    /// </exception>
    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        _ =
            GetContext<SliderContext>(context)
            ?? throw new InvalidOperationException(
                "<sa-slider-value> must be placed inside <sa-slider>."
            );

        output.TagName = "ui-slider-value";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-slider-value", output.GetUserSuppliedClass())
        );
        // ui-sdk fills an empty value, and keeps text written into it
        output.Content.SetContent(string.Empty);
    }
}
