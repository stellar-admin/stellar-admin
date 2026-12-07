namespace StellarAdmin.UI;

/// <summary>
///     Specifies the size of a <c>&lt;sa-native-select&gt;</c>.
/// </summary>
[GenerateDataAttributeText]
public enum NativeSelectSize
{
    /// <summary>
    ///     The standard size.
    /// </summary>
    Default,

    /// <summary>
    ///     A smaller, more compact size.
    /// </summary>
    [DataAttributeText("sm")]
    Small,
}
