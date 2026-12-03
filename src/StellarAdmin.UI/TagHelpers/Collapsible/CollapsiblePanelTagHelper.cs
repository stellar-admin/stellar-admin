using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders the content that an <c>&lt;sa-collapsible&gt;</c> shows and hides.
/// </summary>
[HtmlTargetElement("sa-collapsible-panel")]
public sealed class CollapsiblePanelTagHelper : StellarAdminTagHelperBase
{
    /// <summary>
    ///     Gets or sets a value that indicates whether the closed panel stays in the page, hidden.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> to keep the closed panel in the page, so the trigger's
    ///     <c>aria-controls</c> still points to it; otherwise, <see langword="false" />. The
    ///     default is <see langword="false" />.
    /// </value>
    [HtmlAttributeName("keep-mounted")]
    public bool? KeepMounted { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether the browser's find in page can match the text
    ///     of the closed panel and open it.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> to keep the closed panel findable; otherwise,
    ///     <see langword="false" />. The default is <see langword="false" />.
    /// </value>
    [HtmlAttributeName("hidden-until-found")]
    public bool? HiddenUntilFound { get; set; }

    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var collapsibleContext = GetContext<CollapsibleContext>(context);
        var open = collapsibleContext?.Open == true;

        output.TagName = "ui-collapsible-panel";
        output.TagMode = TagMode.StartTagAndEndTag;

        output.Attributes.SetAttribute("data-slot", "collapsible-panel");
        if (KeepMounted == true)
        {
            output.Attributes.SetAttribute("keep-mounted", "");
        }

        if (HiddenUntilFound == true)
        {
            output.Attributes.SetAttribute("hidden-until-found", "");
        }

        if (!open)
        {
            output.Attributes.SetAttribute("hidden", HiddenUntilFound == true ? "until-found" : "");
        }

        CollapsibleContext.RenderState(output, open, collapsibleContext?.Disabled == true);

        return Task.CompletedTask;
    }
}
