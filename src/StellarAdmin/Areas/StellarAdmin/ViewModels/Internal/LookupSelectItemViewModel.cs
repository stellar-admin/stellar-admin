using StellarAdmin.Resources;
using StellarAdmin.Resources.Editors;

namespace StellarAdmin.Areas.StellarAdmin.ViewModels.Internal;

internal sealed record LookupSelectItemViewModel(
    LookupSelectEditor Editor,
    ChoiceItem Item,
    bool ShowMedia
);
