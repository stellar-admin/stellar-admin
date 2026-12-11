using StellarAdmin.Generators;

namespace StellarAdmin.UI;

/// <summary>
///     Specifies how a <c>&lt;sa-repeater-column&gt;</c> aligns its header and cells.
/// </summary>
[GenerateDataAttributeText]
public enum RepeaterColumnAlign
{
    /// <summary>
    ///     Aligned to the start, as text usually is.
    /// </summary>
    Start,

    /// <summary>
    ///     Aligned to the end, so that the digits of numbers line up.
    /// </summary>
    End,
}
