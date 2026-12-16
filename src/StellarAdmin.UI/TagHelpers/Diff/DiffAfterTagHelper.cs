using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Supplies the after value content for an <c>&lt;sa-diff-field&gt;</c>.
/// </summary>
[HtmlTargetElement("sa-diff-after", ParentTag = "sa-diff-field")]
public sealed class DiffAfterTagHelper : StellarAdminTagHelperBase
{
    /// <inheritdoc />
    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var content = await output.GetChildContentAsync();

        if (GetContext<DiffFieldContext>(context) is { } fieldContext)
        {
            fieldContext.AfterContent = content;
        }

        output.SuppressOutput();
    }
}
