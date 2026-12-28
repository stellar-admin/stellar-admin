namespace StellarAdmin.Resources;

/// <summary>
///     Defines the comparison operator for a structured <see cref="ResourceFilter" />.
/// </summary>
public enum ResourceFilterOperator
{
    /// <summary>
    ///     Matches when the field equals the filter value.
    /// </summary>
    Eq,

    /// <summary>
    ///     Matches when the field does not equal the filter value.
    /// </summary>
    Neq,

    /// <summary>
    ///     Matches when the string field contains the filter value.
    /// </summary>
    Contains,

    /// <summary>
    ///     Matches when the string field starts with the filter value.
    /// </summary>
    StartsWith,

    /// <summary>
    ///     Matches when the string field ends with the filter value.
    /// </summary>
    EndsWith,

    /// <summary>
    ///     Matches when the field is greater than the filter value.
    /// </summary>
    Gt,

    /// <summary>
    ///     Matches when the field is greater than or equal to the filter value.
    /// </summary>
    Gte,

    /// <summary>
    ///     Matches when the field is less than the filter value.
    /// </summary>
    Lt,

    /// <summary>
    ///     Matches when the field is less than or equal to the filter value.
    /// </summary>
    Lte,

    /// <summary>
    ///     Matches when the field equals any item in the filter value collection.
    /// </summary>
    In,

    /// <summary>
    ///     Matches when the field is null (<see langword="true" />) or non-null (<see langword="false" />).
    /// </summary>
    IsNull,
}
