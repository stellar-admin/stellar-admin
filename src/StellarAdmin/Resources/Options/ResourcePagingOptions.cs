using StellarAdmin.Diagnostics;

namespace StellarAdmin.Resources.Options;

/// <summary>
///     Stores the paging configuration of the index page.
/// </summary>
public sealed class ResourcePagingOptions
{
    internal static readonly int[] DefaultCardsPageSizes = [12, 24, 48, 96];

    /// <summary>
    ///     Gets the number of records per page when the user hasn't picked a page size.
    /// </summary>
    /// <value>
    ///     The number of records. The default is 25 for tables and 12 for cards.
    /// </value>
    /// <remarks>
    ///     The value must be one of <see cref="PageSizes" />.
    /// </remarks>
    public int PageSize { get; internal set; } = 25;

    /// <summary>
    ///     Gets the page sizes the user can pick from.
    /// </summary>
    /// <value>
    ///     The page sizes. The default is 10, 25, 50 and 100 for tables, and 12, 24, 48 and 96 for
    ///     cards.
    /// </value>
    /// <remarks>
    ///     The sizes must be positive and distinct, and there must be at least one.
    /// </remarks>
    public IReadOnlyList<int> PageSizes { get; internal set; } = [10, 25, 50, 100];

    internal ConfigurationSource? PageSizeSource { get; set; }

    internal ConfigurationSource? PageSizesSource { get; set; }

    internal static ResourcePagingOptions CreateCardsDefaults() =>
        new() { PageSize = 12, PageSizes = DefaultCardsPageSizes };
}
