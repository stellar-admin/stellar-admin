using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Options;
using StellarAdmin.UI.Icons;

namespace StellarAdmin.UI;

/// <summary>
///     Renders a control that scrolls a message scroller to the end of its transcript.
/// </summary>
/// <remarks>
///     Put a single button inside it, or leave it empty for a secondary icon button with an arrow
///     icon. The button stays hidden and inert while the transcript is at the end or heading there.
/// </remarks>
[HtmlTargetElement("sa-message-scroller-button")]
public sealed class MessageScrollerButtonTagHelper : StellarAdminTagHelperBase
{
    private readonly IconOptions _iconOptions;

    /// <summary>
    ///     Gets or sets the <c>id</c> of the message scroller this control scrolls when it isn't
    ///     inside one.
    /// </summary>
    /// <value>
    ///     The <c>id</c> of an <c>&lt;sa-message-scroller&gt;</c>, or <see langword="null" /> to
    ///     scroll the message scroller the control is in. The default is <see langword="null" />.
    /// </value>
    [HtmlAttributeName("for")]
    public string? For { get; set; }

    /// <summary>
    ///     Gets or sets the size of the button the control renders when it's empty.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the size of the button. The default is
    ///     <see cref="ButtonSize.IconSmall" />.
    /// </value>
    [HtmlAttributeName("size")]
    public ButtonSize? Size { get; set; }

    /// <summary>
    ///     Gets or sets the visual style of the button the control renders when it's empty.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the visual style of the button. The
    ///     default is <see cref="ButtonVariant.Secondary" />.
    /// </value>
    [HtmlAttributeName("variant")]
    public ButtonVariant? Variant { get; set; }

    /// <summary>
    ///     Initializes a new instance of the <see cref="MessageScrollerButtonTagHelper" /> class.
    /// </summary>
    /// <param name="iconOptions">The icon options that supply the default arrow icon.</param>
    public MessageScrollerButtonTagHelper(IOptions<IconOptions> iconOptions)
    {
        ArgumentNullException.ThrowIfNull(iconOptions);
        _iconOptions = iconOptions.Value;
    }

    /// <inheritdoc />
    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-scroll-area-scroll-to-end";
        output.TagMode = TagMode.StartTagAndEndTag;

        output.Attributes.SetAttribute("data-slot", "scroll-area-scroll-to-end");
        if (!string.IsNullOrWhiteSpace(For))
        {
            output.Attributes.SetAttribute("for", For);
        }

        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-message-scroller-button", output.GetUserSuppliedClass())
        );

        var childContent = await output.GetChildContentAsync();
        if (childContent.IsEmptyOrWhiteSpace)
        {
            RenderDefaultButton(output);
        }
        else
        {
            output.Content.SetHtmlContent(childContent);
        }
    }

    private void RenderDefaultButton(TagHelperOutput output)
    {
        var button = new TagBuilder("button");
        button.Attributes["type"] = "button";
        button.Attributes["data-slot"] = "button";
        button.AddCssClass(
            ButtonRenderingHelper.GetCssClasses(
                Variant ?? ButtonVariant.Secondary,
                Size ?? ButtonSize.IconSmall
            )
        );

        var label = output.Attributes["aria-label"]?.Value?.ToString();
        if (label is not null)
        {
            output.Attributes.RemoveAll("aria-label");
        }

        button.Attributes["aria-label"] = label ?? "Scroll to end";
        button.InnerHtml.AppendHtml(_iconOptions.RenderIcon(SemanticIconRole.ScrollToEnd));

        output.Content.SetHtmlContent(button);
    }
}
