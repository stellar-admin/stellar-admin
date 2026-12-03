using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Razor.TagHelpers;
using StellarAdmin.UI.Icons;

namespace StellarAdmin.UI;

internal static class CarouselPartRendering
{
    public static void RenderFor(TagHelperOutput output, string? @for)
    {
        if (!string.IsNullOrWhiteSpace(@for))
        {
            output.Attributes.SetAttribute("for", @for);
        }
    }

    // A button for a part left empty, with the part's aria-label moved onto it
    public static TagBuilder CreateButton(
        TagHelperOutput output,
        string cssClass,
        string? defaultLabel
    )
    {
        var button = new TagBuilder("button");
        button.Attributes["type"] = "button";
        button.AddCssClass(cssClass);

        var label = output.Attributes["aria-label"]?.Value?.ToString();
        if (label is not null)
        {
            output.Attributes.RemoveAll("aria-label");
        }

        label ??= defaultLabel;
        if (label is not null)
        {
            button.Attributes["aria-label"] = label;
        }

        return button;
    }

    public static async Task RenderStepAsync(
        TagHelperOutput output,
        CarouselContext? carouselContext,
        IconOptions iconOptions,
        SemanticIconRole iconRole,
        string defaultLabel,
        ButtonVariant variant,
        ButtonSize size
    )
    {
        CarouselContext.RenderOrientation(carouselContext, output);

        var content = await output.GetChildContentAsync();
        if (!content.IsEmptyOrWhiteSpace)
        {
            output.Content.SetHtmlContent(content);
            return;
        }

        var button = CreateButton(
            output,
            ButtonRenderingHelper.GetCssClasses(variant, size),
            defaultLabel
        );
        button.Attributes["data-slot"] = "button";
        button.InnerHtml.AppendHtml(iconOptions.RenderIcon(iconRole, ("class", "size-4")));

        output.Content.SetHtmlContent(button);
    }
}
