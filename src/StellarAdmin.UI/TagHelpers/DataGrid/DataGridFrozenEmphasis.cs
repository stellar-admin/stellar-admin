namespace StellarAdmin.UI;

/// <summary>
///     Specifies how frozen data grid columns are visually separated from scrolling columns.
/// </summary>
[GenerateDataAttributeText]
public enum DataGridFrozenEmphasis
{
    /// <summary>
    ///     Frozen body cells have a subtle tinted surface and a boundary hairline whenever the
    ///     table overflows horizontally, with a cast shadow that appears while scrolling.
    /// </summary>
    Tinted,

    /// <summary>
    ///     Frozen body cells keep the table's surface fill, and a boundary hairline and cast
    ///     shadow appear only while scrolling.
    /// </summary>
    Line,
}
