namespace StellarAdmin.Resources;

/// <summary>
///     Specifies the page of records to return.
/// </summary>
/// <param name="Page">The page number, starting at 1.</param>
/// <param name="PageSize">The number of records on a page.</param>
public sealed record ResourcePaging(int Page, int PageSize);
