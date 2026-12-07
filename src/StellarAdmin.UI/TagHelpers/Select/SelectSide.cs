namespace StellarAdmin.UI;

/// <summary>
///     Specifies the side of its trigger that a select's popup appears on.
/// </summary>
[GenerateDataAttributeText]
public enum SelectSide
{
    /// <summary>
    ///     Above the trigger.
    /// </summary>
    Top,

    /// <summary>
    ///     Below the trigger.
    /// </summary>
    Bottom,

    /// <summary>
    ///     To the left of the trigger.
    /// </summary>
    Left,

    /// <summary>
    ///     To the right of the trigger.
    /// </summary>
    Right,

    /// <summary>
    ///     On the inline-start side of the trigger, following the reading direction.
    /// </summary>
    Start,

    /// <summary>
    ///     On the inline-end side of the trigger, following the reading direction.
    /// </summary>
    End,
}
