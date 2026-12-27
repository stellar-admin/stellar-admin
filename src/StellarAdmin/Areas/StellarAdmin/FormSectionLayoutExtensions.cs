using StellarAdmin.UI;

namespace StellarAdmin.Areas.StellarAdmin;

internal static class FormSectionLayoutExtensions
{
    extension(FormSectionLayout layout)
    {
        internal string GetDataAttributeText() =>
            layout switch
            {
                FormSectionLayout.Stacked => "stacked",
                FormSectionLayout.Split => "split",
                FormSectionLayout.Card => "card",
                _ => throw new ArgumentOutOfRangeException(nameof(layout), layout, null),
            };
    }
}
