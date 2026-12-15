using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Options;
using StellarAdmin.UI.Icons;

namespace StellarAdmin.UI;

/// <summary>
///     Renders an option in a command menu.
/// </summary>
/// <remarks>
///     Choosing the item raises an <c>action</c> event on the <c>&lt;sa-command&gt;</c>, with
///     the item's <c>value</c> in <c>detail.value</c>.
/// </remarks>
[HtmlTargetElement("sa-command-item")]
public sealed class CommandItemTagHelper : StellarAdminTagHelperBase
{
    private readonly IconOptions _iconOptions;

    /// <summary>
    ///     Gets or sets a value that indicates whether the item shows a check mark.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the item shows a check mark, for example to mark the
    ///     current choice; otherwise, <see langword="false" />. The default is
    ///     <see langword="false" />.
    /// </value>
    /// <remarks>
    ///     The check mark is hidden when the item has a shortcut.
    /// </remarks>
    [HtmlAttributeName("checked")]
    public bool? Checked { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether the item is disabled.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the item can't be highlighted or chosen; otherwise,
    ///     <see langword="false" />. The default is <see langword="false" />.
    /// </value>
    [HtmlAttributeName("disabled")]
    public bool? Disabled { get; set; }

    /// <summary>
    ///     Gets or sets additional text that the search matches, such as synonyms.
    /// </summary>
    [HtmlAttributeName("keywords")]
    public string? Keywords { get; set; }

    /// <summary>
    ///     Gets or sets the text that the search matches, when the item's content isn't plain
    ///     text.
    /// </summary>
    /// <value>
    ///     The default is the item's text.
    /// </value>
    /// <remarks>
    ///     It isn't the item's accessible name. Use <c>aria-label</c> for that.
    /// </remarks>
    [HtmlAttributeName("label")]
    public string? Label { get; set; }

    /// <summary>
    ///     Gets or sets the page that choosing the item opens.
    /// </summary>
    /// <value>
    ///     The <c>value</c> of an <c>&lt;sa-command-page&gt;</c> in the same command. The default
    ///     is no page.
    /// </value>
    [HtmlAttributeName("page")]
    public string? CommandPage { get; set; }

    /// <summary>
    ///     Gets or sets a keyboard shortcut that runs the item, such as <c>mod+p</c>.
    /// </summary>
    /// <value>
    ///     The keys, where <c>mod</c> is Command on Apple platforms and Control elsewhere. The
    ///     default is no shortcut.
    /// </value>
    /// <remarks>
    ///     The shortcut works while the command is on the page, even when the search hides the
    ///     item. Add an <c>&lt;sa-command-shortcut&gt;</c> to the item to show the keys.
    /// </remarks>
    [HtmlAttributeName("shortcut")]
    public string? Shortcut { get; set; }

    /// <summary>
    ///     Gets or sets the value that the search matches and that the item reports when chosen.
    /// </summary>
    /// <value>
    ///     The default is a generated value.
    /// </value>
    /// <remarks>
    ///     Set it when the <c>action</c> handler needs to know which item ran. Without it, the
    ///     search matches the item's text.
    /// </remarks>
    [HtmlAttributeName("value")]
    public string? Value { get; set; }

    /// <summary>
    ///     Initializes a new instance of the <see cref="CommandItemTagHelper" /> class.
    /// </summary>
    /// <param name="iconOptions">The icon options that supply the check mark.</param>
    public CommandItemTagHelper(IOptions<IconOptions> iconOptions)
    {
        ArgumentNullException.ThrowIfNull(iconOptions);
        _iconOptions = iconOptions.Value;
    }

    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-command-item";

        CommandRenderingHelper.RenderItem(
            output,
            _iconOptions,
            Value,
            Keywords,
            Label,
            CommandPage,
            Shortcut,
            Disabled,
            Checked
        );

        return Task.CompletedTask;
    }
}
