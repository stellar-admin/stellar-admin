using System.Globalization;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Options;
using StellarAdmin.UI.Icons;

namespace StellarAdmin.UI;

/// <summary>
///     Renders an editor for formatted text, such as headings, lists, links, tables and images,
///     whose value is HTML.
/// </summary>
/// <remarks>
///     <para>
///         The editor posts its HTML in a <c>&lt;textarea&gt;</c>, which shows instead of the
///         editor until the editor's script has loaded. The editor renders the module script that
///         loads it, so the script loads only on pages with an editor, including editors in htmx
///         responses.
///     </para>
///     <para>
///         The posted HTML comes from the browser. Sanitize it on the server before you store or
///         display it.
///     </para>
///     <para>
///         With <see cref="UploadUrl" />, images can be added. Each image is posted to it as the
///         multipart field <c>file</c>, with the form's antiforgery token. The endpoint answers
///         with JSON: <c>{ "url": "..." }</c> on success, or <c>{ "error": "..." }</c> with an
///         error status. The editor shows the image from that URL.
///     </para>
/// </remarks>
[HtmlTargetElement("sa-rich-text-editor", TagStructure = TagStructure.WithoutEndTag)]
public sealed class RichTextEditorTagHelper : FieldInputBaseTagHelper<RichTextEditorClassNames>
{
    private const string DefaultAccept = "image/jpeg,image/png,image/webp,image/gif,image/avif";
    private const long DefaultMaxFileSize = 5 * 1024 * 1024;
    private const int DefaultRows = 8;

    private readonly IHtmlGenerator _htmlGenerator;
    private readonly IconOptions _iconOptions;

    /// <summary>
    ///     Initializes a new instance of the <see cref="RichTextEditorTagHelper" /> class.
    /// </summary>
    /// <param name="htmlGenerator">
    ///     The generator that renders the bound textarea and the field's label and messages.
    /// </param>
    /// <param name="iconOptions">The icon options that supply the toolbar's icons.</param>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="htmlGenerator" /> is <see langword="null" />.
    /// </exception>
    public RichTextEditorTagHelper(IHtmlGenerator htmlGenerator, IOptions<IconOptions> iconOptions)
        : base(htmlGenerator)
    {
        ArgumentNullException.ThrowIfNull(iconOptions);
        _htmlGenerator = htmlGenerator ?? throw new ArgumentNullException(nameof(htmlGenerator));
        _iconOptions = iconOptions.Value;
    }

