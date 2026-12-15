using System.ComponentModel;
using System.Globalization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Primitives;
using StellarAdmin.Areas.StellarAdmin.ViewModels;
using StellarAdmin.Areas.StellarAdmin.ViewModels.Internal;
using StellarAdmin.Resources;
using StellarAdmin.Resources.Editors;
using StellarAdmin.Resources.Options;

namespace StellarAdmin.Areas.StellarAdmin.Controllers;

internal sealed partial class ResourceController<TResource>
{
    [HttpGet]
    public async Task<IActionResult> LookupSelect(
        [FromQuery] ResourceLookupQuery query,
        CancellationToken cancellationToken
    )
    {
        if (
            !ModelState.IsValid
            || query.Skip < 0
            || await FindLookupSelectFieldAsync(query)
                is not
                ({ } formOptions, { } options, { } editor, { } items)
        )
        {
            return NotFound();
        }

        var term = string.IsNullOrWhiteSpace(query.Term) ? null : query.Term.Trim();
        var labels = new LookupLabelContext(
            GetFieldLabel(options),
            editor.MinimumSearchLength,
            term
        );

        if ((term?.Length ?? 0) < editor.MinimumSearchLength)
        {
            Response.Headers["X-Lookup-State"] = "too-short";
            return PartialView(
                "_LookupSelectResults",
                new LookupSelectResultsViewModel(
                    editor,
                    [],
                    [],
                    term,
                    true,
                    false,
                    query.Skip == 0,
                    labels,
                    null
                )
            );
        }

        var model = await CreateLookupModelAsync(formOptions, options);
        if (
            FieldDependencies.GetWaitingText(
                options,
                model,
                HttpContext.RequestServices,
                MetadataProvider
            )
            is not null
        )
        {
            return NotFound();
        }

        var valueType = GetValueType(formOptions, options);
        var multiple = valueType is not null && GetElementType(valueType) is not null;
        var pinSelected = multiple && term is null && query.Selected.Length > 0;
        var selectedSet = pinSelected
            ? new HashSet<string>(query.Selected, StringComparer.Ordinal)
            : null;

        IReadOnlyList<ChoiceItem> pinnedItems = [];
        if (
            pinSelected
            && query.Skip == 0
            && TryConvertSelected(valueType, query.Selected, out var selectedValues)
        )
        {
            pinnedItems = await items.FindAsync(
                HttpContext.RequestServices,
                new FieldEditorContext(options.FieldName, model, selectedValues),
                cancellationToken
            );
        }

        var currentSkip = query.Skip;
        var pageItems = new List<ChoiceItem>();
        var hasMore = false;
        for (var attempt = 0; attempt < 5; attempt++)
        {
            var results = await items.SearchAsync(
                HttpContext.RequestServices,
                new LookupQuery(term, currentSkip, editor.PageSize) { Model = model },
                cancellationToken
            );
            currentSkip += results.Items.Count;
            hasMore = results.HasMore;

            foreach (var item in results.Items)
            {
                if (selectedSet is null || !selectedSet.Contains(item.Value))
                {
                    pageItems.Add(item);
                }
            }

            if (pageItems.Count > 0 || !hasMore)
            {
                break;
            }
        }

        var isFirstPage = query.Skip == 0;
        var isEmpty = isFirstPage && pinnedItems.Count == 0 && pageItems.Count == 0;
        Response.Headers["X-Lookup-State"] = isEmpty ? "empty" : "items";

        if (hasMore)
        {
            Response.Headers["X-Lookup-Next-Url"] = WithParentValues(
                Url.Action(
                    nameof(LookupSelect),
                    new
                    {
                        id = RouteData.Values["id"],
                        form = query.Form,
                        field = query.Field,
                        term,
                        skip = currentSkip,
                        @for = query.For,
                        level = query.Level > 0 ? query.Level : (int?)null,
                    }
                )!
            );
        }

        var createUrl = isEmpty
            ? await GetLookupSelectCreateUrlAsync(options, editor, items, query)
            : null;

        return PartialView(
            "_LookupSelectResults",
            new LookupSelectResultsViewModel(
                editor,
                pinnedItems,
                pageItems,
                term,
                false,
                isEmpty,
                isFirstPage,
                labels,
                createUrl
            )
        );
    }

    [HttpGet]
    public async Task<IActionResult> LookupSelectItem(
        [FromQuery] ResourceLookupQuery query,
        [FromQuery] string? value,
        CancellationToken cancellationToken
    )
    {
        if (
            !ModelState.IsValid
            || string.IsNullOrEmpty(value)
            || await FindLookupSelectFieldAsync(query)
                is not
                ({ } formOptions, { } options, { } editor, { } items)
        )
        {
            return NotFound();
        }

        var valueType = GetValueType(formOptions, options);
        var keyType = valueType is null ? null : GetElementType(valueType) ?? valueType;
        if (!TryConvertKey(keyType, value, out var current))
        {
            return NotFound();
        }

        var item = (
            await items.FindAsync(
                HttpContext.RequestServices,
                new FieldEditorContext(
                    options.FieldName,
                    CreateFormModel(formOptions, RouteData.Values["id"] as string),
                    current
                ),
                cancellationToken
            )
        ).FirstOrDefault();

        var formattedValue = Convert.ToString(current, CultureInfo.CurrentCulture) ?? value;
        var resolved = item ?? new ChoiceItem(formattedValue, value);

        return PartialView(
            "_LookupSelectItem",
            new LookupSelectItemViewModel(editor, resolved, editor.ShowMedia)
        );
    }

