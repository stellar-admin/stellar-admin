namespace StellarAdmin.UI;

/// <summary>
///     Specifies the kind of record change displayed by a diff.
/// </summary>
[GenerateDataAttributeText]
public enum DiffOperation
{
    /// <summary>
    ///     Compares before and after values for an existing record.
    /// </summary>
    Update,

    /// <summary>
    ///     Shows added values for a newly created record in a single column.
    /// </summary>
    Create,

    /// <summary>
    ///     Shows removed values for a deleted record in a single column.
    /// </summary>
    Delete,
}
