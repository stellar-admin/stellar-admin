using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Groups related items in a menu.
/// </summary>
[HtmlTargetElement("sa-menu-group")]
public sealed class MenuGroupTagHelper : StellarAdminTagHelperBase
{
    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-menu-group";
        output.TagMode = TagMode.StartTagAndEndTag;

        SetContext(context, new MenuGroupContext());

        var userClass = output.GetUserSuppliedClass();
        if (!string.IsNullOrEmpty(userClass))
        {
            output.Attributes.SetAttribute("class", userClass);
        }

        return Task.CompletedTask;
    }
}