    /// <summary>
    ///     Gets or sets the image types that can be added.
    /// </summary>
    /// <value>
    ///     A comma-separated list of media types. The default is JPEG, PNG, WebP, GIF and AVIF.
    /// </value>
    [HtmlAttributeName("accept")]
    public string? Accept { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether the editor is disabled.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the editor is disabled; otherwise, <see langword="false" />.
    ///     The default is <see langword="false" />.
    /// </value>
    /// <remarks>
    ///     A disabled editor can't be focused, and its value isn't posted.
    /// </remarks>
    [HtmlAttributeName("disabled")]
    public bool? Disabled { get; set; }

    /// <summary>
    ///     Gets or sets the largest image that can be added.
    /// </summary>
    /// <value>
    ///     The size in bytes. The default is <c>5242880</c> (5 MB).
    /// </value>
    /// <remarks>
    ///     The browser checks the size before uploading. The upload endpoint must check it again.
    /// </remarks>
    [HtmlAttributeName("max-file-size")]
    public long? MaxFileSize { get; set; }

    /// <summary>
    ///     Gets or sets the hint text displayed while the editor is empty.
    /// </summary>
    [HtmlAttributeName("placeholder")]
    public string? Placeholder { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether the text can't be changed.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the text can't be changed; otherwise,
    ///     <see langword="false" />. The default is <see langword="false" />.
    /// </value>
    /// <remarks>
    ///     A read-only editor has no toolbar, but can still be focused, and its value is posted.
    /// </remarks>
    [HtmlAttributeName("readonly")]
    public bool? ReadOnly { get; set; }

    /// <summary>
    ///     Gets or sets the number of lines of text the editor has room for before it grows.
    /// </summary>
    /// <value>
    ///     The number of lines. The default is <c>8</c>.
    /// </value>
    /// <remarks>
    ///     The editor grows with its content up to a maximum height, then scrolls.
    /// </remarks>
    [HtmlAttributeName("rows")]
    public int? Rows { get; set; }

    /// <summary>
    ///     Gets or sets the URL that an added image is posted to.
    /// </summary>
    /// <value>
    ///     The URL, or <see langword="null" /> to leave out adding images. The default is
    ///     <see langword="null" />.
    /// </value>
    [HtmlAttributeName("upload-url")]
    public string? UploadUrl { get; set; }

    /// <summary>
    ///     Gets or sets the HTML to edit.
    /// </summary>
    /// <remarks>
    ///     Used when the editor isn't bound with <c>asp-for</c>.
    /// </remarks>
    [HtmlAttributeName("value")]
    public string? Value { get; set; }

    /// <inheritdoc />
    /// <exception cref="InvalidOperationException">
    ///     <see cref="Rows" /> or <see cref="MaxFileSize" /> isn't positive.
    /// </exception>
    protected override Task<FieldLayout> RenderInput(
        TagHelperContext context,
        TagHelperOutput output,
        IDictionary<string, object?>? htmlAttributes
    )
    {
        var rows = Rows ?? DefaultRows;
        if (rows <= 0)
        {
            throw new InvalidOperationException("A rich text editor's rows must be positive.");
        }

        var maxFileSize = MaxFileSize ?? DefaultMaxFileSize;
        if (maxFileSize <= 0)
        {
            throw new InvalidOperationException(
                "A rich text editor's max-file-size must be positive."
            );
        }

        var disabled = Disabled ?? false;
        var readOnly = !disabled && (ReadOnly ?? false);
        var editable = !disabled && !readOnly;
        var uploads = editable && !string.IsNullOrEmpty(UploadUrl);
        var id = $"--sa-rich-text-editor-{GetUniqueId(context)}";

        output.Attributes.RemoveAll("name");
        output.TagName = "ui-sa-rich-text-editor";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("data-slot", "rich-text-editor");
        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses(
                "sa-rich-text-editor",
                ClassNames?.Control,
                output.GetUserSuppliedClass()
            )
        );
        if (disabled)
        {
            output.Attributes.SetAttribute("data-disabled", "true");
        }

        if (readOnly)
        {
            output.Attributes.SetAttribute("data-readonly", "true");
        }

        if (uploads)
        {
            output.Attributes.SetAttribute("data-upload-url", UploadUrl);
            output.Attributes.SetAttribute(
                "data-accept",
                string.IsNullOrWhiteSpace(Accept) ? DefaultAccept : Accept
            );
            output.Attributes.SetAttribute(
                "data-max-file-size",
                maxFileSize.ToString(CultureInfo.InvariantCulture)
            );
        }

        // The label names the editing area and the textarea, which aren't both labelable
        if (WillRenderFieldLabel())
        {
            LabelId = $"sa-{GetUniqueId(context)}-label";
        }

        var editor = new TagHelperAttributeList
        {
            { "data-slot", "rich-text-editor-content" },
            {
                "class",
                JoinCssClasses("sa-rich-text-editor-content sa-rich-text", ClassNames?.Editor)
                    ?? string.Empty
            },
            { "role", "textbox" },
            { "aria-multiline", "true" },
            { "style", $"--_rows: {rows.ToString(CultureInfo.InvariantCulture)}" },
        };
        if (LabelId != null)
        {
            editor.SetAttribute("aria-labelledby", LabelId);
        }

        if (disabled)
        {
            editor.SetAttribute("aria-disabled", "true");
        }

        // The content of a read-only editor isn't editable, so it would otherwise not be focusable
        if (readOnly)
        {
            editor.SetAttribute("aria-readonly", "true");
            editor.SetAttribute("tabindex", "0");
        }

        ApplyFieldAttributes(context, editor, FieldLayout.Stacked);

        var textarea = GenerateTextarea(htmlAttributes, rows);
        foreach (var name in new[] { "aria-labelledby", "aria-describedby", "aria-invalid" })
        {
            if (editor[name]?.Value?.ToString() is { } value)
            {
                textarea.MergeAttribute(name, value, replaceExisting: true);
            }
        }

        if (disabled)
        {
            textarea.MergeAttribute("disabled", "disabled");
        }

        if (readOnly)
        {
            textarea.MergeAttribute("readonly", "readonly");
        }

        var parts = new RichTextEditorRenderer(_iconOptions, id);
        if (!readOnly)
        {
            output.Content.AppendHtml(
                parts.Toolbar(ClassNames?.Toolbar, uploads, disabled, linkPopover: editable)
            );
        }

        var editorElement = new TagBuilder("div");
        foreach (var attribute in editor)
        {
            editorElement.MergeAttribute(attribute.Name, attribute.Value?.ToString());
        }

        output.Content.AppendHtml(editorElement);
        output.Content.AppendHtml(textarea);

        var note = new TagBuilder("p");
        note.Attributes.Add("data-slot", "rich-text-editor-note");
        note.Attributes.Add("class", "sa-rich-text-editor-note");
        note.Attributes.Add("aria-live", "polite");
        note.Attributes.Add("hidden", "hidden");
        output.Content.AppendHtml(note);

        if (editable)
        {
            output.Content.AppendHtml(parts.LinkPopover());
            output.Content.AppendHtml(parts.SlashMenu(uploads));
            output.Content.AppendHtml(parts.TableHandles());
            output.Content.AppendHtml(parts.Bubble());
        }

        ModuleScript.AppendOnce(output, ViewContext, "rich-text-editor.js");

        return Task.FromResult(FieldLayout.Stacked);
    }

    private TagBuilder GenerateTextarea(IDictionary<string, object?>? htmlAttributes, int rows)
    {
        var textarea =
            For == null
                ? new TagBuilder("textarea")
                : _htmlGenerator.GenerateTextArea(
                    ViewContext,
                    For.ModelExplorer,
                    For.Name,
                    rows,
                    columns: 0,
                    htmlAttributes: htmlAttributes
                );

        if (For == null)
        {
            if (htmlAttributes != null)
            {
                textarea.MergeAttributes(htmlAttributes, replaceExisting: true);
            }

            if (Name != null)
            {
                textarea.MergeAttribute("name", Name, replaceExisting: true);
            }

            textarea.MergeAttribute("rows", rows.ToString(CultureInfo.InvariantCulture));
            textarea.InnerHtml.Append(Value ?? string.Empty);
        }

        textarea.Attributes.Add("data-slot", "textarea");
        textarea.Attributes.Add("class", "sa-textarea");
        if (!string.IsNullOrEmpty(Placeholder))
        {
            textarea.MergeAttribute("placeholder", Placeholder, replaceExisting: true);
        }

        return textarea;
    }
}
