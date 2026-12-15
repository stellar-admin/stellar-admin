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
    ///     Sets the number of cards per page.
    /// </summary>
    /// <value>
    ///     The number of cards per page. The default is 25.
    /// </value>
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

    internal ResourceCardsPagingBuilder(Action<Action<ResourcePagingOptions>> configure) =>
        _configure = configure;
}
