using StellarAdmin.Resources.Options;
using StellarAdmin.UI;

namespace StellarAdmin.Areas.StellarAdmin.ViewModels.Internal;

internal sealed class ActionFormModalViewModel
{
    public required string ActionName { get; init; }

    public required string CancelLabel { get; init; }

    public required FormGridColumnDefinitions Columns { get; init; }

    public string? Description { get; init; }

    public bool Destructive { get; init; }

    public required IReadOnlyDictionary<FormDisplayFieldOptions, object?> DisplayData { get; init; }

    public required IReadOnlyDictionary<string, object?> EditorData { get; init; }

    public required IReadOnlyDictionary<string, string> EditorTemplates { get; init; }

    public required object Entity { get; init; }

    public required IReadOnlyList<FormFieldOptions> Fields { get; init; }

    public required IReadOnlyList<FormItemOptions> Items { get; init; }

    public required string PostUrl { get; init; }

    public FormSectionLayout? SectionLayout { get; init; }

    public required string SubmitLabel { get; init; }

    public required string Title { get; init; }
}
