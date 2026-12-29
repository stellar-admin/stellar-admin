using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ViewEngines;

namespace StellarAdmin.UI;

internal sealed class DataGridColumn
{
    public string? Title { get; init; }

    public string? HeaderHtml { get; init; }

    public string? CssClass { get; init; }

    public DataGridColumnAlign Align { get; init; }

    public DataGridColumnFreeze Freeze { get; init; }

    public DataGridColumnGroup? Group { get; init; }

    public bool Sortable { get; init; }

    public string? SortField { get; init; }

    public bool HasEditTemplate { get; init; }

    public bool HasItemTemplate { get; init; }

    public bool HasChildContent { get; init; }

    public string? FieldName { get; init; }

    public Type? FieldForParameterType { get; init; }

    public PropertyInfo[]? FieldPropertyChain { get; init; }

    public Func<object, object?>? ComputedValue { get; init; }

    public ModelMetadata? FieldMetadata { get; init; }

    public IView? DisplayTemplate { get; init; }

    public bool TemplateRendersEmpty { get; init; }

    public string? EmptyText { get; init; }

    public string? Format { get; init; }

    public bool HasFieldSource => FieldName is not null || ComputedValue is not null;

    public bool CanSkipChildContentOnNonEditingRow =>
        !HasItemTemplate && !HasChildContent && HasFieldSource;

    public bool CanRenderWithoutRowPass =>
        CanSkipChildContentOnNonEditingRow && !HasEditTemplate && DisplayTemplate is null;

    public object? GetValue(object? item)
    {
        if (item is null)
        {
            return null;
        }

        if (ComputedValue is not null)
        {
            return ComputedValue(item);
        }

        return FieldForParameterType is null
            ? DataGridFieldGetters.GetValue(item, FieldName!)
            : DataGridFieldGetters.GetValue(
                item,
                FieldForParameterType,
                FieldName!,
                FieldPropertyChain!
            );
    }

    public string FormatPlainValue(object? value)
    {
        if (IsEmpty(value))
        {
            return HtmlEncoder.Default.Encode(EmptyText ?? FieldMetadata?.NullDisplayText ?? "");
        }

        var format = Format ?? FieldMetadata?.DisplayFormatString;
        return HtmlEncoder.Default.Encode(
            format is not null ? string.Format(format, value) : value.ToString() ?? ""
        );
    }

    public static bool IsEmpty([NotNullWhen(false)] object? value)
    {
        return value switch
        {
            null => true,
            string text => string.IsNullOrWhiteSpace(text),
            IEnumerable items => !items.Cast<object?>().Any(),
            _ => false,
        };
    }
}
