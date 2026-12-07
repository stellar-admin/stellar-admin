using System.Globalization;

namespace StellarAdmin.Resources.Options;

/// <summary>
///     Stores the default text of lookup editors.
/// </summary>
public sealed class LookupLabelOptions
{
    /// <summary>
    ///     Gets or sets the callback that generates the lookup's placeholder text when nothing is
    ///     selected.
    /// </summary>
    /// <value>
    ///     The default returns <c>Choose</c> followed by the field label, such as <c>Choose
    ///     country</c> for a field labelled <c>Country</c>.
    /// </value>
    public Func<LookupLabelContext, string> ChooseLabel { get; set; } =
        context => $"Choose {SentenceCase(context.FieldLabel)}";

    /// <summary>
    ///     Gets or sets the callback that generates the lookup's clear button label for screen
    ///     readers.
    /// </summary>
    /// <value>
    ///     The default returns <c>Clear</c> followed by the field label.
    /// </value>
    public Func<LookupLabelContext, string> ClearLabel { get; set; } =
        context => $"Clear {context.FieldLabel}";

    /// <summary>
    ///     Gets or sets the callback that generates the lookup's create button label.
    /// </summary>
    /// <value>
    ///     The default returns <c>New</c>.
    /// </value>
    public Func<LookupLabelContext, string> CreateLabel { get; set; } = context => "New";

    /// <summary>
    ///     Gets or sets the callback that generates the lookup's failed search description.
    /// </summary>
    /// <value>
    ///     The default returns <c>The results could not be loaded.</c>.
    /// </value>
    public Func<LookupLabelContext, string> ErrorDescription { get; set; } =
        context => "The results could not be loaded.";

    /// <summary>
    ///     Gets or sets the callback that generates the lookup's failed search title.
    /// </summary>
    /// <value>
    ///     The default returns <c>Search failed</c>.
    /// </value>
    public Func<LookupLabelContext, string> ErrorTitle { get; set; } = context => "Search failed";

    /// <summary>
    ///     Gets or sets the callback that generates the lookup's load more label.
    /// </summary>
    /// <value>
    ///     The default returns <c>Load more</c>.
    /// </value>
    public Func<LookupLabelContext, string> LoadMoreLabel { get; set; } = context => "Load more";

    /// <summary>
    ///     Gets or sets the callback that generates the lookup's message for a search shorter than
    ///     the minimum length.
    /// </summary>
    /// <value>
    ///     The default returns <c>Type at least 3 characters to search.</c>, with the minimum
    ///     search length.
    /// </value>
    public Func<LookupLabelContext, string> MinimumSearchLengthMessage { get; set; } =
        context => $"Type at least {context.MinimumSearchLength} characters to search.";

    /// <summary>
    ///     Gets or sets the callback that generates the lookup's no-results description for a
    ///     search term.
    /// </summary>
    /// <value>
    ///     The default returns <c>Nothing matches “term”.</c>, with the search term.
    /// </value>
    public Func<LookupLabelContext, string> NoResultsDescription { get; set; } =
        context => $"Nothing matches “{context.Term}”.";

    /// <summary>
    ///     Gets or sets the callback that generates the lookup's no-results title.
    /// </summary>
    /// <value>
    ///     The default returns <c>No results found</c>.
    /// </value>
    public Func<LookupLabelContext, string> NoResultsTitle { get; set; } =
        context => "No results found";

    /// <summary>
    ///     Gets or sets the callback that generates the lookup's retry button label after a failed
    ///     search.
    /// </summary>
    /// <value>
    ///     The default returns <c>Try again</c>.
    /// </value>
    public Func<LookupLabelContext, string> RetryLabel { get; set; } = context => "Try again";

    /// <summary>
    ///     Gets or sets the callback that generates the lookup's search input label when it has no
    ///     placeholder.
    /// </summary>
    /// <value>
    ///     The default returns <c>Search</c>.
    /// </value>
    public Func<LookupLabelContext, string> SearchLabel { get; set; } = context => "Search";

    /// <summary>
    ///     Gets or sets the callback that generates the multi-select lookup's group title for
    ///     pinned selected items.
    /// </summary>
    /// <value>
    ///     The default returns <c>Selected</c>.
    /// </value>
    public Func<LookupLabelContext, string> SelectedLabel { get; set; } = context => "Selected";

    // Labels are usually sentence case, so they continue a sentence unless they start with an acronym
    private static string SentenceCase(string label)
    {
        return label is [var first, var second, ..] && char.IsUpper(first) && !char.IsUpper(second)
            ? $"{char.ToLower(first, CultureInfo.CurrentCulture)}{label[1..]}"
            : label;
    }
}
