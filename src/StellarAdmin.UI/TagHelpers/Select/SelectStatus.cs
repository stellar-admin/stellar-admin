namespace StellarAdmin.UI;

/// <summary>
///     Specifies the loading state of a select's options.
/// </summary>
[GenerateDataAttributeText]
public enum SelectStatus
{
    /// <summary>
    ///     Options are ready.
    /// </summary>
    Idle,

    /// <summary>
    ///     Options are loading.
    /// </summary>
    Loading,

    /// <summary>
    ///     Loading options failed.
    /// </summary>
    Error,
}
