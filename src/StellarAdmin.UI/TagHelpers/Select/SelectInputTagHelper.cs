using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Options;
using StellarAdmin.UI.Icons;

namespace StellarAdmin.UI;

/// <summary>
///     Renders the search input inside a searchable select's popup.
/// </summary>
/// <remarks>
///     Place inside <c>&lt;sa-select-content&gt;</c> above <c>&lt;sa-select-list&gt;</c>. Other
///     attributes, such as <c>placeholder</c> and <c>aria-label</c>, are rendered on the input.
/// </remarks>
[HtmlTargetElement("sa-select-input", TagStructure = TagStructure.WithoutEndTag)]
public sealed class SelectInputTagHelper : StellarAdminTagHelperBase
{
    private readonly IconOptions _iconOptions;

    /// <summary>
    ///     Initializes a new instance of the <see cref="SelectInputTagHelper" /> class.
    /// </summary>
    /// <param name="iconOptions">The icon options that supply the search icon.</param>
    public SelectInputTagHelper(IOptions<IconOptions> iconOptions)
    {
        ArgumentNullException.ThrowIfNull(iconOptions);
        _iconOptions = iconOptions.Value;
    }

    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "input";
        output.TagMode = TagMode.StartTagOnly;

        if (!output.Attributes.ContainsName("type"))
        {
            output.Attributes.SetAttribute("type", "text");
        }

        if (!output.Attributes.ContainsName("aria-label"))
        {
            output.Attributes.SetAttribute("aria-label", "Search options");
        }

        output.Attributes.SetAttribute("autocomplete", "off");
        output.Attributes.SetAttribute("autocorrect", "off");
        output.Attributes.SetAttribute("spellcheck", "false");
        output.Attributes.SetAttribute("data-slot", "select-input");
        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-select-input", output.GetUserSuppliedClass())
        );

        var wrapper = new TagBuilder("div");
        wrapper.Attributes["data-slot"] = "select-input-wrapper";
        wrapper.Attributes["class"] = "sa-select-input-wrapper";

        var inputGroup = new TagBuilder("div");
        inputGroup.Attributes["role"] = "group";
        inputGroup.Attributes["data-slot"] = "input-group";
        inputGroup.Attributes["class"] = JoinCssClasses("sa-input-group", "sa-select-input-group");

        var addon = new TagBuilder("div");
        addon.Attributes["role"] = "group";
        addon.Attributes["data-slot"] = "input-group-addon";
        addon.Attributes["data-align"] = "start";
        addon.Attributes["class"] = "sa-input-group-addon";
        addon.InnerHtml.AppendHtml(
            _iconOptions.RenderIcon(
                SemanticIconRole.Search,
                ("class", "sa-select-input-icon"),
                ("aria-hidden", "true")
            )
        );

        output.PreElement.AppendHtml(wrapper.RenderStartTag());
        output.PreElement.AppendHtml(inputGroup.RenderStartTag());
        output.PreElement.AppendHtml("<ui-select-input>");
        output.PostElement.AppendHtml("</ui-select-input>");
        output.PostElement.AppendHtml(addon);
        output.PostElement.AppendHtml(inputGroup.RenderEndTag());
        output.PostElement.AppendHtml(wrapper.RenderEndTag());

        return Task.CompletedTask;
    }
}
