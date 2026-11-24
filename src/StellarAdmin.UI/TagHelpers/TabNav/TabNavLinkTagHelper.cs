using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders a link in a <c>&lt;sa-tab-nav&gt;</c>.
/// </summary>
[HtmlTargetElement("sa-tab-nav-link")]
public sealed class TabNavLinkTagHelper : StellarAdminAnchorTagHelperBase
{
    private readonly IHtmlGenerator _htmlGenerator;

    /// <summary>
    ///     Gets or sets a value that indicates whether the link is disabled.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the link is disabled and doesn't link anywhere; otherwise,
    ///     <see langword="false" />. The default is <see langword="false" />.
    /// </value>
    [HtmlAttributeName("disabled")]
    public bool? Disabled { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether the link is the current one.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the link is the current one; otherwise,
    ///     <see langword="false" />. By default, the link is the current one when its page or
    ///     action routing attributes match the current request.
    /// </value>
    [HtmlAttributeName("active")]
    public bool? Active { get; set; }

    /// <summary>
    ///     Initializes a new instance of the <see cref="TabNavLinkTagHelper" /> class.
    /// </summary>
    /// <param name="htmlGenerator">
    ///     The generator that resolves the link's <c>href</c> from its routing attributes.
    /// </param>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="htmlGenerator" /> is <see langword="null" />.
    /// </exception>
    public TabNavLinkTagHelper(IHtmlGenerator htmlGenerator)
    {
        _htmlGenerator = htmlGenerator ?? throw new ArgumentNullException(nameof(htmlGenerator));
    }

    /// <inheritdoc />
    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var effectiveDisabled = Disabled ?? false;

        output.TagName = "a";
        output.TagMode = TagMode.StartTagAndEndTag;

        await ApplyRouteAttributesAsync(_htmlGenerator, context, output);

        output.Attributes.SetAttribute("data-slot", "tab-nav-link");
        if (Active ?? IsActiveRoute())
        {
            output.Attributes.SetAttribute("aria-current", "page");
        }

        if (effectiveDisabled)
        {
            output.Attributes.RemoveAll("href");
            output.Attributes.SetAttribute("aria-disabled", "true");
            output.Attributes.SetAttribute("data-disabled", "");
        }

        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-tabs-trigger", output.GetUserSuppliedClass())
        );

        output.Content.AppendHtml(await output.GetChildContentAsync());
    }
}
