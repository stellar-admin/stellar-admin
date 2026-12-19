namespace StellarAdmin.UI;

/// <summary>
///     Provides the defaults for data grids across the application.
/// </summary>
/// <seealso cref="StellarAdminUIBuilder.ConfigureDataGrids" />
public sealed class StellarAdminDataGridOptions
{
    /// <summary>
    ///     Gets or sets how frozen columns are visually separated from scrolling columns when a
    ///     data grid doesn't set its own emphasis.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the emphasis. The default is
    ///     <see cref="DataGridFrozenEmphasis.Tinted" />.
    /// </value>
    public DataGridFrozenEmphasis FrozenEmphasis { get; set; } = DataGridFrozenEmphasis.Tinted;
}
