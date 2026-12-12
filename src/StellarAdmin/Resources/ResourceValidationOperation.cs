namespace StellarAdmin.Resources;

/// <summary>
///     Specifies the form operation that triggers resource validation.
/// </summary>
public enum ResourceValidationOperation
{
    /// <summary>
    ///     A create form is saving a new record.
    /// </summary>
    Create,

    /// <summary>
    ///     An edit form is saving changes to an existing record.
    /// </summary>
    Edit,

    /// <summary>
    ///     A custom action form is being submitted.
    /// </summary>
    Action,
}