    // The collection's elements, such as int for List<int>; a nullable element converts to its underlying type
    private static Type? GetElementType(Type collectionType)
    {
        if (collectionType == typeof(string))
        {
            return null;
        }

        var element = collectionType.IsArray
            ? collectionType.GetElementType()
            : collectionType
                .GetInterfaces()
                .Append(collectionType)
                .FirstOrDefault(type =>
                    type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IEnumerable<>)
                )
                ?.GetGenericArguments()[0];

        return element is null ? null : Nullable.GetUnderlyingType(element) ?? element;
    }

    // Selected values are posted as the form posts them, in the current culture, and converted to an array of the
    // element type of the field's value for the lookup's items
    private static bool TryConvertSelected(
        Type? valueType,
        IReadOnlyList<string> keys,
        out Array values
    )
    {
        values = Array.Empty<object>();
        if (valueType is null || GetElementType(valueType) is not { } type)
        {
            return false;
        }

        var converter = TypeDescriptor.GetConverter(type);
        var converted = Array.CreateInstance(type, keys.Count);
        try
        {
            for (var index = 0; index < keys.Count; index++)
            {
                converted.SetValue(
                    converter.ConvertFromString(null, CultureInfo.CurrentCulture, keys[index]),
                    index
                );
            }
        }
        catch (Exception exception)
            when (exception is ArgumentException or FormatException or NotSupportedException)
        {
            return false;
        }

        values = converted;
        return true;
    }

    // A lookup's form model, with the values of the fields its items depend on, which the lookup's requests send
    private async Task<object> CreateLookupModelAsync(
        ResourceFormOptions formOptions,
        FormFieldOptions options
    )
    {
        var model = CreateFormModel(formOptions, RouteData.Values["id"] as string);
        await BindParentsAsync(model, formOptions, [options]);

        return model;
    }

    // The lookup field and its items; a field whose resource can't be referred to has none, and was reported
    private async Task<(
        ResourceFormOptions,
        FormFieldOptions,
        LookupSelectEditor,
        LookupItems
    )?> FindLookupSelectFieldAsync(ResourceLookupQuery query)
    {
        var formOptions = await FindAuthorizedFormAsync(query.Form);

        return
            formOptions?.Fields.FirstOrDefault(options => options.FieldName == query.Field)
                is { IsNeverEditable: false, Editor: LookupSelectEditor editor } options
            && editor.ResolveItems(HttpContext.RequestServices) is { } items
            ? (formOptions, options, editor, items)
            : null;
    }

    private async Task<string?> GetLookupSelectCreateUrlAsync(
        FormFieldOptions options,
        LookupSelectEditor editor,
        LookupItems items,
        ResourceLookupQuery query
    )
    {
        if (
            !editor.CreateEnabled
            || editor.CreatePlacement == LookupSelectCreatePlacement.Trigger
            || string.IsNullOrEmpty(query.For)
        )
        {
            return null;
        }

        var controller = await LookupCreateResource.FindControllerAsync(
            HttpContext.RequestServices,
            nameof(LookupSelectEditor),
            options.FieldName,
            items,
            editor.CreateResourceType,
            editor.CreateSource
        );

        return controller is null
            ? null
            : Url.Action(
                nameof(CreateSheet),
                controller,
                new
                {
                    id = (string?)null,
                    @for = query.For,
                    level = query.Level + 1,
                }
            );
    }

    private string GetFieldLabel(FormFieldOptions options) =>
        FieldLabels.Get(options, HttpContext.RequestServices, MetadataProvider);

    // The type of the value a lookup field's editor edits: the binder's value, or else the property's
    private Type? GetValueType(ResourceFormOptions formOptions, FormFieldOptions options) =>
        options.Binder is null
            ? options.PropertyPath[^1].PropertyType
            : options.Binder.ValueType
                ?? options
                    .GetValue(
                        CreateFormModel(formOptions, RouteData.Values["id"] as string),
                        HttpContext.RequestServices
                    )
                    ?.GetType();

    // A lookup URL with the values of the fields the lookup's items depend on, from the current request
    private string WithParentValues(string url) =>
        QueryHelpers.AddQueryString(
            url,
            Request
                .Query.Where(entry =>
                    entry.Key.StartsWith(DependencyPrefix + ".", StringComparison.OrdinalIgnoreCase)
                )
                .SelectMany(entry =>
                    entry.Value.Select(value => KeyValuePair.Create(entry.Key, value))
                )
        );
}
