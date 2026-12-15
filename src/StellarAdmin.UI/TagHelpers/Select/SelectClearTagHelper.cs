using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Options;
using StellarAdmin.UI.Icons;

namespace StellarAdmin.UI;

/// <summary>
///     Renders a button beside a select trigger that clears the current selection.
/// </summary>
/// <remarks>
///     Place <c>&lt;sa-select-clear&gt;</c> directly inside <c>&lt;sa-select&gt;</c> beside
///     <c>&lt;sa-select-trigger&gt;</c>, never inside the trigger button.
/// </remarks>
[HtmlTargetElement("sa-select-clear")]
public sealed class SelectClearTagHelper : StellarAdminTagHelperBase
{
    private const string DefaultAriaLabel = "Clear selection";

    private readonly IconOptions _iconOptions;

    /// <summary>
    ///     Initializes a new instance of the <see cref="SelectClearTagHelper" /> class.
    /// </summary>
    /// <param name="iconOptions">The icon options that supply the close icon.</param>
    public SelectClearTagHelper(IOptions<IconOptions> iconOptions)
    {
        ArgumentNullException.ThrowIfNull(iconOptions);
        _iconOptions = iconOptions.Value;
    }

    /// <summary>
    ///     Gets or sets a value that indicates whether the clear button stays mounted while nothing
    ///     is selected.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> to keep the button in the DOM when empty; otherwise,
    ///     <see langword="false" />. The default is <see langword="false" />.
    /// </value>
    [HtmlAttributeName("keep-mounted")]
    public bool? KeepMounted { get; set; }

    /// <summary>
    ///     Gets or sets the size of the clear button.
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
        var effectiveSize = Size ?? selectContext?.Size ?? SelectSize.Default;

        output.TagName = "button";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("type", "button");
        output.Attributes.SetAttribute("data-size", effectiveSize.GetDataAttributeText());

        var userClass = output.GetUserSuppliedClass();
        output.Attributes.SetAttribute("class", JoinCssClasses("sa-select-clear", userClass));
        ButtonRenderingHelper.RenderAttributes(
            output,
            ButtonVariant.Ghost,
            ButtonSize.IconExtraSmall
        );

        if (!output.Attributes.ContainsName("aria-label"))
        {
            output.Attributes.SetAttribute("aria-label", DefaultAriaLabel);
        }

        var childContent = await output.GetChildContentAsync();
        if (childContent.IsEmptyOrWhiteSpace)
        {
            output.Content.AppendHtml(
                _iconOptions.RenderIcon(SemanticIconRole.Close, ("aria-hidden", "true"))
            );
        }
        else
        {
            output.Content.SetHtmlContent(childContent);
        }

        var wrapper = new TagBuilder("ui-select-clear");
        wrapper.Attributes["data-slot"] = "select-clear";
        if (KeepMounted == true)
        {
            wrapper.Attributes["keep-mounted"] = string.Empty;
        }

        output.PreElement.AppendHtml(wrapper.RenderStartTag());
        output.PostElement.AppendHtml("</ui-select-clear>");
    }
}
