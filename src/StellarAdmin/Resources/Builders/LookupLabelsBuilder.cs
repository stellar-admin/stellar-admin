using Microsoft.Extensions.DependencyInjection;
using StellarAdmin.Resources.Options;

namespace StellarAdmin.Resources.Builders;

/// <summary>
///     Configures the default text of lookup editors.
/// </summary>
public sealed class LookupLabelsBuilder
{
    private readonly IServiceCollection _services;

    /// <summary>
    ///     Sets the callback that generates the lookup's placeholder text when nothing is selected.
    /// </summary>
    /// <value>
    ///     The default returns <c>Choose</c> followed by the field label, such as <c>Choose
    ///     country</c> for a field labelled <c>Country</c>.
    /// </value>
    /// <exception cref="ArgumentNullException">
    ///     The value is <see langword="null" />.
    /// </exception>
    public Func<LookupLabelContext, string> ChooseLabel
    {
        set
        {
            ArgumentNullException.ThrowIfNull(value);

            _services.Configure<ResourceLabelOptions>(options =>
                options.Lookup.ChooseLabel = value
            );
        }
    }

    /// <summary>
    ///     Sets the callback that generates the lookup's clear button label for screen readers.
    /// </summary>
    /// <value>
    ///     The default returns <c>Clear</c> followed by the field label.
    /// </value>
    /// <exception cref="ArgumentNullException">
    ///     The value is <see langword="null" />.
    /// </exception>
    public Func<LookupLabelContext, string> ClearLabel
    {
        set
        {
            ArgumentNullException.ThrowIfNull(value);

            _services.Configure<ResourceLabelOptions>(options => options.Lookup.ClearLabel = value);
        }
    }

    /// <summary>
    ///     Sets the callback that generates the lookup's create button label.
    /// </summary>
    /// <value>
    ///     The default returns <c>New</c>.
    /// </value>
    /// <exception cref="ArgumentNullException">
    ///     The value is <see langword="null" />.
    /// </exception>
    public Func<LookupLabelContext, string> CreateLabel
    {
        set
        {
            ArgumentNullException.ThrowIfNull(value);

            _services.Configure<ResourceLabelOptions>(options =>
                options.Lookup.CreateLabel = value
            );
        }
    }

    /// <summary>
    ///     Sets the callback that generates the lookup's failed search description.
    /// </summary>
    /// <value>
    ///     The default returns <c>The results could not be loaded.</c>.
    /// </value>
    /// <exception cref="ArgumentNullException">
    ///     The value is <see langword="null" />.
    /// </exception>
    public Func<LookupLabelContext, string> ErrorDescription
    {
        set
        {
            ArgumentNullException.ThrowIfNull(value);

            _services.Configure<ResourceLabelOptions>(options =>
                options.Lookup.ErrorDescription = value
            );
        }
    }

    /// <summary>
    ///     Sets the callback that generates the lookup's failed search title.
    /// </summary>
    /// <value>
    ///     The default returns <c>Search failed</c>.
    /// </value>
    /// <exception cref="ArgumentNullException">
    ///     The value is <see langword="null" />.
    /// </exception>
    public Func<LookupLabelContext, string> ErrorTitle
    {
        set
        {
            ArgumentNullException.ThrowIfNull(value);

            _services.Configure<ResourceLabelOptions>(options => options.Lookup.ErrorTitle = value);
        }
    }

    /// <summary>
    ///     Sets the callback that generates the lookup's load more label.
    /// </summary>
    /// <value>
    ///     The default returns <c>Load more</c>.
    /// </value>
    /// <exception cref="ArgumentNullException">
    ///     The value is <see langword="null" />.
    /// </exception>
    public Func<LookupLabelContext, string> LoadMoreLabel
    {
        set
        {
            ArgumentNullException.ThrowIfNull(value);

            _services.Configure<ResourceLabelOptions>(options =>
                options.Lookup.LoadMoreLabel = value
            );
        }
    }

    /// <summary>
    ///     Sets the callback that generates the lookup's message for a search shorter than the
    ///     minimum length.
    /// </summary>
    /// <value>
    ///     The default returns <c>Type at least 3 characters to search.</c>, with the minimum
    ///     search length.
    /// </value>
    /// <exception cref="ArgumentNullException">
    ///     The value is <see langword="null" />.
    /// </exception>
    public Func<LookupLabelContext, string> MinimumSearchLengthMessage
    {
        set
        {
            ArgumentNullException.ThrowIfNull(value);

            _services.Configure<ResourceLabelOptions>(options =>
                options.Lookup.MinimumSearchLengthMessage = value
            );
        }
    }

    /// <summary>
    ///     Sets the callback that generates the lookup's no-results description for a search
    ///     term.
    /// </summary>
    /// <value>
    ///     The default returns <c>Nothing matches “term”.</c>, with the search term.
    /// </value>
    /// <exception cref="ArgumentNullException">
    ///     The value is <see langword="null" />.
    /// </exception>
    public Func<LookupLabelContext, string> NoResultsDescription
    {
        set
        {
            ArgumentNullException.ThrowIfNull(value);

            _services.Configure<ResourceLabelOptions>(options =>
                options.Lookup.NoResultsDescription = value
            );
        }
    }

    /// <summary>
    ///     Sets the callback that generates the lookup's no-results title.
    /// </summary>
    /// <value>
    ///     The default returns <c>No results found</c>.
    /// </value>
    /// <exception cref="ArgumentNullException">
    ///     The value is <see langword="null" />.
    /// </exception>
    public Func<LookupLabelContext, string> NoResultsTitle
    {
        set
        {
            ArgumentNullException.ThrowIfNull(value);

            _services.Configure<ResourceLabelOptions>(options =>
                options.Lookup.NoResultsTitle = value
            );
        }
    }

    /// <summary>
    ///     Sets the callback that generates the lookup's retry button label after a failed
    ///     search.
    /// </summary>
    /// <value>
    ///     The default returns <c>Try again</c>.
    /// </value>
    /// <exception cref="ArgumentNullException">
    ///     The value is <see langword="null" />.
    /// </exception>
    public Func<LookupLabelContext, string> RetryLabel
    {
        set
        {
            ArgumentNullException.ThrowIfNull(value);

            _services.Configure<ResourceLabelOptions>(options => options.Lookup.RetryLabel = value);
        }
    }

    /// <summary>
    ///     Sets the callback that generates the lookup's search input label when it has no
    ///     placeholder.
    /// </summary>
    /// <value>
    ///     The default returns <c>Search</c>.
    /// </value>
    /// <exception cref="ArgumentNullException">
    ///     The value is <see langword="null" />.
    /// </exception>
    public Func<LookupLabelContext, string> SearchLabel
    {
        set
        {
            ArgumentNullException.ThrowIfNull(value);

            _services.Configure<ResourceLabelOptions>(options =>
                options.Lookup.SearchLabel = value
            );
        }
    }

    /// <summary>
    ///     Sets the callback that generates the multi-select lookup's group title for pinned
    ///     selected items.
    /// </summary>
    /// <value>
    ///     The default returns <c>Selected</c>.
    /// </value>
    /// <exception cref="ArgumentNullException">
    ///     The value is <see langword="null" />.
    /// </exception>
    public Func<LookupLabelContext, string> SelectedLabel
    {
        set
        {
            ArgumentNullException.ThrowIfNull(value);

            _services.Configure<ResourceLabelOptions>(options =>
                options.Lookup.SelectedLabel = value
            );
        }
    }

    internal LookupLabelsBuilder(IServiceCollection services) => _services = services;
}
