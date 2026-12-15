using System.Globalization;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Options;
using StellarAdmin.UI.Icons;

namespace StellarAdmin.UI;

/// <summary>
///     Renders an image picker that uploads the picked file straight away.
/// </summary>
/// <remarks>
///     <para>
///         The file is posted to <see cref="UploadUrl" /> as the multipart field <c>file</c>, with
///         the form's antiforgery token. The endpoint answers with JSON:
///         <c>{ "value": "...", "url": "..." }</c> on success, or <c>{ "error": "..." }</c> with an
///         error status. The form posts the returned value.
///     </para>
///     <para>
///         Replacing and removing the image take effect when the form is saved.
///     </para>
/// </remarks>
[HtmlTargetElement("sa-image-upload", TagStructure = TagStructure.WithoutEndTag)]
public sealed class ImageUploadTagHelper : FieldInputBaseTagHelper<ImageUploadClassNames>
{
    private const string DefaultAccept = "image/jpeg,image/png,image/webp,image/gif,image/avif";
    private const long DefaultMaxFileSize = 5 * 1024 * 1024;

    private readonly IconOptions _iconOptions;

    /// <summary>
    ///     Initializes a new instance of the <see cref="ImageUploadTagHelper" /> class.
    /// </summary>
    /// <param name="htmlGenerator">The generator that renders a bound label and error.</param>
    /// <param name="iconOptions">The icon options that supply the control's icons.</param>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="htmlGenerator" /> is <see langword="null" />.
    /// </exception>
    public ImageUploadTagHelper(IHtmlGenerator htmlGenerator, IOptions<IconOptions> iconOptions)
        : base(htmlGenerator)
    {
        ArgumentNullException.ThrowIfNull(iconOptions);
        _iconOptions = iconOptions.Value;
    }

