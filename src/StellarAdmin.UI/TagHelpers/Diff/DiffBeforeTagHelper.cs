using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Supplies the before value content for an <c>&lt;sa-diff-field&gt;</c>.
/// </summary>
[HtmlTargetElement("sa-diff-before", ParentTag = "sa-diff-field")]
public sealed class DiffBeforeTagHelper : StellarAdminTagHelperBase
{
    /// <inheritdoc />
    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var content = await output.GetChildContentAsync();

        if (GetContext<DiffFieldContext>(context) is { } fieldContext)
        {
            fieldContext.BeforeContent = content;
        }

        output.SuppressOutput();
    }
}
