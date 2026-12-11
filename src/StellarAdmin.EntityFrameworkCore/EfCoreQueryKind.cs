namespace StellarAdmin.EntityFrameworkCore;

/// <summary>
///     Identifies the operation that is querying a resource's entities.
/// </summary>
public enum EfCoreQueryKind
{
    /// <summary>
    ///     Loading records for the index page, including scopes, search, counts, and custom data
    ///     layouts.
    /// </summary>
    List,

    /// <summary>
    ///     Loading a single record to display or populate an edit form.
    /// </summary>
    Read,

    /// <summary>
    ///     Loading a tracked record to update or delete.
    /// </summary>
    Write,

    /// <summary>
    ///     Loading pickable records for another resource's lookup or choice field.
    /// </summary>
    Reference,
}
