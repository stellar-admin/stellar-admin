using StellarAdmin.Resources;
using StellarAdmin.Resources.Editors;

namespace StellarAdmin.Areas.StellarAdmin.ViewModels.Internal;

internal sealed record LookupSelectResultsViewModel(
    LookupSelectEditor Editor,
    IReadOnlyList<ChoiceItem> PinnedItems,
    IReadOnlyList<ChoiceItem> Items,
    string? Term,
    bool IsTermTooShort,
    bool IsEmpty,
    bool IsFirstPage,
    LookupLabelContext Labels,
    string? CreateUrl
);
