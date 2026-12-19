using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Groups data grid columns under a head that spans them.
/// </summary>
/// <remarks>
///     <para>
///         Place <c>sa-data-grid-column</c> elements in the group, and groups in a group to nest
///         them. The header gets a row for each level of groups. A column outside a group spans
///         the group rows.
///     </para>
///     <para>
///         The group's head isn't sortable; its columns keep their sort links. The <c>class</c>
///         applies to the group's head.
///     </para>
/// </remarks>
[HtmlTargetElement("sa-data-grid-column-group")]
public sealed class DataGridColumnGroupTagHelper : StellarAdminTagHelperBase
{
    /// <summary>
    ///     Gets or sets how the group aligns its head over its columns.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the alignment. The default is
    ///     <see cref="DataGridColumnGroupAlign.Center" />.
    /// </value>
    [HtmlAttributeName("align")]
    public DataGridColumnGroupAlign? Align { get; set; }

    /// <summary>
    ///     Gets or sets which edge of the grid the column group stays pinned to while scrolling
    ///     horizontally.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the frozen edge. The default is
    ///     <see cref="DataGridColumnFreeze.None" />.
    /// </value>
    /// <remarks>
    ///     Can only be set on top-level column groups. Freezing a top-level group freezes its
    ///     header and all of its child columns.
    /// </remarks>
    [HtmlAttributeName("freeze")]
    public DataGridColumnFreeze? Freeze { get; set; }

    /// <summary>
    ///     Gets or sets the group's head text.
    /// </summary>
    [HtmlAttributeName("title")]
    public string? Title { get; set; }

    /// <inheritdoc />
    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var cssClass = output.GetUserSuppliedClass();
        output.SuppressOutput();

        var gridContext = GetContext<DataGridContext>(context);
        if (gridContext is null)
        {
            return;
        }

        if (!gridContext.Collecting)
        {
            // In a row pass, the group's columns add their cells.
            await output.GetChildContentAsync(useCachedResult: false);
            return;
        }

        var parent = gridContext.CurrentGroup;
        if (Freeze is { } freeze && freeze != DataGridColumnFreeze.None && parent is not null)
        {
            throw new InvalidOperationException(
                "A nested <sa-data-grid-column-group> cannot set freeze; set freeze on the "
                    + "top-level <sa-data-grid-column-group> instead."
            );
        }

        gridContext.CurrentGroup = new DataGridColumnGroup
        {
            Title = string.IsNullOrEmpty(Title) ? null : Title,
            Align = Align ?? DataGridColumnGroupAlign.Center,
            Freeze = parent?.Freeze ?? Freeze ?? DataGridColumnFreeze.None,
            CssClass = string.IsNullOrEmpty(cssClass) ? null : cssClass,
            Parent = parent,
        };
        try
        {
            await output.GetChildContentAsync(useCachedResult: false);
        }
        finally
        {
            gridContext.CurrentGroup = parent;
        }
    }
}
