namespace StellarAdmin.UI;

/// <summary>
///     Specifies the texts a repeater shows as its items change, such as accessible button labels
///     and count messages.
/// </summary>
/// <remarks>
///     A text left <see langword="null" /> keeps its default. <c>{n}</c> in a text is replaced by
///     an item's number, <c>{count}</c> by the number of items, <c>{position}</c> by the new
///     position after a move, and <c>{total}</c> by the total item count.
/// </remarks>
public sealed class RepeaterTexts
{
    /// <summary>
    ///     Gets or sets the count shown on the add control when the repeater has a maximum.
    /// </summary>
    /// <value>
    ///     The default is "{count} /" followed by the maximum, such as "{count} / 6".
    /// </value>
    public string? Count { get; set; }

    /// <summary>
    ///     Gets or sets the accessible name of an item's duplicate button.
    /// </summary>
    /// <value>
    ///     The default is "Duplicate item {n}".
    /// </value>
    public string? Duplicate { get; set; }

    /// <summary>
    ///     Gets or sets the text shown on the add button when the repeater is full.
    /// </summary>
    /// <value>
    ///     The default is "You can add up to" followed by the maximum and "items.".
    /// </value>
    public string? Full { get; set; }

    /// <summary>
    ///     Gets or sets the accessible name of an item's drag handle.
    /// </summary>
    /// <value>
    ///     The default is "Move item {n}".
    /// </value>
    public string? Move { get; set; }

    /// <summary>
    ///     Gets or sets the announcement spoken after an item is reordered.
    /// </summary>
    /// <value>
    ///     The default is "Moved item to position {position} of {total}.".
    /// </value>
    public string? Moved { get; set; }

    /// <summary>
    ///     Gets or sets the text a read-only repeater shows when it has no items.
    /// </summary>
    /// <value>
    ///     The default is "None".
    /// </value>
    public string? None { get; set; }

    /// <summary>
    ///     Gets or sets the accessible name of an item's remove button.
    /// </summary>
    /// <value>
    ///     The default is "Remove item {n}".
    /// </value>
    public string? Remove { get; set; }

    /// <summary>
    ///     Gets or sets the error shown when the repeater has fewer items than its minimum.
    /// </summary>
    /// <value>
    ///     The default is "Add at least" followed by the minimum and "items.".
    /// </value>
    public string? TooFew { get; set; }
}
