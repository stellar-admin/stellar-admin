using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Wraps the button that opens and closes an <c>&lt;sa-collapsible&gt;</c>.
/// </summary>
/// <remarks>
///     Put a single button inside it, such as an <c>&lt;sa-button&gt;</c>. The button's
///     <c>aria-expanded</c> says whether the panel is open.
/// </remarks>
[HtmlTargetElement("sa-collapsible-trigger")]
public sealed class CollapsibleTriggerTagHelper : StellarAdminTagHelperBase
{
    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-collapsible-trigger";
        output.TagMode = TagMode.StartTagAndEndTag;

        output.Attributes.SetAttribute("data-slot", "collapsible-trigger");
        var collapsibleContext = GetContext<CollapsibleContext>(context);
        CollapsibleContext.RenderState(
            output,
            collapsibleContext?.Open == true,
            collapsibleContext?.Disabled == true
        );

        return Task.CompletedTask;
    }
}
