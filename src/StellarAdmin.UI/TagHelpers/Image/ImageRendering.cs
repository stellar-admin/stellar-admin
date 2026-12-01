using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Razor.TagHelpers;
using StellarAdmin.UI.Icons;

namespace StellarAdmin.UI;

internal sealed record ImageAppearance(
    ImageVariant Variant,
    ImageSize Size,
    ImageAspectRatio AspectRatio,
    ImageFit Fit,
    ImageInteraction Interaction
);

internal static class ImageRendering
{
    private const string LightboxRenderedKey = "StellarAdmin.UI.ImageLightbox";

    public static ImageAppearance Thumbnail(ImageSize size) =>
        new(
            ImageVariant.Thumbnail,
            size,
            ImageAspectRatio.Square,
            ImageFit.Cover,
            ImageInteraction.None
        );

    // The image box: an <img> when there is a source, and the placeholder and error fallbacks,
    // which the stylesheet shows for the empty and error states. A lightbox image is a button.
    public static TagBuilder RenderImage(
        IconOptions iconOptions,
        string? source,
        string? alt,
        ImageAppearance appearance
    )
    {
        var hasSource = !string.IsNullOrEmpty(source);
        var isButton = hasSource && appearance.Interaction == ImageInteraction.Lightbox;

        var image = new TagBuilder(isButton ? "button" : "span");
        image.Attributes.Add("data-slot", "image");
        image.Attributes.Add("data-variant", appearance.Variant.GetDataAttributeText());
        image.Attributes.Add("data-size", appearance.Size.GetDataAttributeText());
        image.Attributes.Add("data-aspect-ratio", appearance.AspectRatio.GetDataAttributeText());
        image.Attributes.Add("data-fit", appearance.Fit.GetDataAttributeText());
        image.Attributes.Add("data-state", hasSource ? "loading" : "empty");
        if (hasSource && appearance.Interaction != ImageInteraction.None)
        {
            image.Attributes.Add("data-interaction", appearance.Interaction.GetDataAttributeText());
        }

        image.Attributes.Add("class", "sa-image");

        if (isButton)
        {
            image.Attributes.Add("type", "button");
            image.Attributes.Add("aria-haspopup", "dialog");
            image.Attributes.Add("aria-label", string.IsNullOrEmpty(alt) ? "View image" : alt);
        }
        else if (!hasSource)
        {
            image.Attributes.Add("role", "img");
            image.Attributes.Add("aria-label", "No image");
        }

        if (hasSource)
        {
            var img = new TagBuilder("img") { TagRenderMode = TagRenderMode.SelfClosing };
            img.Attributes.Add("src", source);
            img.Attributes.Add("alt", isButton ? string.Empty : alt ?? string.Empty);
            img.Attributes.Add("decoding", "async");
            image.InnerHtml.AppendHtml(img);
        }

        var isFigure = appearance.Variant == ImageVariant.Figure;
        image.InnerHtml.AppendHtml(
            RenderFallback(
                iconOptions,
                "image-placeholder",
                SemanticIconRole.Image,
                isFigure ? "No image" : null
            )
        );
        image.InnerHtml.AppendHtml(
            RenderFallback(
                iconOptions,
                "image-error",
                SemanticIconRole.ImageError,
                isFigure ? "Couldn't load the image" : null
            )
        );

        return image;
    }

    // The lightbox dialog the script opens, as a template it clones once. It is written with the
    // first image of a response that can open it, so pages and partial responses both carry it.
    public static IHtmlContent? RenderLightboxTemplateOnce(
        IconOptions iconOptions,
        HttpContext? httpContext
    )
    {
        if (httpContext is not null)
        {
            if (httpContext.Items.ContainsKey(LightboxRenderedKey))
            {
                return null;
            }

            httpContext.Items[LightboxRenderedKey] = true;
        }

        var close = new TagHelperOutput(
            "button",
            [
                new TagHelperAttribute("type", "button"),
                new TagHelperAttribute("aria-label", "Close"),
                new TagHelperAttribute("class", "sa-image-lightbox-close"),
            ],
            (_, _) => Task.FromResult<TagHelperContent>(new DefaultTagHelperContent())
        );
        ButtonRenderingHelper.RenderAttributes(
            close,
            ButtonVariant.Secondary,
            ButtonSize.IconSmall
        );
        close.Content.AppendHtml(
            iconOptions.RenderIcon(SemanticIconRole.Close, ("aria-hidden", "true"))
        );

        var img = new TagBuilder("img") { TagRenderMode = TagRenderMode.SelfClosing };
        img.Attributes.Add("data-slot", "image-lightbox-image");
        img.Attributes.Add("alt", string.Empty);

        var closePart = new TagBuilder("ui-dialog-close");
        closePart.InnerHtml.AppendHtml(close);

        var content = new TagBuilder("ui-dialog-content");
        content.Attributes.Add("class", "sa-dialog-content sa-image-lightbox");
        content.Attributes.Add("aria-label", "Image");
        content.Attributes.Add("hidden", string.Empty);
        content.InnerHtml.AppendHtml(img);
        content.InnerHtml.AppendHtml(closePart);

        var backdrop = new TagBuilder("ui-dialog-backdrop");
        backdrop.Attributes.Add("class", "sa-dialog-overlay");
        backdrop.Attributes.Add("hidden", string.Empty);

        var dialog = new TagBuilder("ui-dialog");
        dialog.Attributes.Add("id", "sa-image-lightbox");
        dialog.Attributes.Add("close-on-outside-press", "true");
        dialog.InnerHtml.AppendHtml(backdrop);
        dialog.InnerHtml.AppendHtml(content);

        var template = new TagBuilder("template");
        template.Attributes.Add("data-slot", "image-lightbox-template");
        template.InnerHtml.AppendHtml(dialog);

        return template;
    }

    private static TagBuilder RenderFallback(
        IconOptions iconOptions,
        string slot,
        SemanticIconRole role,
        string? text
    )
    {
        var fallback = new TagBuilder("span");
        fallback.Attributes.Add("data-slot", slot);
        fallback.Attributes.Add("class", "sa-image-fallback");
        fallback.InnerHtml.AppendHtml(iconOptions.RenderIcon(role, ("aria-hidden", "true")));
        if (text is not null)
        {
            var label = new TagBuilder("span");
            label.InnerHtml.Append(text);
            fallback.InnerHtml.AppendHtml(label);
        }

        return fallback;
    }
}
