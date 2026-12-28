using System.Collections;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using StellarAdmin.Resources.Displays;

namespace StellarAdmin.Areas.StellarAdmin;

// The texts of a badge display's badges: one for the value, for each item of a collection, or for each entry of a
// dictionary as "key: value"
internal static class BadgeDisplayItems
{
    public static List<string> GetTexts(FieldDisplayView<BadgeDisplay> view, object? model)
    {
        var metadata = view.ViewData.ModelMetadata;
        if (model is not IEnumerable values || model is string)
        {
            return [Text(view, model, metadata)];
        }

        var itemMetadata = metadata.ElementMetadata ?? metadata;
        if (
            model is IDictionary dictionary
            && view.Display.Text is null
            && itemMetadata.Properties["Key"] is { } keyMetadata
            && itemMetadata.Properties["Value"] is { } valueMetadata
        )
        {
            var items = new List<string>(dictionary.Count);
            foreach (DictionaryEntry entry in dictionary)
            {
                items.Add(
                    $"{view.FormatValue(entry.Key, keyMetadata)}: {view.FormatValue(entry.Value, valueMetadata)}"
                );
            }

            return items;
        }

        var texts = new List<string>();
        foreach (var item in values)
        {
            texts.Add(Text(view, item, itemMetadata));
        }

        return texts;
    }

    private static string Text(
        FieldDisplayView<BadgeDisplay> view,
        object? item,
        ModelMetadata metadata
    ) =>
        view.Display.Text is { } text && item is not null
            ? text(item) ?? ""
            : view.FormatValue(item, metadata);
}
