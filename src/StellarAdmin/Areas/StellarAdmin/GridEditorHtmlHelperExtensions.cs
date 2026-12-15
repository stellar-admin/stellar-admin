using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using StellarAdmin.Resources.Options;

namespace StellarAdmin.Areas.StellarAdmin;

internal static class GridEditorHtmlHelperExtensions
{
    public static Task<IHtmlContent> GridEditorAsync(
        this IHtmlHelper html,
        FormFieldOptions field,
        object model
    )
    {
        ArgumentNullException.ThrowIfNull(html);
        ArgumentNullException.ThrowIfNull(field);
        ArgumentNullException.ThrowIfNull(model);

        return FieldEditorRenderer.GuardAsync(
            html,
            field,
            () => GridEditorRenderer.RenderAsync(html, field, model)
        );
    }
}
