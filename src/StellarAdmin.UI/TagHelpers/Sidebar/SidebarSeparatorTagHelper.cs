using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders a horizontal line that divides sections of a sidebar.
/// </summary>
[HtmlTargetElement("sa-sidebar-separator")]
public sealed class SidebarSeparatorTagHelper : StellarAdminTagHelperBase
{
    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.Attributes.SetAttribute("data-slot", "sidebar-separator");
        output.Attributes.SetAttribute("data-sidebar", "separator");
        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-sidebar-separator", output.GetUserSuppliedClass())
        );

        SeparatorRenderingHelper.Render(output, SeparatorOrientation.Horizontal);

        return Task.CompletedTask;
    }
}
