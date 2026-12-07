using Microsoft.AspNetCore.Mvc.ModelBinding;
using StellarAdmin.Diagnostics;
using StellarAdmin.Resources.Builders;
using StellarAdmin.UI;

namespace StellarAdmin.Resources.Editors;

/// <summary>
///     Configures a custom select editor.
/// </summary>
/// <remarks>
///     A collection property selects several values. Any other property selects one.
/// </remarks>
public class SelectEditor : ChoiceEditor
{
    /// <summary>
    ///     Gets the additional CSS classes for the parts of the editor.
    /// </summary>
    public override SelectEditorClassNames ClassNames { get; } = new();

    /// <summary>
    ///     Gets or sets the maximum number of selected labels shown in the trigger before
    ///     summarizing the remainder.
    /// </summary>
    /// <value>
    ///     The maximum number of labels, or <see langword="null" /> to show all selected labels.
    ///     The default is <see langword="null" />.
    /// </value>
    /// <remarks>
    ///     Applies only to collection properties. A value less than 1 is a configuration problem,
    ///     and the setting keeps its value.
    /// </remarks>
    public int? MaxLabels
    {
        get;
        set
        {
            if (value is < 1)
            {
                ResourceProblemSink.ReportInvalidNumber(
                    nameof(MaxLabels),
                    value.Value,
                    "1 or more"
                );
                return;
            }

            field = value;
        }
    }

    /// <summary>
    ///     Gets or sets the text shown in the trigger while nothing is selected.
    /// </summary>
    /// <value>
    ///     The placeholder text, or <see langword="null" /> to use
    ///     <see cref="ChoiceEditor.EmptyChoiceText" />. The default is <see langword="null" />.
    /// </value>
    public string? Placeholder { get; set; }

    /// <summary>
    ///     Gets or sets how the select presents its list.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the presentation. The default is
    ///     <see cref="SelectPresentation.Popover" />.
    /// </value>
    public SelectPresentation Presentation { get; set; } = SelectPresentation.Popover;

    /// <summary>
    ///     Gets or sets the label of the select-all option in a multiple-select list.
    /// </summary>
    /// <value>
    ///     The label text, or <see langword="null" /> for "Select all". The default is
    ///     <see langword="null" />.
    /// </value>
    public string? SelectAllText { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether a multiple-select list includes an option to
    ///     select or clear all choices.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> to show the select-all option; otherwise,
    ///     <see langword="false" />. The default is <see langword="false" />.
    /// </value>
    public bool ShowSelectAll { get; set; }

    /// <inheritdoc />
    public override string TemplateName => "Editors/Select";

    internal override bool PrependsEmptyChoice => false;

    internal SelectSearchOptions? Search { get; private set; }

    internal SelectEditor() { }

    /// <summary>
    ///     Enables searching the choices in the popup list.
    /// </summary>
    public void EnableSearch() => Search ??= new SelectSearchOptions();

    /// <summary>
    ///     Enables searching the choices in the popup list and configures the search settings.
    /// </summary>
    /// <param name="configure">A delegate that configures the search settings.</param>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="configure" /> is <see langword="null" />.
    /// </exception>
    public void EnableSearch(Action<SelectSearchOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);

        configure(Search ??= new SelectSearchOptions());
    }

    internal bool IsClearable(ModelMetadata metadata) =>
        EmptyChoice switch
        {
            EmptyChoice.Include => true,
            EmptyChoice.Omit => false,
            _ => metadata.ElementMetadata is not null || !metadata.IsRequired,
        };
}

/// <summary>
///     Configures a custom select editor on a form.
/// </summary>
/// <typeparam name="TModel">The type of the form's model.</typeparam>
public sealed class SelectEditor<TModel> : SelectEditor
{
    internal SelectEditor() { }

    /// <summary>
    ///     Sets a delegate that loads the choices for each request from the form's values.
    /// </summary>
    /// <param name="itemsLoader">
    ///     A delegate that loads the choices from the form's model with the request's services.
    /// </param>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="itemsLoader" /> is <see langword="null" />.
    /// </exception>
    /// <remarks>
    ///     When the field depends on other fields, the model holds only their values, and the key
    ///     on the edit form; the delegate isn't called while any of them has no value.
    /// </remarks>
    public void UseItems(
        Func<
            TModel,
            IServiceProvider,
            CancellationToken,
            Task<IReadOnlyList<ChoiceItem>>
        > itemsLoader
    ) => UseFormItems(itemsLoader);

    /// <summary>
    ///     Takes the items from a resource, and configures them for this field.
    /// </summary>
    /// <typeparam name="TResource">The type of the resource.</typeparam>
    /// <param name="configure">A delegate that configures the items.</param>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="configure" /> is <see langword="null" />.
    /// </exception>
    /// <remarks>
    ///     See <see cref="ChoiceEditor.UseResource{TResource}()" />.
    /// </remarks>
    public void UseResource<TResource>(Action<ResourceItemsBuilder<TModel, TResource>> configure) =>
        UseResource(ReferencedResource.For(configure));
}
