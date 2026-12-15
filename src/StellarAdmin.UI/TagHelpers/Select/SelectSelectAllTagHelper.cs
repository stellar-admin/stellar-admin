using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Options;
using StellarAdmin.UI.Icons;

namespace StellarAdmin.UI;

/// <summary>
///     Renders an option in a multi-select that selects or clears every enabled item in its scope.
/// </summary>
/// <remarks>
///     Inside an <c>&lt;sa-select-group&gt;</c>, it applies to that group; otherwise it applies to
///     every enabled item in the select.
/// </remarks>
[HtmlTargetElement("sa-select-select-all")]
public sealed class SelectSelectAllTagHelper : StellarAdminTagHelperBase
{
    private const string DefaultLabel = "Select all";

    private const string IndeterminateSvg =
        """<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M5 12h14" /></svg>""";

    private readonly IconOptions _iconOptions;

    /// <summary>
    ///     Initializes a new instance of the <see cref="SelectSelectAllTagHelper" /> class.
    /// </summary>
    /// <param name="iconOptions">The icon options that supply the check icon.</param>
    public SelectSelectAllTagHelper(IOptions<IconOptions> iconOptions)
    {
        ArgumentNullException.ThrowIfNull(iconOptions);
        _iconOptions = iconOptions.Value;
    }

    /// <inheritdoc />
    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-select-select-all";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("data-slot", "select-select-all");
        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-select-select-all", output.GetUserSuppliedClass())
        );

        var childContent = await output.GetChildContentAsync();
        if (childContent.IsEmptyOrWhiteSpace)
        {
            output.Content.Append(DefaultLabel);
        }
        else
        {
            output.Content.SetHtmlContent(childContent);
        }

        var check = new TagBuilder("span");
        check.Attributes.Add("aria-hidden", "true");
        check.Attributes.Add("class", "sa-select-select-all-indicator sa-select-select-all-check");
        check.InnerHtml.AppendHtml(
            _iconOptions.RenderIcon(SemanticIconRole.MenuItemSelected, ("aria-hidden", "true"))
        );

        var mixed = new TagBuilder("span");
        mixed.Attributes.Add("aria-hidden", "true");
        mixed.Attributes.Add("class", "sa-select-select-all-indicator sa-select-select-all-mixed");
        mixed.InnerHtml.AppendHtml(IndeterminateSvg);

        output.Content.AppendHtml(check);
        output.Content.AppendHtml(mixed);
    }
}
