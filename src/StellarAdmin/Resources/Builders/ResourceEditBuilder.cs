using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using StellarAdmin.Diagnostics;
using StellarAdmin.Resources.Options;
using StellarAdmin.UI;
using StellarAdmin.Widgets;

namespace StellarAdmin.Resources.Builders;

/// <summary>
///     Configures a resource's edit page.
/// </summary>
/// <typeparam name="TModel">The type of the model the edit form binds to.</typeparam>
public class ResourceEditBuilder<TModel>
{
    private readonly Action<Action<ResourceEditOptions<TModel>>> _configure;
    private readonly IServiceCollection _services;

    /// <summary>
    ///     Sets the layout of the form's sections.
    /// </summary>
    /// <value>
    ///     The default is the layout set in <see cref="StellarAdminFormsOptions.SectionLayout" />.
    /// </value>
    public FormSectionLayout? SectionLayout
    {
        set => _configure(options => options.SectionLayout = value);
    }

    /// <summary>
    ///     Sets the submit button label.
    /// </summary>
    /// <value>
    ///     The default is the label set with <see cref="ResourceEditLabelsBuilder.SubmitLabel" />.
    /// </value>
    public string? SubmitLabel
    {
        set => _configure(options => options.SubmitLabel = value);
    }

    /// <summary>
    ///     Sets the page title.
    /// </summary>
    /// <value>
    ///     The default is the title set with <see cref="ResourceEditLabelsBuilder.Title" />.
    /// </value>
    public string? Title
    {
        set => _configure(options => options.Title = value);
    }

    /// <summary>
    ///     Sets the maximum width of the page container.
    /// </summary>
    /// <value>
    ///     The width, or <see langword="null" /> to use <see cref="PageContainerWidth.Large" />.
    ///     The default is <see langword="null" />.
    /// </value>
    public PageContainerWidth? Width
    {
        set => _configure(options => options.Width = value);
    }

    internal ResourceEditBuilder(
        IServiceCollection services,
        Action<Action<ResourceEditOptions<TModel>>> configure
    )
    {
        _services = services;
        _configure = configure;
    }

    /// <summary>
    ///     Initializes a new instance of the <see cref="ResourceEditBuilder{TModel}" /> class that
    ///     configures the same edit page as another builder.
    /// </summary>
    /// <param name="builder">The builder whose edit page to configure.</param>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="builder" /> is <see langword="null" />.
    /// </exception>
    protected ResourceEditBuilder(ResourceEditBuilder<TModel> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        _services = builder._services;
        _configure = builder._configure;
    }

    /// <summary>
    ///     Configures the form's fields.
    /// </summary>
    /// <param name="configure">A delegate that adds and configures the fields.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="configure" /> is <see langword="null" />.
    /// </exception>
    public ResourceEditBuilder<TModel> Fields(Action<ResourceFieldsBuilder<TModel>> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);

        configure(
            new ResourceFormFieldsBuilder<TModel>(action => _configure(options => action(options)))
        );

        return this;
    }

    /// <summary>
    ///     Configures the record summary shown under the page title.
    /// </summary>
    /// <param name="configure">A delegate that adds the summary's items.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="configure" /> is <see langword="null" />.
    /// </exception>
    /// <remarks>
    ///     Replaces the resource's summary on this page. The summary shows the record as stored,
    ///     also when a save is rejected.
    /// </remarks>
    public ResourceEditBuilder<TModel> Summary(Action<ResourceSummaryBuilder<TModel>> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);

        _configure(options => options.Summary ??= new());
        configure(new(action => _configure(options => action(options.Summary ??= new()))));

        return this;
    }

    /// <summary>
    ///     Adds a validator that runs before the edit form saves changes.
    /// </summary>
    /// <typeparam name="TValidator">The type of the validator.</typeparam>
    /// <returns>The builder, so that calls can be chained.</returns>
    /// <remarks>
    ///     Registers <typeparamref name="TValidator" /> as a scoped service if it isn't registered
    ///     already. Validators registered in dependency injection as
    ///     <see cref="IResourceValidator{TResource}" /> also run automatically without calling this
    ///     method; a validator registered both ways runs once.
    /// </remarks>
    public ResourceEditBuilder<TModel> UseValidator<TValidator>()
        where TValidator : class, IResourceValidator<TModel>
    {
        _services.TryAddScoped<TValidator>();
        _configure(options => options.ValidatorTypes.Add(typeof(TValidator)));

        return this;
    }

    /// <summary>
    ///     Configures the widgets shown on the edit page.
    /// </summary>
    /// <param name="configure">A delegate that adds the widgets.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    /// <remarks>
    ///     A widget's <c>Placement</c> shows it above the form, beside it or below it. Widgets
    ///     beside the form stay in view as the form scrolls. The widgets' delegates receive the
    ///     record the form edits. A table's inline row doesn't show them.
    /// </remarks>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="configure" /> is <see langword="null" />.
    /// </exception>
    public ResourceEditBuilder<TModel> Widgets(
        Action<WidgetsBuilder<RecordWidgetContext<TModel>>> configure
    )
    {
        ArgumentNullException.ThrowIfNull(configure);

        var widgets = new List<WidgetOptions>();
        configure(new(_services, widgets));
        _configure(options => options.Widgets.AddRange(widgets));

        return this;
    }

    /// <summary>
    ///     Sets the property of the model that holds the record, when the model wraps the
    ///     record with fields of its own.
    /// </summary>
    /// <param name="propertyName">The name of the property that holds the record.</param>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="propertyName" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    ///     <paramref name="propertyName" /> is empty.
    /// </exception>
    /// <remarks>
    ///     A table's columns match the record's fields without the property's name, so the
    ///     <c>Product.Name</c> field is edited inline by the <c>Name</c> column.
    /// </remarks>
    protected void UseResourceProperty(string propertyName)
    {
        ArgumentException.ThrowIfNullOrEmpty(propertyName);

        _configure(options => options.ResourcePropertyName = propertyName);
    }

    internal void UseHandlerValidation() =>
        _configure(options => options.ValidatesInHandler = true);
}
