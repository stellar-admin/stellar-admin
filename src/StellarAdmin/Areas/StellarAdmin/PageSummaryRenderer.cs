using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using StellarAdmin.Areas.StellarAdmin.ViewModels.Internal;

namespace StellarAdmin.Areas.StellarAdmin;

// Renders a field of a page's record summary with the compact display template its index column would use, from the
// value read when the page loaded the record. An empty value shows the field's empty text, as on the view page.
internal static class PageSummaryRenderer
{
    public static async Task<IHtmlContent> RenderFieldAsync(
        ViewContext viewContext,
        PageSummaryFieldViewModel item
    )
    {
        var result = await CompactDisplayRenderer.RenderAsync(
            viewContext,
            item.Field,
            item.Value,
            item.DisplayData
        );

        var element = new TagBuilder("span");
        element.Attributes["data-slot"] = "page-summary-field";
        element.AddCssClass("sa-page-summary-field");

        if (result.IsEmpty)
        {
            element.Attributes["data-empty"] = "true";
            element.InnerHtml.Append(result.Text!);
        }
        else if (result.Html is not null)
        {
            element.InnerHtml.AppendHtml(result.Html);
        }
        else
        {
            element.InnerHtml.Append(result.Text!);
        }

        return element;
    }
}
