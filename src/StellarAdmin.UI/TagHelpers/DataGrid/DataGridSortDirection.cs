using StellarAdmin.Generators;

namespace StellarAdmin.UI;

/// <summary>
///     The direction of a data grid sort.
/// </summary>
[GenerateDataAttributeText]
public enum DataGridSortDirection
{
    /// <summary>
    ///     Sorts values from lowest to highest.
    /// </summary>
    [DataAttributeText("asc")]
    Ascending,

    /// <summary>
    ///     Sorts values from highest to lowest.
    /// </summary>
    [DataAttributeText("desc")]
    Descending,
}
