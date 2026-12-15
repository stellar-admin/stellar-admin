using System.Globalization;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Razor.TagHelpers;
using StellarAdmin.UI.Icons;

namespace StellarAdmin.UI;

internal static class ImageUploadRenderer
{
    internal static void RenderDropzone(Parts parts, IHtmlContentBuilder content, string? source)
    {
        // Read-only shows the image, or the empty image, alone
        if (parts.ReadOnly)
        {
            var image = parts.Media(null);
            image.InnerHtml.AppendHtml(
                parts.Image(
                    source,
                    new ImageAppearance(
                        ImageVariant.Figure,
                        ImageSize.Medium,
                        ImageAspectRatio.Original,
                        ImageFit.Cover,
                        ImageInteraction.None
                    )
                )
            );
            content.AppendHtml(image);
            return;
        }

        content.AppendHtml(parts.Drop(row: false));

        var media = parts.Media("filled uploading removed");
        media.InnerHtml.AppendHtml(
            parts.Image(
                source,
                new ImageAppearance(
                    ImageVariant.Figure,
                    ImageSize.Medium,
                    ImageAspectRatio.Original,
                    ImageFit.Cover,
                    ImageInteraction.None
                )
            )
        );
        media.InnerHtml.AppendHtml(parts.Progress(bar: true));

        var overlay = new TagBuilder("div");
        overlay.Attributes.Add("class", "sa-image-upload-overlay");
        overlay.InnerHtml.AppendHtml(
            parts.Button(
                "pick",
                "filled",
                ButtonVariant.Secondary,
                ButtonSize.Small,
                "Replace",
                SemanticIconRole.Upload
            )
        );
        overlay.InnerHtml.AppendHtml(
            parts.Button(
                "remove",
                "filled",
                ButtonVariant.Secondary,
                ButtonSize.IconSmall,
                null,
                SemanticIconRole.Remove,
                "Remove image"
            )
        );
        overlay.InnerHtml.AppendHtml(
            parts.Button(
                "cancel",
                "uploading",
                ButtonVariant.Secondary,
                ButtonSize.Small,
                "Cancel",
                SemanticIconRole.Close
            )
        );
        media.InnerHtml.AppendHtml(overlay);
        content.AppendHtml(media);
    }

    internal static void RenderCompact(Parts parts, IHtmlContentBuilder content, string? source)
    {
        var media = parts.Media(null);
        media.InnerHtml.AppendHtml(parts.Image(source, ImageRendering.Thumbnail(ImageSize.Large)));
        media.InnerHtml.AppendHtml(parts.Progress(bar: false));
        content.AppendHtml(media);
        if (parts.ReadOnly)
        {
            return;
        }

        var actions = new TagBuilder("div");
        actions.Attributes.Add("class", "sa-image-upload-actions");
        actions.InnerHtml.AppendHtml(
            parts.Button(
                "pick",
                "empty removed",
                ButtonVariant.Outline,
                ButtonSize.Small,
                "Upload",
                SemanticIconRole.Upload
            )
        );
        actions.InnerHtml.AppendHtml(
            parts.Button(
                "pick",
                "filled",
                ButtonVariant.Outline,
                ButtonSize.Small,
                "Replace",
                SemanticIconRole.Upload
            )
        );
        actions.InnerHtml.AppendHtml(
            parts.Button("remove", "filled", ButtonVariant.Ghost, ButtonSize.Small, "Remove", null)
        );
        actions.InnerHtml.AppendHtml(
            parts.Button(
                "cancel",
                "uploading",
                ButtonVariant.Outline,
                ButtonSize.Small,
                "Cancel",
                null
            )
        );
        content.AppendHtml(actions);
    }

