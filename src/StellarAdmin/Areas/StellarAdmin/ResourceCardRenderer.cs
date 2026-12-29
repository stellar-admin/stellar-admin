using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.DependencyInjection;
using StellarAdmin.Resources.Displays;
using StellarAdmin.Resources.Options;

namespace StellarAdmin.Areas.StellarAdmin;

// Renders a card's badge, stats and fields with the compact display template a table cell would use, as the page
// summary does. Each value comes with its text, which the card shows in full on hover where the value is cut off
internal static partial class ResourceCardRenderer
{
    public static string GetLabel(ViewContext viewContext, FormDisplayFieldOptions field) =>
        FieldLabels.Get(
            field,
            CompactDisplayRenderer.GetMetadata(
                field,
                viewContext.HttpContext.RequestServices.GetRequiredService<IModelMetadataProvider>()
            )
        );

    public static async Task<ResourceCardValue> RenderAsync(
        ViewContext viewContext,
        FormDisplayFieldOptions field,
        object item,
        FieldDisplay? defaultDisplay = null
    )
    {
        var result = await CompactDisplayRenderer.RenderAsync(
            viewContext,
            field,
            field.GetValue(item),
            defaultDisplay: defaultDisplay
        );

        if (result.Html is not null)
        {
            return new(new HtmlString(result.Html), GetText(result.Html), false);
        }

        return new(
            new HtmlString(WebUtility.HtmlEncode(result.Text!)),
            result.Text!,
            result.IsEmpty
        );
    }

    // The text a reader sees in the rendered value, on one line
    private static string GetText(string html)
    {
        var text = WebUtility.HtmlDecode(Tags().Replace(html, " "));

        return Whitespace().Replace(text, " ").Trim();
    }

    [GeneratedRegex("<[^>]*>")]
    private static partial Regex Tags();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}

// A card's value as it renders, and as text
internal sealed record ResourceCardValue(IHtmlContent Html, string Text, bool IsEmpty);
