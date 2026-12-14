using StellarAdmin.Diagnostics;
using StellarAdmin.UI;
using StellarAdmin.Widgets;

namespace StellarAdmin.Resources.Options;

/// <summary>
///     Stores the configuration of a resource's view page.
/// </summary>
public abstract class ResourceViewOptions : IFormScope
{
    /// <summary>
    ///     Gets every field of the page, in display order.
    /// </summary>
    /// <value>
    ///     The fields, including those inside sections, groups and details sections.
    /// </value>
    public IReadOnlyList<FormDisplayFieldOptions> Fields =>
        ResourceFormOptions.EnumerateDisplayFields(Items).ToArray();

    /// <summary>
    ///     Gets the page's top-level fields, sections and groups, in display order.
    /// </summary>
    public IReadOnlyList<FormItemOptions> Items => MutableItems;

    /// <summary>
    ///     Gets the type of the model the page shows.
    /// </summary>
    public abstract Type ModelType { get; }

    /// <summary>
    ///     Gets the layout of the page's sections.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the layout, or <see langword="null" /> to
    ///     use <see cref="StellarAdminFormsOptions.SectionLayout" />. The default is
    ///     <see langword="null" />.
    /// </value>
    public FormSectionLayout? SectionLayout { get; internal set; }

    /// <summary>
    ///     Gets the page title.
    /// </summary>
    /// <value>
    ///     The title, or <see langword="null" /> to use
    ///     <see cref="ResourceViewLabelOptions.Title" />. The default is <see langword="null" />.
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

    internal ConfigurationSource? Source { get; set; }

    // The page's record summary: its own, or once checked, the resource's when the page displays the resource
    internal ResourceSummaryOptions? Summary { get; set; }

    // The widgets as configured, then, once checked, those that can be shown
    internal List<WidgetOptions> Widgets { get; } = [];

    IList<FormItemOptions> IFormScope.Items => MutableItems;

    ConfigurationSource? IFormScope.Source => Source;

    FormGridColumnDefinitions IFormScope.Columns
    {
        get => Columns;
        set => Columns = value;
    }

    private protected ResourceViewOptions() { }
}
