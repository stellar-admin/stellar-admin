namespace StellarAdmin.Resources;

/// <summary>
///     Represents the outcome of executing a custom resource or record action.
/// </summary>
public sealed class ResourceActionResult
{
    /// <summary>
    ///     Gets the validation errors the action returned.
    /// </summary>
    public IReadOnlyList<ResourceValidationError> Errors { get; }

    /// <summary>
    ///     Gets a value that indicates whether the action was forbidden.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the action was forbidden; otherwise,
    ///     <see langword="false" />.
    /// </value>
    public bool IsForbidden { get; }

    /// <summary>
    ///     Gets a value that indicates whether the target record wasn't found.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the record wasn't found; otherwise,
    ///     <see langword="false" />.
    /// </value>
    public bool IsNotFound { get; }

    /// <summary>
    ///     Gets a value that indicates whether the response should redirect to the resource's
    ///     index page.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> to redirect to the index page; otherwise,
    ///     <see langword="false" />.
    /// </value>
    public bool IsRedirectToIndex { get; }

    /// <summary>
    ///     Gets a value that indicates whether the action succeeded.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the action wasn't forbidden or not found and there are no
    ///     validation errors; otherwise, <see langword="false" />.
    /// </value>
    public bool IsSuccess => !IsNotFound && !IsForbidden && Errors.Count == 0;

    /// <summary>
    ///     Gets the optional toast message to show after the action completes.
    /// </summary>
    public string? Message { get; }

    /// <summary>
    ///     Gets the URL to redirect to after the action completes, or <see langword="null" /> when
    ///     no explicit redirect URL was set.
    /// </summary>
    public string? RedirectUrl { get; }

    private ResourceActionResult(
        bool isNotFound,
        bool isForbidden,
        bool isRedirectToIndex,
        string? message,
        string? redirectUrl,
        IReadOnlyList<ResourceValidationError> errors
    )
    {
        IsNotFound = isNotFound;
        IsForbidden = isForbidden;
        IsRedirectToIndex = isRedirectToIndex;
        Message = message;
        RedirectUrl = redirectUrl;
        Errors = errors;
    }

    /// <summary>
    ///     Returns a result that reports the caller is not permitted to run the action.
    /// </summary>
    /// <returns>A forbidden result.</returns>
    public static ResourceActionResult Forbidden() => new(false, true, false, null, null, []);

    /// <summary>
    ///     Returns a result that reports the target record wasn't found.
    /// </summary>
    /// <returns>A not-found result.</returns>
    public static ResourceActionResult NotFound() => new(true, false, false, null, null, []);

    /// <summary>
    ///     Returns a successful result that redirects to a URL.
    /// </summary>
    /// <param name="url">The URL to redirect to.</param>
    /// <param name="message">An optional success toast message.</param>
    /// <returns>A successful redirect result.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="url" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    ///     <paramref name="url" /> is empty or white space.
    /// </exception>
    public static ResourceActionResult Redirect(string url, string? message = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(url);

        return new(false, false, false, message, url, []);
    }

    /// <summary>
    ///     Returns a successful result that redirects to the resource's index page.
    /// </summary>
    /// <param name="message">An optional success toast message.</param>
    /// <returns>A successful result that redirects to the index page.</returns>
    public static ResourceActionResult RedirectToIndex(string? message = null) =>
        new(false, false, true, message, null, []);

    /// <summary>
    ///     Returns a successful result that reloads the current page.
    /// </summary>
    /// <param name="message">An optional success toast message.</param>
    /// <returns>A successful result.</returns>
    public static ResourceActionResult Success(string? message = null) =>
        new(false, false, false, message, null, []);

    /// <summary>
    ///     Returns a failed result with validation errors.
    /// </summary>
    /// <param name="errors">The validation errors.</param>
    /// <returns>A failed result that carries the errors.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="errors" /> is <see langword="null" />, contains <see langword="null" />
    ///     or contains an error whose message is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    ///     <paramref name="errors" /> is empty or contains an error whose message is empty or
    ///     white space.
    /// </exception>
    public static ResourceActionResult ValidationFailed(
        IEnumerable<ResourceValidationError> errors
    )
    {
        ArgumentNullException.ThrowIfNull(errors);
        var snapshot = errors.ToArray();
        if (snapshot.Length == 0)
        {
            throw new ArgumentException(
                "At least one validation error is required.",
                nameof(errors)
            );
        }

        foreach (var error in snapshot)
        {
            ArgumentNullException.ThrowIfNull(error);
            ArgumentException.ThrowIfNullOrWhiteSpace(error.Message);
        }

        return new(false, false, false, null, null, Array.AsReadOnly(snapshot));
    }

    /// <summary>
    ///     Returns a failed result with one validation error.
    /// </summary>
    /// <param name="fieldName">
    ///     The name of the input property the error is for, or <see langword="null" /> when the
    ///     error is for the whole action.
    /// </param>
    /// <param name="message">The error message.</param>
    /// <returns>A failed result that carries the error.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="message" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    ///     <paramref name="message" /> is empty or white space.
    /// </exception>
    public static ResourceActionResult ValidationFailed(string? fieldName, string message) =>
        ValidationFailed([new ResourceValidationError(fieldName, message)]);
}
