namespace StellarAdmin.UI;

/// <summary>
///     Specifies how a select's popup lines up with its trigger.
/// </summary>
[GenerateDataAttributeText]
public enum SelectAlign
{
    /// <summary>
    ///     Lines up with the start edge of the trigger.
    /// </summary>
    Start,

    /// <summary>
    ///     Centers on the trigger.
    /// </summary>
    Center,

    /// <summary>
    ///     Lines up with the end edge of the trigger.
    /// </summary>
    End,
}
