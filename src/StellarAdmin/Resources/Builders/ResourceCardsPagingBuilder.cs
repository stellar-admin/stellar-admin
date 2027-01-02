using StellarAdmin.Diagnostics;
using StellarAdmin.Resources.Options;

namespace StellarAdmin.Resources.Builders;

/// <summary>
///     Configures paging on a cards data layout.
/// </summary>
public sealed class ResourceCardsPagingBuilder
{
    private readonly Action<Action<ResourcePagingOptions>> _configure;

    /// <summary>
    ///     Sets the number of cards per page when the user hasn't chosen a page size.
    /// </summary>
    /// <value>
    ///     The number of cards per page. The default is 12.
    /// </value>
    /// <remarks>
    ///     The page size must be one of <see cref="PageSizes" />.
    /// </remarks>
    public int PageSize
    {
        set
        {
            var source = ConfigurationSource.Capture();
            _configure(paging =>
            {
                paging.PageSize = value;
                paging.PageSizeSource = source;
            });
        }
    }

    /// <summary>
    ///     Sets the page sizes the user can choose from.
    /// </summary>
    /// <value>
    ///     The page sizes. The default is 12, 24, 48 and 96.
    /// </value>
    /// <remarks>
    ///     The page sizes must be positive and distinct, and include <see cref="PageSize" />.
    /// </remarks>
    /// <exception cref="ArgumentNullException">
    ///     The value is <see langword="null" />.
    /// </exception>
    public IReadOnlyList<int> PageSizes
    {
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            var sizes = value.ToArray();
            var source = ConfigurationSource.Capture();
            _configure(paging =>
            {
                paging.PageSizes = sizes.ToArray();
                paging.PageSizesSource = source;
            });
        }
    }

    internal ResourceCardsPagingBuilder(Action<Action<ResourcePagingOptions>> configure) =>
        _configure = configure;
}
