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

        var parts = new Parts(_iconOptions, id);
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

    // Builds the editor's parts: the toolbar, link popover, slash menu, table handles and selection
    // bubble, drawn with the library's buttons, toggles, menus and tooltips. Each control names its
    // action in data-action, which the script runs and keeps checked or disabled.
    private sealed class Parts(IconOptions iconOptions, string id)
    {
        public IHtmlContent Toolbar(
            string? toolbarClass,
            bool uploads,
            bool disabled,
            bool linkPopover
        )
        {
            var toolbar = new TagBuilder("ui-toolbar");
            toolbar.Attributes.Add("aria-label", "Formatting");
            toolbar.Attributes.Add("data-orientation", "horizontal");
            toolbar.Attributes.Add(
                "class",
                JoinCssClasses("sa-rich-text-editor-toolbar", toolbarClass)
            );
            if (disabled)
            {
                toolbar.Attributes.Add("disabled", "");
                toolbar.Attributes.Add("inert", "");
            }

            var content = toolbar.InnerHtml;
            content.AppendHtml(Button("undo", "Undo", SemanticIconRole.RichTextUndo, "Mod Z"));
            content.AppendHtml(
                Button("redo", "Redo", SemanticIconRole.RichTextRedo, "Mod Shift Z")
            );
            content.AppendHtml(ToolbarSeparator());
            content.AppendHtml(BlockMenu());
            content.AppendHtml(ToolbarSeparator());
            content.AppendHtml(Toggle("bold", "Bold", SemanticIconRole.RichTextBold, "Mod B"));
            content.AppendHtml(
                Toggle("italic", "Italic", SemanticIconRole.RichTextItalic, "Mod I")
            );
            content.AppendHtml(
                Toggle("underline", "Underline", SemanticIconRole.RichTextUnderline, "Mod U")
            );
            content.AppendHtml(
                Toggle(
                    "strike",
                    "Strikethrough",
                    SemanticIconRole.RichTextStrikethrough,
                    "Mod Shift S"
                )
            );
            content.AppendHtml(
                Toggle("code", "Inline code", SemanticIconRole.RichTextCode, "Mod E")
            );
            content.AppendHtml(ToolbarSeparator());
            content.AppendHtml(
                Toggle("bullet-list", "Bulleted list", SemanticIconRole.RichTextBulletedList)
            );
            content.AppendHtml(
                Toggle("ordered-list", "Numbered list", SemanticIconRole.RichTextNumberedList)
            );
            content.AppendHtml(
                Toggle("blockquote", "Quote", SemanticIconRole.RichTextQuote, "Mod Shift B")
            );
            content.AppendHtml(
                Toggle("code-block", "Code block", SemanticIconRole.RichTextCodeBlock)
            );
            content.AppendHtml(ToolbarSeparator());
            content.AppendHtml(LinkButton(linkPopover));
            if (uploads)
            {
                content.AppendHtml(Button("image", "Insert image", SemanticIconRole.RichTextImage));
            }

            content.AppendHtml(Button("table", "Insert table", SemanticIconRole.RichTextTable));
            content.AppendHtml(
                Button("horizontal-rule", "Insert divider", SemanticIconRole.RichTextDivider)
            );

            return toolbar;
        }

        public IHtmlContent LinkPopover()
        {
            var form = new TagBuilder("div");
            form.Attributes.Add("class", "sa-rich-text-editor-link-form");

            var input = Element("input");
            input.TagMode = TagMode.StartTagOnly;
            input.Attributes.SetAttribute("type", "url");
            input.Attributes.SetAttribute("aria-label", "Link address");
            input.Attributes.SetAttribute("placeholder", "https://");
            InputRenderingHelper.RenderAttributes(input, "url");
            form.InnerHtml.AppendHtml(input);

            var apply = ButtonElement(ButtonVariant.Default, ButtonSize.Default);
            apply.Attributes.SetAttribute("data-link-action", "apply");
            apply.Content.Append("Apply");
            form.InnerHtml.AppendHtml(apply);

            var remove = ButtonElement(ButtonVariant.Ghost, ButtonSize.Icon);
            remove.Attributes.SetAttribute("data-link-action", "remove");
            remove.Attributes.SetAttribute("aria-label", "Remove link");
            remove.Content.AppendHtml(Icon(SemanticIconRole.RichTextUnlink));
            form.InnerHtml.AppendHtml(remove);

            var content = new TagBuilder("ui-popover-content");
            content.Attributes.Add("hidden", "");
            content.Attributes.Add("side", "bottom");
            content.Attributes.Add("align", "start");
            content.Attributes.Add("side-offset", "8");
            content.Attributes.Add("aria-label", "Link");
            content.Attributes.Add("class", "sa-rich-text-editor-link");
            content.InnerHtml.AppendHtml(form);

            var popover = new TagBuilder("ui-popover");
            popover.Attributes.Add("id", $"{id}-link");
            popover.Attributes.Add("data-rich-text-editor-link", "");
            popover.InnerHtml.AppendHtml(content);

            return popover;
        }

        public IHtmlContent SlashMenu(bool uploads)
        {
            var popup = new TagBuilder("prosekit-autocomplete-popup");
            popup.Attributes.Add("class", "sa-rich-text-editor-menu");

            var empty = new TagBuilder("prosekit-autocomplete-empty");
            empty.Attributes.Add("class", "sa-rich-text-editor-menu-empty");
            empty.InnerHtml.Append("No matching blocks");
            popup.InnerHtml.AppendHtml(empty);

            popup.InnerHtml.AppendHtml(
                SlashItem(
                    "paragraph",
                    "Text",
                    SemanticIconRole.RichTextParagraph,
                    "text paragraph plain"
                )
            );
            popup.InnerHtml.AppendHtml(
                SlashItem(
                    "h1",
                    "Heading 1",
                    SemanticIconRole.RichTextHeading1,
                    "heading 1 h1 title",
                    "#"
                )
            );
            popup.InnerHtml.AppendHtml(
                SlashItem(
                    "h2",
                    "Heading 2",
                    SemanticIconRole.RichTextHeading2,
                    "heading 2 h2 subtitle",
                    "##"
                )
            );
            popup.InnerHtml.AppendHtml(
                SlashItem(
                    "h3",
                    "Heading 3",
                    SemanticIconRole.RichTextHeading3,
                    "heading 3 h3",
                    "###"
                )
            );
            popup.InnerHtml.AppendHtml(
                SlashItem(
                    "bullet-list",
                    "Bulleted list",
                    SemanticIconRole.RichTextBulletedList,
                    "bulleted list unordered ul",
                    "-"
                )
            );
            popup.InnerHtml.AppendHtml(
                SlashItem(
                    "ordered-list",
                    "Numbered list",
                    SemanticIconRole.RichTextNumberedList,
                    "numbered list ordered ol",
                    "1."
                )
            );
            popup.InnerHtml.AppendHtml(
                SlashItem(
                    "blockquote",
                    "Quote",
                    SemanticIconRole.RichTextQuote,
                    "quote blockquote",
                    ">"
                )
            );
            popup.InnerHtml.AppendHtml(
                SlashItem(
                    "code-block",
                    "Code block",
                    SemanticIconRole.RichTextCodeBlock,
                    "code block pre",
                    "```"
                )
            );
            if (uploads)
            {
                popup.InnerHtml.AppendHtml(
                    SlashItem(
                        "image",
                        "Image",
                        SemanticIconRole.RichTextImage,
                        "image picture photo upload"
                    )
                );
            }

            popup.InnerHtml.AppendHtml(
                SlashItem("table", "Table", SemanticIconRole.RichTextTable, "table grid")
            );
            popup.InnerHtml.AppendHtml(
                SlashItem(
                    "horizontal-rule",
                    "Divider",
                    SemanticIconRole.RichTextDivider,
                    "divider horizontal rule hr line",
                    "---"
                )
            );

            var positioner = Positioner("prosekit-autocomplete-positioner", "bottom-start", popup);
            var root = new TagBuilder("prosekit-autocomplete-root");
            root.Attributes.Add("data-slot", "rich-text-editor-slash-menu");
            root.InnerHtml.AppendHtml(positioner);

            return root;
        }

        public IHtmlContent TableHandles()
        {
            var root = new TagBuilder("prosekit-table-handle-root");
            root.InnerHtml.AppendHtml(new TagBuilder("prosekit-table-handle-drag-preview"));
            root.InnerHtml.AppendHtml(new TagBuilder("prosekit-table-handle-drop-indicator"));
            root.InnerHtml.AppendHtml(TableHandle("column"));
            root.InnerHtml.AppendHtml(TableHandle("row"));

            return root;
        }

        public IHtmlContent Bubble()
        {
            var popup = new TagBuilder("prosekit-inline-popover-popup");
            popup.Attributes.Add("data-slot", "rich-text-editor-bubble");
            popup.Attributes.Add("class", "sa-rich-text-editor-bubble");
            popup.InnerHtml.AppendHtml(
                Toggle("bold", "Bold", SemanticIconRole.RichTextBold, tooltip: false)
            );
            popup.InnerHtml.AppendHtml(
                Toggle("italic", "Italic", SemanticIconRole.RichTextItalic, tooltip: false)
            );
            popup.InnerHtml.AppendHtml(
                Toggle("underline", "Underline", SemanticIconRole.RichTextUnderline, tooltip: false)
            );
            popup.InnerHtml.AppendHtml(
                Toggle("code", "Inline code", SemanticIconRole.RichTextCode, tooltip: false)
            );
            popup.InnerHtml.AppendHtml(Separator());
            popup.InnerHtml.AppendHtml(
                Toggle("link", "Link", SemanticIconRole.RichTextLink, tooltip: false)
            );

            var positioner = new TagBuilder("prosekit-inline-popover-positioner");
            positioner.Attributes.Add("placement", "top");
            positioner.Attributes.Add("offset", "8");
            positioner.InnerHtml.AppendHtml(popup);

            var root = new TagBuilder("prosekit-inline-popover-root");
            root.InnerHtml.AppendHtml(positioner);

            return root;
        }

        private IHtmlContent BlockMenu()
        {
            var trigger = ButtonElement(ButtonVariant.Ghost, ButtonSize.Small);
            trigger.Attributes.SetAttribute("aria-label", "Text style");
            trigger.PreElement.AppendHtml("<ui-toolbar-button><ui-menu-trigger>");
            trigger.PostElement.AppendHtml("</ui-menu-trigger></ui-toolbar-button>");
            var label = new TagBuilder("span");
            label.Attributes.Add("data-slot", "rich-text-editor-block-label");
            label.Attributes.Add("data-default", "Text");
            label.InnerHtml.Append("Text");
            trigger.Content.AppendHtml(label);
            trigger.Content.AppendHtml(Icon(SemanticIconRole.DropdownIndicator));

            var group = new TagBuilder("ui-menu-radio-group");
            group.InnerHtml.AppendHtml(BlockItem("paragraph", "Text", "Mod Alt 0"));
            group.InnerHtml.AppendHtml(BlockItem("h1", "Heading 1", "Mod Alt 1"));
            group.InnerHtml.AppendHtml(BlockItem("h2", "Heading 2", "Mod Alt 2"));
            group.InnerHtml.AppendHtml(BlockItem("h3", "Heading 3", "Mod Alt 3"));

            var content = Element();
            MenuInternals.RenderContent(content, MenuSide.Bottom, MenuAlign.Start);
            content.Content.AppendHtml(group);

            var menu = new TagBuilder("ui-menu");
            menu.Attributes.Add("id", $"{id}-block");
            menu.InnerHtml.AppendHtml(trigger);
            menu.InnerHtml.AppendHtml(content);

            return menu;
        }

        private IHtmlContent BlockItem(string value, string text, string shortcut)
        {
            var item = Element();
            MenuInternals.RenderRadioItem(item, value, closeOnSelect: true, disabled: null);
            item.Attributes.SetAttribute("data-label", text);
            item.Attributes.SetAttribute("data-shortcut", NormalizeShortcut(shortcut));
            item.Content.AppendHtml(MenuInternals.ItemIndicator(iconOptions));
            item.Content.Append(text);
            item.Content.AppendHtml(Shortcut(shortcut));

            return item;
        }

        private TagHelperOutput Button(
            string action,
            string label,
            SemanticIconRole icon,
            string? shortcut = null
        )
        {
            var button = ButtonElement(ButtonVariant.Ghost, ButtonSize.IconSmall);
            button.Attributes.SetAttribute("aria-label", label);
            button.Attributes.SetAttribute("data-action", action);
            button.PreElement.AppendHtml(
                shortcut == null
                    ? "<ui-tooltip><ui-tooltip-trigger><ui-toolbar-button>"
                    : $"<ui-tooltip shortcut=\"{NormalizeShortcut(shortcut)}\"><ui-tooltip-trigger><ui-toolbar-button>"
            );
            button.PostElement.AppendHtml("</ui-toolbar-button></ui-tooltip-trigger>");
            button.Content.AppendHtml(Icon(icon));
            button.PostElement.AppendHtml(TooltipContent(label, shortcut));
            button.PostElement.AppendHtml("</ui-tooltip>");

            return button;
        }

        private static TagHelperOutput ButtonElement(ButtonVariant variant, ButtonSize size)
        {
            var button = Element("button");
            button.Attributes.SetAttribute("type", "button");
            ButtonRenderingHelper.RenderAttributes(button, variant, size);

            return button;
        }

        // An empty element for a library component's rendering helper to draw
        private static TagHelperOutput Element(string tagName = "div")
        {
            return new TagHelperOutput(
                tagName,
                [],
                (_, _) => Task.FromResult<TagHelperContent>(new DefaultTagHelperContent())
            );
        }

        private IHtmlContent Icon(SemanticIconRole role, string? cssClass = null)
        {
            return cssClass == null
                ? iconOptions.RenderIcon(role, ("aria-hidden", "true"))
                : iconOptions.RenderIcon(role, ("class", cssClass), ("aria-hidden", "true"));
        }

        private TagHelperOutput LinkButton(bool linkPopover)
        {
            var button = ButtonElement(ButtonVariant.Ghost, ButtonSize.IconSmall);
            button.Attributes.SetAttribute("aria-label", "Link");
            button.Attributes.SetAttribute("data-action", "link");
            if (linkPopover)
            {
                button.PreElement.AppendHtml(
                    $"<ui-tooltip><ui-tooltip-trigger><ui-toolbar-button><ui-popover-trigger for=\"{id}-link\">"
                );
                button.PostElement.AppendHtml(
                    "</ui-popover-trigger></ui-toolbar-button></ui-tooltip-trigger>"
                );
            }
            else
            {
                button.PreElement.AppendHtml("<ui-tooltip><ui-tooltip-trigger><ui-toolbar-button>");
                button.PostElement.AppendHtml("</ui-toolbar-button></ui-tooltip-trigger>");
            }

            button.Content.AppendHtml(Icon(SemanticIconRole.RichTextLink));
            button.PostElement.AppendHtml(TooltipContent("Link", shortcut: null));
            button.PostElement.AppendHtml("</ui-tooltip>");

            return button;
        }

        private TagBuilder MenuItem(
            string action,
            string text,
            SemanticIconRole icon,
            bool destructive = false
        )
        {
            var item = new TagBuilder("prosekit-menu-item");
            item.Attributes.Add("data-table-action", action);
            item.Attributes.Add("data-slot", "menu-item");
            if (destructive)
            {
                item.Attributes.Add("data-destructive", "");
            }

            item.Attributes.Add("class", "sa-menu-item");
            item.InnerHtml.AppendHtml(Icon(icon));
            item.InnerHtml.Append(text);

            return item;
        }

        private TagBuilder MenuCheckItem(string action, string text, SemanticIconRole icon)
        {
            var item = new TagBuilder("prosekit-menu-item");
            item.Attributes.Add("data-table-action", action);
            item.Attributes.Add("data-state", "unchecked");
            item.Attributes.Add("data-slot", "menu-checkbox-item");
            item.Attributes.Add("class", "sa-menu-item sa-menu-checkbox-item");
            item.InnerHtml.AppendHtml(Icon(icon));
            item.InnerHtml.Append(text);

            var indicator = new TagBuilder("span");
            indicator.Attributes.Add("class", "sa-menu-item-indicator");
            indicator.Attributes.Add("data-slot", "menu-checkbox-item-indicator");
            indicator.InnerHtml.AppendHtml(Icon(SemanticIconRole.MenuItemSelected, "size-4"));
            item.InnerHtml.AppendHtml(indicator);

            return item;
        }

        // The table handle menus are ProseKit's, so their separator is a plain one, not ui-sdk's
        private static TagBuilder MenuSeparator()
        {
            var separator = new TagBuilder("div");
            separator.Attributes.Add("role", "separator");
            separator.Attributes.Add("class", "sa-menu-separator");

            return separator;
        }

        private static string NormalizeShortcut(string shortcut) =>
            string.Join('+', shortcut.Split(' ')).ToLowerInvariant();

        private static TagBuilder Positioner(string tagName, string placement, IHtmlContent popup)
        {
            var positioner = new TagBuilder(tagName);
            positioner.Attributes.Add("placement", placement);
            positioner.Attributes.Add("offset", "6");
            positioner.InnerHtml.AppendHtml(popup);

            return positioner;
        }

        private static TagHelperOutput Separator()
        {
            var separator = Element();
            SeparatorRenderingHelper.Render(separator, SeparatorOrientation.Vertical);

            return separator;
        }

        // A key combination as keyboard keys, in a menu item's shortcut or a tooltip's key group.
        // Modifier keys carry data-key so the script formats them for the user's platform.
        private static TagHelperOutput Shortcut(string shortcut, bool keyGroup = false)
        {
            var group = Element();
            if (keyGroup)
            {
                KbdRenderingHelper.RenderGroup(group);
            }
            else
            {
                MenuInternals.RenderShortcut(group);
            }

            foreach (var key in shortcut.Split(' '))
            {
                var kbd = Element();
                KbdRenderingHelper.RenderKey(kbd);
                if (key is "Mod" or "Shift" or "Alt")
                {
                    kbd.Attributes.SetAttribute("data-key", key.ToLowerInvariant());
                }

                kbd.Content.Append(key == "Mod" ? "Ctrl" : key);
                group.Content.AppendHtml(kbd);
            }

            return group;
        }

        private TagBuilder SlashItem(
            string name,
            string text,
            SemanticIconRole icon,
            string keywords,
            string? markdown = null
        )
        {
            var item = new TagBuilder("prosekit-autocomplete-item");
            item.Attributes.Add("value", keywords);
            item.Attributes.Add("data-slash", name);
            item.Attributes.Add("data-slot", "menu-item");
            item.Attributes.Add("class", "sa-menu-item");
            item.InnerHtml.AppendHtml(Icon(icon));
            item.InnerHtml.Append(text);
            if (markdown != null)
            {
                var shortcut = Element();
                MenuInternals.RenderShortcut(shortcut);
                shortcut.Content.Append(markdown);
                item.InnerHtml.AppendHtml(shortcut);
            }

            return item;
        }

        private TagBuilder TableHandle(string axis)
        {
            var column = axis == "column";

            var popup = new TagBuilder("prosekit-menu-popup");
            popup.Attributes.Add("class", "sa-rich-text-editor-menu");
            popup.InnerHtml.AppendHtml(
                column
                    ? MenuItem(
                        "column-before",
                        "Insert column left",
                        SemanticIconRole.RichTextInsertColumnBefore
                    )
                    : MenuItem(
                        "row-above",
                        "Insert row above",
                        SemanticIconRole.RichTextInsertRowAbove
                    )
            );
            popup.InnerHtml.AppendHtml(
                column
                    ? MenuItem(
                        "column-after",
                        "Insert column right",
                        SemanticIconRole.RichTextInsertColumnAfter
                    )
                    : MenuItem(
                        "row-below",
                        "Insert row below",
                        SemanticIconRole.RichTextInsertRowBelow
                    )
            );
            popup.InnerHtml.AppendHtml(MenuSeparator());
            popup.InnerHtml.AppendHtml(
                column
                    ? MenuCheckItem(
                        "header-column",
                        "Header column",
                        SemanticIconRole.RichTextHeaderColumn
                    )
                    : MenuCheckItem("header-row", "Header row", SemanticIconRole.RichTextHeaderRow)
            );
            popup.InnerHtml.AppendHtml(
                MenuItem("merge", "Merge cells", SemanticIconRole.RichTextMergeCells)
            );
            popup.InnerHtml.AppendHtml(
                MenuItem("split", "Split cell", SemanticIconRole.RichTextSplitCell)
            );
            popup.InnerHtml.AppendHtml(
                MenuItem("clear", "Clear contents", SemanticIconRole.RichTextClearCells)
            );
            popup.InnerHtml.AppendHtml(MenuSeparator());
            popup.InnerHtml.AppendHtml(
                column
                    ? MenuItem(
                        "delete-column",
                        "Delete column",
                        SemanticIconRole.Remove,
                        destructive: true
                    )
                    : MenuItem(
                        "delete-row",
                        "Delete row",
                        SemanticIconRole.Remove,
                        destructive: true
                    )
            );
            popup.InnerHtml.AppendHtml(
                MenuItem("delete-table", "Delete table", SemanticIconRole.Remove, destructive: true)
            );

            var trigger = new TagBuilder($"prosekit-table-handle-{axis}-menu-trigger");
            trigger.Attributes.Add("aria-label", column ? "Column options" : "Row options");
            trigger.Attributes.Add("class", "sa-rich-text-editor-table-grip");
            trigger.InnerHtml.AppendHtml(
                Icon(
                    column
                        ? SemanticIconRole.RichTextColumnHandle
                        : SemanticIconRole.RichTextRowHandle
                )
            );

            var menuRoot = new TagBuilder($"prosekit-table-handle-{axis}-menu-root");
            menuRoot.InnerHtml.AppendHtml(trigger);
            menuRoot.InnerHtml.AppendHtml(
                Positioner(
                    "prosekit-menu-positioner",
                    column ? "bottom-start" : "right-start",
                    popup
                )
            );

            var handle = new TagBuilder($"prosekit-table-handle-{axis}-popup");
            handle.Attributes.Add("data-axis", axis);
            handle.Attributes.Add("class", "sa-rich-text-editor-table-handle");
            handle.InnerHtml.AppendHtml(menuRoot);

            var positioner = new TagBuilder($"prosekit-table-handle-{axis}-positioner");
            positioner.Attributes.Add("placement", column ? "top" : "left");
            positioner.InnerHtml.AppendHtml(handle);

            return positioner;
        }

        private TagHelperOutput Toggle(
            string action,
            string label,
            SemanticIconRole icon,
            string? shortcut = null,
            bool tooltip = true
        )
        {
            var button = Element("button");
            button.Attributes.SetAttribute("type", "button");
            button.Attributes.SetAttribute("aria-label", label);
            button.Attributes.SetAttribute("data-variant", "default");
            button.Attributes.SetAttribute("data-size", "sm");
            button.Attributes.SetAttribute(
                "class",
                ToggleRenderingHelper.BuildClass(includeGroupItemToken: false, null)
            );
            if (tooltip)
            {
                button.PreElement.AppendHtml(
                    shortcut == null
                        ? $"<ui-tooltip><ui-tooltip-trigger><ui-toggle data-action=\"{action}\">"
                        : $"<ui-tooltip shortcut=\"{NormalizeShortcut(shortcut)}\"><ui-tooltip-trigger><ui-toggle data-action=\"{action}\">"
                );
                button.PostElement.AppendHtml("</ui-toggle></ui-tooltip-trigger>");
            }
            else
            {
                button.PreElement.AppendHtml($"<ui-toggle data-action=\"{action}\">");
                button.PostElement.AppendHtml("</ui-toggle>");
            }

            button.Content.AppendHtml(Icon(icon));
            if (tooltip)
            {
                button.PostElement.AppendHtml(TooltipContent(label, shortcut));
                button.PostElement.AppendHtml("</ui-tooltip>");
            }

            return button;
        }

        private static TagBuilder ToolbarSeparator()
        {
            var separator = new TagBuilder("ui-toolbar-separator");
            separator.Attributes.Add("data-orientation", "vertical");
            separator.Attributes.Add("class", "sa-separator");

            return separator;
        }

        private TagBuilder TooltipContent(string label, string? shortcut)
        {
            var content = new TagBuilder("ui-tooltip-content");
            content.Attributes.Add("hidden", "");
            content.Attributes.Add("side", "bottom");
            content.Attributes.Add("align", "center");
            content.Attributes.Add("side-offset", "8");
            content.Attributes.Add("class", "sa-tooltip-content");
            content.InnerHtml.Append(label);
            if (shortcut != null)
            {
                content.InnerHtml.Append(" ");
                content.InnerHtml.AppendHtml(Shortcut(shortcut, keyGroup: true));
            }

            return content;
        }
    }
}