    internal static void RenderAttachment(
        Parts parts,
        IHtmlContentBuilder content,
        string? source,
        string? value
    )
    {
        if (!parts.ReadOnly)
        {
            content.AppendHtml(parts.Drop(row: true));
        }

        var attachment = new TagBuilder("div");
        attachment.Attributes.Add("data-slot", "attachment");
        attachment.Attributes.Add("data-state", "done");
        attachment.Attributes.Add("data-size", "default");
        attachment.Attributes.Add("data-orientation", "horizontal");
        attachment.Attributes.Add("class", "sa-attachment");
        if (!parts.ReadOnly)
        {
            parts.ShowWhen(attachment, "filled uploading removed");
        }

        var media = new TagBuilder("div");
        media.Attributes.Add("data-slot", "attachment-media");
        media.Attributes.Add("data-variant", "image");
        media.Attributes.Add("class", "sa-attachment-media");
        media.InnerHtml.AppendHtml(parts.Image(source, ImageRendering.Thumbnail(ImageSize.Medium)));
        media.InnerHtml.AppendHtml(parts.Progress(bar: false));
        attachment.InnerHtml.AppendHtml(media);

        var title = new TagBuilder("span");
        title.Attributes.Add("data-slot", "attachment-title");
        title.Attributes.Add("class", "sa-attachment-title");
        title.InnerHtml.Append(string.IsNullOrEmpty(value) ? string.Empty : FileName(value));

        var description = new TagBuilder("span");
        description.Attributes.Add("data-slot", "attachment-description");
        description.Attributes.Add("class", "sa-attachment-description");
        description.Attributes.Add("hidden", "hidden");

        var attachmentContent = new TagBuilder("div");
        attachmentContent.Attributes.Add("data-slot", "attachment-content");
        attachmentContent.Attributes.Add("class", "sa-attachment-content");
        attachmentContent.InnerHtml.AppendHtml(title);
        attachmentContent.InnerHtml.AppendHtml(description);
        attachment.InnerHtml.AppendHtml(attachmentContent);
        if (parts.ReadOnly)
        {
            content.AppendHtml(attachment);
            return;
        }

        var actions = new TagBuilder("div");
        actions.Attributes.Add("data-slot", "attachment-actions");
        actions.Attributes.Add("class", "sa-attachment-actions");
        actions.InnerHtml.AppendHtml(
            parts.Button(
                "pick",
                "filled",
                ButtonVariant.Ghost,
                ButtonSize.IconExtraSmall,
                null,
                SemanticIconRole.Upload,
                "Replace image"
            )
        );
        actions.InnerHtml.AppendHtml(
            parts.Button(
                "remove",
                "filled",
                ButtonVariant.Ghost,
                ButtonSize.IconExtraSmall,
                null,
                SemanticIconRole.Remove,
                "Remove image"
            )
        );
        actions.InnerHtml.AppendHtml(
            parts.Button(
                "cancel",
                "uploading",
                ButtonVariant.Ghost,
                ButtonSize.IconExtraSmall,
                null,
                SemanticIconRole.Close,
                "Cancel upload"
            )
        );
        actions.InnerHtml.AppendHtml(
            parts.Button(
                "undo",
                "removed",
                ButtonVariant.Ghost,
                ButtonSize.ExtraSmall,
                "Undo",
                null
            )
        );
        attachment.InnerHtml.AppendHtml(actions);
        content.AppendHtml(attachment);
    }

