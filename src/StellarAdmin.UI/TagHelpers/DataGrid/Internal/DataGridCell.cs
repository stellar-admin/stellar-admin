namespace StellarAdmin.UI;

internal readonly record struct DataGridCell(
    string? CssClass,
    string Html,
    DataGridColumnAlign Align = DataGridColumnAlign.Start
);
