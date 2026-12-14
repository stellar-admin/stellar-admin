using StellarAdmin.Diagnostics;
using StellarAdmin.UI;
using StellarAdmin.Widgets;

namespace StellarAdmin.Resources.Options;

/// <summary>
///     Stores the configuration of a resource form.
/// </summary>
public abstract class ResourceFormOptions : IFormScope
{
    /// <summary>
    ///     Gets every display field of the form, in the order they appear.
    /// </summary>
    /// <value>
    ///     The display fields, including those inside sections, groups and details sections.
    /// </value>
    public IReadOnlyList<FormDisplayFieldOptions> DisplayFields =>
        EnumerateDisplayFields(Items).ToArray();

    /// <summary>
    ///     Gets every editable field of the form, in display order.
    /// </summary>
    /// <value>
    ///     The fields, including those inside sections and groups.
    /// </value>
    public IReadOnlyList<FormFieldOptions> Fields => EnumerateFields(Items).ToArray();

    /// <summary>
    ///     Gets the form's top-level fields, sections and groups, in display order.
    /// </summary>
    public IReadOnlyList<FormItemOptions> Items => MutableItems;

    /// <summary>
    ///     Gets the layout of the form's sections.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the layout, or <see langword="null" /> to
    ///     use <see cref="StellarAdminFormsOptions.SectionLayout" />. The default is
    ///     <see langword="null" />.
    /// </value>
    public FormSectionLayout? SectionLayout { get; internal set; }

    /// <summary>
    ///     Gets the label of the submit button.
    /// </summary>
    /// <value>
    ///     The label, or <see langword="null" /> to use the default label of the create or edit
    ///     page. The default is <see langword="null" />.
    /// </value>
    public string? SubmitLabel { get; internal set; }

    /// <summary>
    ///     Gets the page title.
    /// </summary>
    /// <value>
    ///     The title, or <see langword="null" /> to use the default title of the create or edit
    ///     page. The default is <see langword="null" />.
    /// </value>
    public string? Title { get; internal set; }

    /// <summary>
    ///     Gets the maximum width of the page container.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the width, or <see langword="null" /> to
    ///     use <see cref="PageContainerWidth.Large" />. The default is <see langword="null" />.
    /// </value>
    public PageContainerWidth? Width { get; internal set; }

    internal FormGridColumnDefinitions Columns { get; set; }

    internal List<FormItemOptions> MutableItems { get; } = [];

    // The property of the form's model that holds the resource, when the model wraps it with fields of its own
    internal string? ResourcePropertyName { get; set; }

    internal ConfigurationSource? Source { get; set; }

    // Set by integrations (such as EF Core) that run IResourceValidator inside their save handler
    internal bool ValidatesInHandler { get; set; }

    internal List<Type> ValidatorTypes { get; } = [];

    // The widgets as configured, then, once checked, those that can be shown
    internal List<WidgetOptions> Widgets { get; } = [];

    IList<FormItemOptions> IFormScope.Items => MutableItems;

    ConfigurationSource? IFormScope.Source => Source;

    FormGridColumnDefinitions IFormScope.Columns
    {
        get => Columns;
        set => Columns = value;
    }

    /// <summary>
    ///     Removes a field from the form, wherever its sections and groups hold it.
    /// </summary>
    /// <param name="field">The field to remove.</param>
    /// <returns>
    ///     <see langword="true" /> if the form had the field; otherwise, <see langword="false" />.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="field" /> is <see langword="null" />.
    /// </exception>
    /// <remarks>
    ///     An integration calls it from a post-configuration callback to leave out a field it
    ///     can't support, and reports the problem with
    ///     <see cref="ResourceOptions{TResource}.ReportProblem" />.
    /// </remarks>
    public bool RemoveField(FormFieldOptions field)
    {
        ArgumentNullException.ThrowIfNull(field);

        return FormItems.Remove(this, field);
    }

    // A field's name as the resource's index columns name it: a field of a wrapped resource without the prefix of the
    // property that holds it
    internal string GetResourceFieldName(FormFieldOptions field) =>
        ResourcePropertyName is { } property
        && field.FieldName.StartsWith(property + ".", StringComparison.Ordinal)
            ? field.FieldName[(property.Length + 1)..]
            : field.FieldName;

    internal abstract Task<IReadOnlyList<ResourceValidationError>> ValidateAsync<TResource>(
        IServiceProvider services,
        object? resource,
        object model,
        ResourceValidationOperation operation,
        IReadOnlyList<Type> resourceValidatorTypes,
        CancellationToken cancellationToken
    );

    internal static IEnumerable<FormDisplayFieldOptions> EnumerateDisplayFields(
        IEnumerable<FormItemOptions> items
    )
    {
        foreach (var item in items)
        {
            switch (item)
            {
                case FormDisplayFieldOptions field:
                    yield return field;
                    break;
                case FormDetailsOptions details:
                    foreach (var field in details.Fields)
                    {
                        yield return field;
                    }

                    break;
                case FormContainerOptions container:
                    foreach (var field in EnumerateDisplayFields(container.Items))
                    {
                        yield return field;
                    }

                    break;
            }
        }
    }

    private static IEnumerable<FormFieldOptions> EnumerateFields(IEnumerable<FormItemOptions> items)
    {
        foreach (var item in items)
        {
            if (item is FormFieldOptions field)
            {
                yield return field;
            }
            else if (item is FormContainerOptions container)
            {
                foreach (var child in EnumerateFields(container.Items))
                {
                    yield return child;
                }
            }
        }
    }
}
