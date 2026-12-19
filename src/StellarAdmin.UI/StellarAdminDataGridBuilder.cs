namespace StellarAdmin.UI;

/// <summary>
///     Configures the defaults for data grids across the application.
/// </summary>
public sealed class StellarAdminDataGridBuilder
{
    private readonly StellarAdminDataGridOptions _options;

    /// <summary>
    ///     Gets or sets how frozen columns are visually separated from scrolling columns when a
    ///     data grid doesn't set its own emphasis.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the emphasis. The default is
    ///     <see cref="DataGridFrozenEmphasis.Tinted" />.
    /// </value>
    public DataGridFrozenEmphasis FrozenEmphasis
    {
        get => _options.FrozenEmphasis;
        set => _options.FrozenEmphasis = value;
    }

    internal StellarAdminDataGridBuilder(StellarAdminDataGridOptions options)
    {
        _options = options;
    }
}
