using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Defines a column inside a <c>&lt;sa-repeater&gt;</c> using the table layout.
/// </summary>
[HtmlTargetElement("sa-repeater-column", ParentTag = "sa-repeater")]
public sealed class RepeaterColumnTagHelper : StellarAdminTagHelperBase
{
    /// <summary>
    ///     Gets or sets how the column aligns its header and cells.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the alignment. The default is
    ///     <see cref="RepeaterColumnAlign.Start" />.
    /// </value>
    [HtmlAttributeName("align")]
    public RepeaterColumnAlign? Align { get; set; }

    /// <summary>
    ///     Gets or sets the column header text.
    /// </summary>
    [HtmlAttributeName("title")]
    public string? Title { get; set; }

    /// <inheritdoc />
    /// <exception cref="InvalidOperationException">
    ///     The column is not placed directly inside a <c>&lt;sa-repeater&gt;</c>.
    /// </exception>
    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var repeaterContext =
            GetContext<RepeaterContext>(context)
            ?? throw new InvalidOperationException(
                "<sa-repeater-column> must be used inside <sa-repeater>."
            );

        var column = new RepeaterColumnDefinition
        {
            Title = Title,
            Align = Align ?? RepeaterColumnAlign.Start,
            CssClass = output.GetUserSuppliedClass(),
        };

        if (repeaterContext.Collecting)
        {
            repeaterContext.Columns.Add(column);
            output.SuppressOutput();
            return;
        }

        var content = await output.GetChildContentAsync(useCachedResult: false);
        repeaterContext.CurrentRowCells.Add((column, content));
        output.SuppressOutput();
    }
}
