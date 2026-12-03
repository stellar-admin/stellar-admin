namespace StellarAdmin.UI;

/// <summary>
///     Specifies where a page of a carousel lines up in the viewport.
/// </summary>
[GenerateDataAttributeText]
public enum CarouselAlign
{
    /// <summary>
    ///     A page lines up with the start of the viewport.
    /// </summary>
    Start,

    /// <summary>
    ///     A page is centered in the viewport, so neighboring slides narrower than the viewport
    ///     peek in on both sides.
    /// </summary>
    Center,

    /// <summary>
    ///     A page lines up with the end of the viewport.
    /// </summary>
    End,
}
