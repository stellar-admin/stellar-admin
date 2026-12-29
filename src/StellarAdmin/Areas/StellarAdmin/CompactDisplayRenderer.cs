using System.Collections;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.DependencyInjection;
using StellarAdmin.Resources;
using StellarAdmin.Resources.Displays;
using StellarAdmin.Resources.Options;

namespace StellarAdmin.Areas.StellarAdmin;

// Resolves and renders a field's compact display value for page summaries and cards: empty text, a compact display
// template, or the formatted fallback text.
internal static class CompactDisplayRenderer
{
    private const string DefaultEmptyText = "—";

    public static async Task<CompactDisplayValue> RenderAsync(
        ViewContext viewContext,
        FormDisplayFieldOptions field,
        object? value,
        object? displayData = null,
        FieldDisplay? defaultDisplay = null
    )
    {
        var services = viewContext.HttpContext.RequestServices;
        var metadataProvider = services.GetRequiredService<IModelMetadataProvider>();
        var metadata = GetMetadata(field, metadataProvider);

        // A [UIHint] template wins over the default display, as in a table cell or on the view page
        var display =
            field.Display
            ?? defaultDisplay
            ?? (
                field.UsesBuiltInRendering || metadata.TemplateHint is not null
                    ? null
                    : FieldDisplayDefaults.Resolve(metadata)
            );
        var templateName = display?.TemplateName ?? metadata.TemplateHint;

        if (IsEmpty(value) && !(display?.RendersEmptyValue == true && templateName is not null))
        {
            var empty = field.EmptyText ?? metadata.NullDisplayText ?? DefaultEmptyText;

            return new(null, empty, true);
        }

        if (templateName is not null)
        {
            var rendered = await RenderTemplateAsync(
                viewContext,
                templateName,
                new ModelExplorer(metadataProvider, metadata, value),
                display,
                displayData,
                FieldLabels.Get(field, metadata)
            );

            return new(rendered, null, false);
        }

        var text =
            (
                value is null
                    ? null
                    : services.GetRequiredService<ResourceReferences>().FormatTitle(value)
            ) ?? FieldValueFormatter.Format(value, metadata);

        return new(null, text, false);
    }

    // The metadata of the field's property, as the grid resolves it property by property, or of a computed value's type
    public static ModelMetadata GetMetadata(
        FormDisplayFieldOptions field,
        IModelMetadataProvider metadataProvider
    )
    {
        if (field.PropertyPath.Count == 0)
        {
            return metadataProvider.GetMetadataForType(field.FieldExpression.ReturnType);
        }

        var containerType = field.FieldExpression.Parameters[0].Type;
        ModelMetadata? metadata = null;
        foreach (var property in field.PropertyPath)
        {
            metadata = metadataProvider.GetMetadataForProperty(containerType, property.Name);
            containerType = metadata.ModelType;
        }

        return metadata!;
    }

    public static bool IsEmpty(object? value) =>
        value switch
        {
            null => true,
            string text => string.IsNullOrWhiteSpace(text),
            IEnumerable items => !items.Cast<object?>().Any(),
            _ => false,
        };

    // The template reads its display, prepared data and label from the view context's data, as a grid cell's does
    public static async Task<string> RenderTemplateAsync(
        ViewContext viewContext,
        string templateName,
        ModelExplorer explorer,
        FieldDisplay? display,
        object? displayData,
        string label
    )
    {
        var viewName =
            templateName.StartsWith('/') || templateName.StartsWith("~/", StringComparison.Ordinal)
                ? templateName
                : $"{TemplateFinder.CompactDisplayFolder}/{templateName}";
        var result = TemplateFinder.Find(viewContext, viewName);
        if (!result.Success)
        {
            throw new InvalidOperationException(
                $"The display template '{viewName}' was not found. The following locations were "
                    + $"searched: {string.Join(", ", result.SearchedLocations)}."
            );
        }

        var contextData = viewContext.ViewData;
        var originalDisplay = contextData[ViewDataKeys.FieldDisplay];
        var originalDisplayData = contextData[ViewDataKeys.FieldDisplayData];
        var originalLabel = contextData[ViewDataKeys.FieldLabel];
        contextData[ViewDataKeys.FieldDisplay] = display;
        contextData[ViewDataKeys.FieldDisplayData] = displayData;
        contextData[ViewDataKeys.FieldLabel] = label;
        try
        {
            var viewData = new ViewDataDictionary<object?>(contextData, explorer.Model)
            {
                ModelExplorer = explorer,
            };

            return await TemplateFinder.RenderViewAsync(viewContext, result.View, viewData);
        }
        finally
        {
            contextData[ViewDataKeys.FieldDisplay] = originalDisplay;
            contextData[ViewDataKeys.FieldDisplayData] = originalDisplayData;
            contextData[ViewDataKeys.FieldLabel] = originalLabel;
        }
    }
}

// Either rendered template HTML or unencoded plain/empty text
internal sealed record CompactDisplayValue(string? Html, string? Text, bool IsEmpty);
