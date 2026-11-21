using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Groups <c>sa-dropdown-menu-radio-item</c> elements so that only one can be selected.
/// </summary>
[HtmlTargetElement("sa-dropdown-menu-radio-group")]
public sealed class DropdownMenuRadioGroupTagHelper : StellarAdminTagHelperBase
{
    /// <summary>
    ///     Gets or sets the value of the selected item.
    /// </summary>
    [HtmlAttributeName("value")]
    public string? Value { get; set; }

    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-menu-radio-group";
        output.TagMode = TagMode.StartTagAndEndTag;

        SetContext(context, new DropdownMenuGroupContext());

        if (Value != null)
        {
            output.Attributes.SetAttribute("default-value", Value);
        }

        var userClass = output.GetUserSuppliedClass();
        if (!string.IsNullOrEmpty(userClass))
        {
            output.Attributes.SetAttribute("class", userClass);
        }

        return Task.CompletedTask;
    }
}
