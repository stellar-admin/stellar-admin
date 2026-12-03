using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders a line between groups of menu items.
/// </summary>
[HtmlTargetElement("sa-menu-separator")]
public sealed class MenuSeparatorTagHelper : StellarAdminTagHelperBase
{
    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        MenuInternals.RenderSeparator(output);

        return Task.CompletedTask;
    }
}
