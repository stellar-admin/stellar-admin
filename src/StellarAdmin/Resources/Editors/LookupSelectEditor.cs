using System.Linq.Expressions;
using Microsoft.Extensions.DependencyInjection;
using StellarAdmin.Diagnostics;
using StellarAdmin.Resources.Builders;
using StellarAdmin.UI;

namespace StellarAdmin.Resources.Editors;

/// <summary>
///     Configures a server-backed lookup select editor, which searches and pages items inside a
///     select popup.
/// </summary>
/// <remarks>
///     A collection property selects several values. Any other property selects one.
/// </remarks>
public class LookupSelectEditor : FieldEditor, IFieldEditor<LookupSelectEditorHandler>
{
    /// <summary>
    ///     Gets or sets a value that indicates whether the selection can be cleared.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> to allow clearing, <see langword="false" /> to prevent it, or
    ///     <see langword="null" /> to allow it for optional single-value fields and collection
    ///     fields. The default is <see langword="null" />.
    /// </value>
    public bool? AllowClear { get; set; }

    /// <summary>
    ///     Gets the additional CSS classes for the parts of the editor.
    /// </summary>
    public override LookupSelectEditorClassNames ClassNames { get; } = new();

    /// <summary>
    ///     Gets the items the editor looks up.
    /// </summary>
    /// <value>
    ///     The items, or <see langword="null" /> until <c>UseItems</c> is called, and when the
    ///     editor takes its items from a resource.
    /// </value>
    public LookupItems? Items { get; private set; }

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
    ///     Gets or sets the number of characters the user enters before the popup searches.
    /// </summary>
    /// <value>
    ///     The number of characters, or 0 to load items when the popup opens. The default is 0.
    /// </value>
    /// <remarks>
    ///     A negative value is a configuration problem, and the setting keeps its value.
    /// </remarks>
    public int MinimumSearchLength
    {
        get;
        set
        {
            if (value < 0)
            {
                ResourceProblemSink.ReportInvalidNumber(
                    nameof(MinimumSearchLength),
                    value,
                    "0 or more"
                );
                return;
            }

            field = value;
        }
    }

    /// <summary>
    ///     Gets or sets the number of items loaded per page.
    /// </summary>
    /// <value>
    ///     The number of items. The default is 20.
    /// </value>
    /// <remarks>
    ///     A value less than 1 is a configuration problem, and the setting keeps its value.
    /// </remarks>
    public int PageSize
    {
        get;
        set
        {
            if (value < 1)
            {
                ResourceProblemSink.ReportInvalidNumber(nameof(PageSize), value, "1 or more");
                return;
            }

            field = value;
        }
    } = 20;

    /// <summary>
    ///     Gets or sets the text shown in the trigger while nothing is selected.
    /// </summary>
    /// <value>
    ///     The placeholder text, or <see langword="null" /> to use
    ///     <see cref="StellarAdmin.Resources.Options.LookupLabelOptions.ChooseLabel" />. The
    ///     default is <see langword="null" />.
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
    ///     Gets the resource the editor takes its items from.
    /// </summary>
    /// <value>
    ///     The resource, or <see langword="null" /> until <c>UseResource</c> is called.
    /// </value>
    public ReferencedResource? Resource { get; private set; }

    /// <summary>
    ///     Gets or sets the hint text displayed in the search input.
    /// </summary>
    public string? SearchPlaceholder { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether each item's media is displayed.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the media is displayed; otherwise, <see langword="false" />.
    ///     The default is <see langword="true" />.
    /// </value>
    public bool ShowMedia { get; set; } = true;

    /// <inheritdoc />
    public override string TemplateName => "Editors/LookupSelect";

    internal bool CreateEnabled { get; private set; }

    internal LookupSelectCreatePlacement CreatePlacement { get; private set; } =
        LookupSelectCreatePlacement.Popup;

    internal Type? CreateResourceType { get; private set; }

    internal ConfigurationSource? CreateSource { get; private set; }

    internal LookupSelectEditor() { }

    /// <summary>
    ///     Shows a button that creates a new record and selects it.
    /// </summary>
    /// <param name="placement">Where the create button appears.</param>
    public void EnableCreate(
        LookupSelectCreatePlacement placement = LookupSelectCreatePlacement.Popup
    )
    {
        CreateEnabled = true;
        CreatePlacement = placement;
        CreateSource = ConfigurationSource.Capture();
    }

    /// <summary>
    ///     Shows a button that creates a new record using the specified resource and selects it.
    /// </summary>
    /// <typeparam name="TResource">
    ///     The type of the resource whose create form creates the record.
    /// </typeparam>
    /// <param name="placement">Where the create button appears.</param>
    public void EnableCreate<TResource>(
        LookupSelectCreatePlacement placement = LookupSelectCreatePlacement.Popup
    )
    {
        CreateEnabled = true;
        CreatePlacement = placement;
        CreateResourceType = typeof(TResource);
        CreateSource = ConfigurationSource.Capture();
    }

    /// <summary>
    ///     Sets the items the editor looks up.
    /// </summary>
    /// <param name="items">The items, such as those an integration package supplies.</param>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="items" /> is <see langword="null" />.
    /// </exception>
    public void UseItems(LookupItems items)
    {
        ArgumentNullException.ThrowIfNull(items);

        Items = items;
        Resource = null;
    }

    /// <summary>
    ///     Takes the items from a resource: its records, named by their titles.
    /// </summary>
    /// <typeparam name="TResource">The type of the resource.</typeparam>
    public void UseResource<TResource>() => UseResource(ReferencedResource.For<TResource>());

    internal bool IsClearable(bool multiple, bool isRequired) =>
        AllowClear ?? (multiple || !isRequired);

    internal LookupItems? ResolveItems(IServiceProvider services) =>
        Items
        ?? (
            Resource is { } resource
                ? services.GetRequiredService<ResourceReferences>().GetItems(resource)
                : null
        );

    internal void UseResource(ReferencedResource resource)
    {
        Resource = resource;
        Items = null;
    }
}

/// <summary>
///     Configures a server-backed lookup select editor on a form.
/// </summary>
/// <typeparam name="TModel">The type of the form's model.</typeparam>
public sealed class LookupSelectEditor<TModel> : LookupSelectEditor
{
    internal LookupSelectEditor() { }

    /// <summary>
    ///     Takes the items from a resource, and configures them for this field.
    /// </summary>
    /// <typeparam name="TResource">The type of the resource.</typeparam>
    /// <param name="configure">A delegate that configures the items.</param>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="configure" /> is <see langword="null" />.
    /// </exception>
    public void UseResource<TResource>(Action<ResourceItemsBuilder<TModel, TResource>> configure) =>
        UseResource(ReferencedResource.For(configure));

    /// <summary>
    ///     Takes the items from a lookup source.
    /// </summary>
    /// <typeparam name="TSource">The type of the source.</typeparam>
    public void UseSource<TSource>()
        where TSource : LookupSource =>
        UseItems(SourceLookupItems.Create<TModel>(typeof(TSource), null, TypeName));

    /// <summary>
    ///     Takes the items from a lookup source that searches with a value from the form.
    /// </summary>
    /// <typeparam name="TSource">The type of the source.</typeparam>
    /// <param name="argument">
    ///     An expression that returns the value the source searches with, from the form's model.
    /// </param>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="argument" /> is <see langword="null" />.
    /// </exception>
    public void UseSource<TSource>(Expression<Func<TModel, object?>> argument)
        where TSource : LookupSource
    {
        ArgumentNullException.ThrowIfNull(argument);

        UseItems(SourceLookupItems.Create(typeof(TSource), argument, TypeName));
    }
}
