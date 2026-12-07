namespace StellarAdmin.Resources.Editors;

internal sealed record LookupSelectEditorData(
    IReadOnlyList<ChoiceItem> SelectedItems,
    bool HasDescription,
    Type? MediaType,
    string? CreateController
);