    /// <summary>
    ///     Gets or sets the accepted image types.
    /// </summary>
    /// <value>
    ///     A comma-separated list of media types. The default is JPEG, PNG, WebP, GIF and AVIF.
    /// </value>
    [HtmlAttributeName("accept")]
    public string? Accept { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether the control is disabled.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the control is disabled; otherwise, <see langword="false" />.
    ///     The default is <see langword="false" />.
    /// </value>
    /// <remarks>
    ///     A disabled control doesn't post its value.
    /// </remarks>
    [HtmlAttributeName("disabled")]
    public bool? Disabled { get; set; }

    /// <summary>
    ///     Gets or sets the <c>id</c> of the form that the value belongs to.
    /// </summary>
    /// <remarks>
    ///     Use it when the control is outside that form.
    /// </remarks>
    [HtmlAttributeName("form")]
    public string? FormName { get; set; }

    /// <summary>
    ///     Gets or sets how the control arranges the image and its actions.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the layout. The default is
    ///     <see cref="ImageUploadLayout.Dropzone" />.
    /// </value>
    [HtmlAttributeName("layout")]
    public ImageUploadLayout? Layout { get; set; }

    /// <summary>
    ///     Gets or sets the largest file accepted.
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
    ///     Gets or sets a value that indicates whether the image can't be changed.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the image can't be changed; otherwise,
    ///     <see langword="false" />. The default is <see langword="false" />.
    /// </value>
    /// <remarks>
    ///     A read-only control shows the image alone, without the upload area, the buttons or the
    ///     accepted types, and its value is posted.
    /// </remarks>
    [HtmlAttributeName("readonly")]
    public bool? ReadOnly { get; set; }

    /// <summary>
    ///     Gets or sets the URL of the current image.
    /// </summary>
    /// <value>
    ///     The default is the stored value, used as a URL.
    /// </value>
    [HtmlAttributeName("src")]
    public string? Source { get; set; }

    /// <summary>
    ///     Gets or sets the URL that a picked file is posted to.
    /// </summary>
    /// <remarks>
    ///     Required unless the control is disabled or read-only.
    /// </remarks>
    [HtmlAttributeName("upload-url")]
    public string? UploadUrl { get; set; }

    /// <summary>
    ///     Gets or sets the stored value.
    /// </summary>
    /// <remarks>
    ///     Used when the control isn't bound with <c>asp-for</c>.
    /// </remarks>
    [HtmlAttributeName("value")]
    public string? Value { get; set; }

    /// <inheritdoc />
    /// <exception cref="InvalidOperationException">
    ///     <see cref="UploadUrl" /> is empty and the control isn't disabled.
    /// </exception>
    protected override Task<FieldLayout> RenderInput(
        TagHelperContext context,
        TagHelperOutput output,
        IDictionary<string, object?>? htmlAttributes
    )
    {
        var effectiveLayout = Layout ?? ImageUploadLayout.Dropzone;
        var effectiveDisabled = Disabled ?? false;
        var effectiveReadOnly = !effectiveDisabled && (ReadOnly ?? false);
        var effectiveMaxFileSize = MaxFileSize ?? DefaultMaxFileSize;
        var accept = string.IsNullOrWhiteSpace(Accept) ? DefaultAccept : Accept;
        if (string.IsNullOrEmpty(UploadUrl) && !effectiveDisabled && !effectiveReadOnly)
        {
            throw new InvalidOperationException(
                "An image upload needs an upload-url unless it is disabled or read-only."
            );
        }

        var value = For?.Model?.ToString() ?? Value;
        var hasValue = !string.IsNullOrEmpty(value);
        var source = string.IsNullOrEmpty(Source) ? value : Source;
        var state = hasValue ? "filled" : "empty";
        var acceptText = ImageUploadRenderer.DescribeTypes(accept);

        output.Attributes.RemoveAll("name");
        output.TagName = "ui-sa-image-upload";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("data-slot", "image-upload");
        output.Attributes.SetAttribute("layout", effectiveLayout.GetDataAttributeText());
        output.Attributes.SetAttribute("data-layout", effectiveLayout.GetDataAttributeText());
        output.Attributes.SetAttribute("data-state", state);
        output.Attributes.SetAttribute("role", "group");
        output.Attributes.SetAttribute("upload-url", UploadUrl ?? string.Empty);
        output.Attributes.SetAttribute(
            "max-file-size",
            effectiveMaxFileSize.ToString(CultureInfo.InvariantCulture)
        );
        output.Attributes.SetAttribute("accept", accept);
        output.Attributes.SetAttribute("accept-text", acceptText);
        if (hasValue)
        {
            output.Attributes.SetAttribute("default-value", value!);
            output.Attributes.SetAttribute("file-name", ImageUploadRenderer.FileName(value!));
        }

        if (effectiveDisabled)
        {
            output.Attributes.SetAttribute("disabled", string.Empty);
            output.Attributes.SetAttribute("data-disabled", string.Empty);
        }

        if (effectiveReadOnly)
        {
            output.Attributes.SetAttribute("read-only", string.Empty);
            output.Attributes.SetAttribute("data-readonly", string.Empty);
        }

        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-image-upload", ClassNames?.Control, output.GetUserSuppliedClass())
        );

        ApplyFieldAttributes(context, output.Attributes, FieldLayout.Stacked);
        if (WillRenderFieldLabel())
        {
            LabelId = $"sa-{GetUniqueId(context)}-label";
            if (!output.Attributes.ContainsName("aria-labelledby"))
            {
                output.Attributes.SetAttribute("aria-labelledby", LabelId);
            }
        }

        var hidden = new TagBuilder("input") { TagRenderMode = TagRenderMode.SelfClosing };
        hidden.Attributes.Add("type", "hidden");
        hidden.Attributes.Add("data-slot", "image-upload-value");
        if (ResolveName() is { } name)
        {
            hidden.Attributes.Add("name", name);
        }

        hidden.Attributes.Add("value", value ?? string.Empty);
        if (FormName != null)
        {
            hidden.Attributes.Add("form", FormName);
        }

        if (effectiveDisabled)
        {
            hidden.Attributes.Add("disabled", "disabled");
        }

        output.Content.AppendHtml(hidden);

        var parts = new ImageUploadRenderer.Parts(
            _iconOptions,
            state,
            effectiveDisabled,
            effectiveReadOnly,
            ClassNames?.Image
        );
        IHtmlContentBuilder bodyTarget;
        TagBuilder? fileInput = null;
        if (effectiveReadOnly)
        {
            bodyTarget = output.Content;
        }
        else
        {
            fileInput = new TagBuilder("ui-file-input");
            fileInput.Attributes.Add("accept", accept);
            if (effectiveMaxFileSize > 0)
            {
                fileInput.Attributes.Add(
                    "max-size",
                    effectiveMaxFileSize.ToString(CultureInfo.InvariantCulture)
                );
            }

            if (effectiveDisabled)
            {
                fileInput.Attributes.Add("disabled", string.Empty);
            }

            var dropzone = new TagBuilder("ui-file-input-dropzone");
            fileInput.InnerHtml.AppendHtml(dropzone);
            bodyTarget = dropzone.InnerHtml;
        }

        switch (effectiveLayout)
        {
            case ImageUploadLayout.Compact:
                ImageUploadRenderer.RenderCompact(parts, bodyTarget, source);
                break;
            case ImageUploadLayout.Attachment:
                ImageUploadRenderer.RenderAttachment(parts, bodyTarget, source, value);
                break;
            case ImageUploadLayout.Cell:
                ImageUploadRenderer.RenderCell(parts, bodyTarget, source);
                break;
            default:
                ImageUploadRenderer.RenderDropzone(parts, bodyTarget, source);
                break;
        }

        // Nothing can be uploaded to a read-only control, so it has no hint or error
        if (effectiveLayout == ImageUploadLayout.Cell && !effectiveReadOnly)
        {
            var error = new TagBuilder("span");
            error.Attributes.Add("data-slot", "image-upload-note");
            error.Attributes.Add("class", JoinCssClasses("sa-cell-error", ClassNames?.Note));
            error.Attributes.Add("role", "alert");
            error.Attributes.Add("hidden", "hidden");
            bodyTarget.AppendHtml(error);
        }
        else if (!effectiveReadOnly)
        {
            var note = new TagBuilder("p");
            note.Attributes.Add("data-slot", "image-upload-note");
            note.Attributes.Add("class", JoinCssClasses("sa-image-upload-note", ClassNames?.Note));
            note.Attributes.Add("aria-live", "polite");
            note.Attributes.Add(
                "data-hint",
                $"{acceptText}, up to {ImageUploadRenderer.FormatSize(effectiveMaxFileSize)}."
            );
            note.InnerHtml.Append(
                $"{acceptText}, up to {ImageUploadRenderer.FormatSize(effectiveMaxFileSize)}."
            );
            if (effectiveLayout == ImageUploadLayout.Attachment && hasValue)
            {
                note.Attributes.Add("hidden", "hidden");
            }

            bodyTarget.AppendHtml(note);
        }

        if (fileInput is not null)
        {
            output.Content.AppendHtml(fileInput);
        }

        if (!effectiveDisabled && effectiveLayout != ImageUploadLayout.Cell)
        {
            output.PostElement.AppendHtml(
                ImageRendering.RenderLightboxTemplateOnce(_iconOptions, ViewContext.HttpContext)
            );
        }

        ModuleScript.AppendOnce(output, ViewContext, "image-upload.js");

        return Task.FromResult(FieldLayout.Stacked);
    }
}
