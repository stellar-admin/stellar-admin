namespace StellarAdmin.Resources;

/// <summary>
///     Represents a structured field filter passed to a resource data source in <see cref="ResourceListRequest.Filters" />.
/// </summary>
/// <param name="Field">The property path of the field to filter on, such as <c>"Price"</c> or <c>"Address.City"</c>.</param>
/// <param name="Operator">The comparison operator to apply.</param>
/// <param name="Value">
///     The typed CLR comparison value, an <see cref="IReadOnlyList{T}" /> of <see cref="object" /> values for
///     <see cref="ResourceFilterOperator.In" />, or a <see cref="bool" /> for <see cref="ResourceFilterOperator.IsNull" />.
/// </param>
public sealed record ResourceFilter(
    string Field,
    ResourceFilterOperator Operator,
    object? Value = null
);