    internal static void RenderCell(Parts parts, IHtmlContentBuilder content, string? source)
    {
        if (parts.ReadOnly)
        {
            content.AppendHtml(parts.Image(source, ImageRendering.Thumbnail(ImageSize.Small)));
            return;
        }

        var triggerWrapper = new TagBuilder("ui-file-input-trigger");
        var trigger = new TagBuilder("button");
        trigger.Attributes.Add("type", "button");
        trigger.Attributes.Add("class", "sa-image-upload-trigger");
        trigger.Attributes.Add(
            "aria-label",
            string.IsNullOrEmpty(source) ? "Upload image" : "Replace image"
        );
        if (parts.Disabled)
        {
            trigger.Attributes.Add("disabled", "disabled");
        }

        trigger.InnerHtml.AppendHtml(
            parts.Image(source, ImageRendering.Thumbnail(ImageSize.Small))
        );
        var hover = new TagBuilder("span");
        hover.Attributes.Add("class", "sa-image-upload-trigger-icon");
        hover.InnerHtml.AppendHtml(
            parts.IconOptions.RenderIcon(SemanticIconRole.Upload, ("aria-hidden", "true"))
        );
        trigger.InnerHtml.AppendHtml(hover);
        trigger.InnerHtml.AppendHtml(parts.Progress(bar: false));
        triggerWrapper.InnerHtml.AppendHtml(trigger);
        content.AppendHtml(triggerWrapper);

        var clear = parts.Button(
            "remove",
            "filled",
            ButtonVariant.Secondary,
            ButtonSize.IconExtraSmall,
            null,
            SemanticIconRole.Close,
            "Remove image",
            "sa-image-upload-clear"
        );
        content.AppendHtml(clear);
    }

    // "PNG, JPEG, WebP, GIF or AVIF" for the hint and the type error.
    internal static string DescribeTypes(string accept)
    {
        var names = accept
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(type =>
                type.ToLowerInvariant() switch
                {
                    "image/jpeg" or "image/jpg" => "JPEG",
                    "image/png" => "PNG",
                    "image/webp" => "WebP",
                    "image/gif" => "GIF",
                    "image/avif" => "AVIF",
                    "image/svg+xml" => "SVG",
                    "image/*" => "any image",
                    var other => other[(other.IndexOf('/') + 1)..].ToUpperInvariant(),
                }
            )
            .Distinct()
            .ToList();

        return names.Count switch
        {
            0 => "Images",
            1 => names[0],
            _ => $"{string.Join(", ", names[..^1])} or {names[^1]}",
        };
    }

    internal static string FileName(string value)
    {
        var path = value.Split('?', '#')[0].TrimEnd('/', '\\');
        var start = path.LastIndexOfAny(['/', '\\']) + 1;

        return path[start..];
    }

    internal static string FormatSize(long bytes) =>
        bytes >= 1024 * 1024
            ? $"{Math.Round(bytes / 1024d / 1024d, 1).ToString(CultureInfo.InvariantCulture)} MB"
            : $"{Math.Max(1, Math.Round(bytes / 1024d)).ToString(CultureInfo.InvariantCulture)} KB";

