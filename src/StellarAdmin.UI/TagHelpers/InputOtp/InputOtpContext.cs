namespace StellarAdmin.UI;

/// <summary>
///     The shared state a <c>sa-input-otp</c> publishes for its descendant slots to consume.
///     A slot self-assigns its position from <see cref="NextIndex" /> when the author did not set
///     an explicit <c>index</c>.
/// </summary>
internal sealed class InputOtpContext
{
    public InputOtpClassNames? ClassNames { get; init; }

    /// <summary>
    ///     The resolved one-time-code used to seed the slots for the first paint, before ui-sdk
    ///     upgrades the element. May be shorter than the code's length or empty.
    /// </summary>
    public required string Code { get; init; }

    /// <summary>
    ///     A running counter so sequentially-authored slots self-assign their index. Mutable by
    ///     design: each slot reads it and advances it.
    /// </summary>
    public int NextIndex { get; set; }

    /// <summary>
    ///     The character displayed in the slot at <paramref name="index" /> for the first paint, or
    ///     <c>null</c> when the bound code is shorter.
    /// </summary>
    public string? CharAt(int index) =>
        index >= 0 && index < Code.Length ? Code[index].ToString() : null;
}
