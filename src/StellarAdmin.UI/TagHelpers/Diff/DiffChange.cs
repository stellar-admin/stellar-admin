namespace StellarAdmin.UI;

/// <summary>
///     Specifies how a single field changed within a diff.
/// </summary>
[GenerateDataAttributeText]
public enum DiffChange
{
    /// <summary>
    ///     The field value changed from one value to another.
    /// </summary>
    Modified,

    /// <summary>
    ///     The field value was added where none existed before.
    /// </summary>
    Added,

    /// <summary>
    ///     The field value was removed.
    /// </summary>
    Removed,

    /// <summary>
    ///     The field value did not change.
    /// </summary>
    Unchanged,
}
