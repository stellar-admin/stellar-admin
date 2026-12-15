using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Options;
using StellarAdmin.UI.Icons;

namespace StellarAdmin.UI;

/// <summary>
///     Renders a modal dialog that holds a command menu, such as a command palette.
/// </summary>
/// <remarks>
///     Open it with a <c>ui-dialog-trigger</c> whose <c>for</c> names the dialog's <c>id</c>, or by
///     setting the dialog element's <c>open</c> property.
/// </remarks>
[HtmlTargetElement("sa-command-dialog")]
public sealed class CommandDialogTagHelper : StellarAdminTagHelperBase
{
    private readonly IconOptions _iconOptions;

    /// <summary>
    ///     Gets or sets the visually hidden description of the dialog.
    /// </summary>
    /// <value>
    ///     The default is <c>Search for a command to run...</c>.
    /// </value>
    [HtmlAttributeName("description")]
    public string? Description { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether the dialog shows a close button in its corner.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the dialog shows a close button; otherwise,
    ///     <see langword="false" />. The default is <see langword="false" />.
    /// </value>
    /// <remarks>
    ///     Pressing Escape always closes the dialog.
    /// </remarks>
    [HtmlAttributeName("show-close-button")]
    public bool? ShowCloseButton { get; set; }

    /// <summary>
    ///     Gets or sets the visually hidden title of the dialog.
    /// </summary>
    /// <value>
    ///     The default is <c>Command Palette</c>.
    /// </value>
    [HtmlAttributeName("title")]
    public string? Title { get; set; }

    /// <summary>
    ///     Initializes a new instance of the <see cref="CommandDialogTagHelper" /> class.
    /// </summary>
    /// <param name="iconOptions">The icon options that supply the close icon.</param>
    public CommandDialogTagHelper(IOptions<IconOptions> iconOptions)
    {
        ArgumentNullException.ThrowIfNull(iconOptions);
        _iconOptions = iconOptions.Value;
    }

    /// <summary>
    ///     Gets or sets the context of the executing view.
    /// </summary>
    [HtmlAttributeNotBound]
    [ViewContext]
    public ViewContext? ViewContext { get; set; }

    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var effectiveTitle = Title ?? "Command Palette";
        var effectiveDescription = Description ?? "Search for a command to run...";

        // The id names the ui-dialog, so a ui-dialog-trigger elsewhere opens it with for="id"
        var dialogId =
            output.Attributes["id"]?.Value?.ToString()
            ?? $"sa-command-dialog-{GetUniqueId(context)}";
        output.Attributes.RemoveAll("id");

        var dialog = new TagBuilder("ui-dialog");
        dialog.Attributes["id"] = dialogId;
        output.PreElement.AppendHtml(dialog.RenderStartTag());
        output.PostElement.AppendHtml(dialog.RenderEndTag());

        output.TagName = "ui-dialog-content";
        output.TagMode = TagMode.StartTagAndEndTag;

        output.Attributes.SetAttribute("hidden", "");
        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-dialog-content", "sa-command-dialog", output.GetUserSuppliedClass())
        );

        var header = new TagBuilder("div");
        header.Attributes["data-slot"] = "dialog-header";
        header.Attributes["class"] = JoinCssClasses("sa-dialog-header", "sr-only");

        var title = new TagBuilder("ui-dialog-title");
        title.Attributes["class"] = "sa-dialog-title";
        title.InnerHtml.Append(effectiveTitle);

        var description = new TagBuilder("ui-dialog-description");
        description.Attributes["class"] = "sa-dialog-description";
        description.InnerHtml.Append(effectiveDescription);

        header.InnerHtml.AppendHtml(title);
        header.InnerHtml.AppendHtml(description);
        output.PreContent.AppendHtml(header);

        if (ShowCloseButton == true)
        {
            var closeButtonOutput = new TagHelperOutput(
                "button",
                [new TagHelperAttribute("type", "button")],
                (_, _) => Task.FromResult<TagHelperContent>(new DefaultTagHelperContent())
            );
            ButtonRenderingHelper.RenderAttributes(
                closeButtonOutput,
                ButtonVariant.Ghost,
                ButtonSize.IconSmall
            );
            closeButtonOutput.Content.AppendHtml(
                _iconOptions.RenderIcon(SemanticIconRole.Close, ("class", "size-4"))
            );
            closeButtonOutput.Content.AppendHtml("<span class=\"sr-only\">Close</span>");

            var close = new TagBuilder("ui-dialog-close");
            close.Attributes["class"] = "sa-dialog-close";
            close.InnerHtml.AppendHtml(closeButtonOutput);
            output.PostContent.AppendHtml(close);
        }

        ModuleScript.AppendOnce(output, ViewContext, "dialog.js");

        return Task.CompletedTask;
    }
}