    // Builds the layouts' parts. Each part that only belongs to some states names them in
    // data-when; the script shows and hides the parts as the state changes.
    internal sealed class Parts(
        IconOptions iconOptions,
        string state,
        bool disabled,
        bool readOnly,
        string? imageClass
    )
    {
        public bool Disabled { get; } = disabled;

        public IconOptions IconOptions { get; } = iconOptions;

        public bool ReadOnly { get; } = readOnly;

        public IHtmlContent Button(
            string action,
            string when,
            ButtonVariant variant,
            ButtonSize size,
            string? text,
            SemanticIconRole? icon,
            string? ariaLabel = null,
            string? extraClass = null
        )
        {
            var wrapperTag = action switch
            {
                "pick" => "ui-file-input-trigger",
                "remove" => "ui-sa-image-upload-remove",
                "cancel" => "ui-sa-image-upload-cancel",
                "undo" => "ui-sa-image-upload-undo",
                _ => throw new ArgumentOutOfRangeException(nameof(action), action, null),
            };
            var button = new TagHelperOutput(
                "button",
                [new TagHelperAttribute("type", "button")],
                (_, _) => Task.FromResult<TagHelperContent>(new DefaultTagHelperContent())
            );
            ButtonRenderingHelper.RenderAttributes(button, variant, size);
            if (extraClass is not null)
            {
                button.Attributes.SetAttribute(
                    "class",
                    StellarAdminTagHelperBase.JoinCssClasses(
                        button.Attributes["class"]?.Value?.ToString(),
                        extraClass
                    )
                );
            }

            button.Attributes.SetAttribute("data-when", when);
            if (!when.Split(' ').Contains(state))
            {
                button.Attributes.SetAttribute("hidden", "hidden");
            }

            if (ariaLabel != null)
            {
                button.Attributes.SetAttribute("aria-label", ariaLabel);
            }

            if (Disabled)
            {
                button.Attributes.SetAttribute("disabled", "disabled");
            }

            if (icon is { } role)
            {
                var iconOutput = IconOptions.RenderIcon(role, ("aria-hidden", "true"));
                if (text != null)
                {
                    iconOutput.Attributes.SetAttribute("data-icon", "inline-start");
                }

                button.Content.AppendHtml(iconOutput);
            }

            if (text != null)
            {
                button.Content.Append(text);
            }

            var wrapper = new TagBuilder(wrapperTag);
            wrapper.InnerHtml.AppendHtml(button);
            return wrapper;
        }

        public TagBuilder Drop(bool row)
        {
            var wrapper = new TagBuilder("ui-file-input-trigger");
            var drop = new TagBuilder("button");
            drop.Attributes.Add("type", "button");
            if (Disabled)
            {
                drop.Attributes.Add("disabled", "disabled");
            }

            if (row)
            {
                drop.Attributes.Add("data-size", "row");
            }

            drop.Attributes.Add("class", "sa-image-upload-drop");
            ShowWhen(drop, "empty");

            var icon = new TagBuilder("span");
            icon.Attributes.Add("class", "sa-image-upload-drop-icon");
            icon.InnerHtml.AppendHtml(
                IconOptions.RenderIcon(SemanticIconRole.Upload, ("aria-hidden", "true"))
            );
            drop.InnerHtml.AppendHtml(icon);

            var strong = new TagBuilder("strong");
            strong.InnerHtml.Append("Click to upload");
            var text = new TagBuilder("span");
            text.InnerHtml.AppendHtml(strong);
            text.InnerHtml.Append(" or drag and drop");
            drop.InnerHtml.AppendHtml(text);

            wrapper.InnerHtml.AppendHtml(drop);
            return wrapper;
        }

        public TagBuilder Image(string? source, ImageAppearance appearance)
        {
            var image = ImageRendering.RenderImage(IconOptions, source, null, appearance);
            if (imageClass is not null)
            {
                image.Attributes["class"] = StellarAdminTagHelperBase.JoinCssClasses(
                    image.Attributes["class"],
                    imageClass
                );
            }

            return image;
        }

        public TagBuilder Media(string? when)
        {
            var media = new TagBuilder("div");
            media.Attributes.Add("data-slot", "image-upload-media");
            media.Attributes.Add("class", "sa-image-upload-media");
            if (when != null)
            {
                ShowWhen(media, when);
            }

            return media;
        }

        public IHtmlContent Progress(bool bar)
        {
            var progress = new TagBuilder("span");
            progress.Attributes.Add("data-slot", "image-upload-progress");
            progress.Attributes.Add("class", "sa-image-upload-progress");
            ShowWhen(progress, "uploading");

            var spinner = IconOptions.RenderIcon(SemanticIconRole.Loading, ("aria-hidden", "true"));
            spinner.Attributes.SetAttribute("class", "sa-spinner");
            spinner.Attributes.SetAttribute("role", "status");
            spinner.Attributes.SetAttribute("aria-label", "Uploading");
            spinner.Attributes.RemoveAll("aria-hidden");
            progress.InnerHtml.AppendHtml(spinner);

            if (bar)
            {
                var track = new TagBuilder("span");
                track.Attributes.Add("class", "sa-image-upload-bar");
                var fill = new TagBuilder("span");
                fill.Attributes.Add("data-slot", "image-upload-bar");
                track.InnerHtml.AppendHtml(fill);
                progress.InnerHtml.AppendHtml(track);
            }

            return progress;
        }

        public void ShowWhen(TagBuilder element, string when)
        {
            element.Attributes.Add("data-when", when);
            if (!when.Split(' ').Contains(state))
            {
                element.Attributes.Add("hidden", "hidden");
            }
        }
    }
}
