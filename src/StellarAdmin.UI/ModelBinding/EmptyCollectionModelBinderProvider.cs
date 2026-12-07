using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Binders;

namespace StellarAdmin.UI;

// Multi-value editors (checkbox groups, multi-selects, multi-toggle groups, multi-lookups, and
// list/dictionary editors) submit no form keys when empty, so MVC cannot distinguish a cleared
// collection from a field that was not submitted. Those editors render a hidden presence marker
// (__sa_collection.<Name>=true); when the marker posts without values (neither <Name> nor indexed
// <Name>[...] keys), this binder binds an empty collection/dictionary and records the empty
// submission in ModelState.
internal sealed class EmptyCollectionModelBinderProvider : IModelBinderProvider
{
    internal const string MarkerPrefix = "__sa_collection.";

    public IModelBinder? GetBinder(ModelBinderProviderContext context)
    {
        if (
            context.BindingInfo.BindingSource is { } source
            && !source.CanAcceptDataFrom(BindingSource.Form)
        )
        {
            return null;
        }

        if (
            CollectionEditorValue.DictionaryTypes(context.Metadata.ModelType)
            is var (keyType, valueType)
        )
        {
            var dictionaryBinder = new DictionaryModelBinderProvider().GetBinder(context);
            return dictionaryBinder == null
                ? null
                : new EmptyCollectionModelBinder(
                    dictionaryBinder,
                    () =>
                        Activator.CreateInstance(
                            typeof(Dictionary<,>).MakeGenericType(keyType, valueType)
                        )!
                );
        }

        var elementType = ChoiceGroupValue.ElementType(context.Metadata.ModelType);
        if (
            elementType == null
            || !ChoiceGroupValue.IsSupported(elementType)
            || Nullable.GetUnderlyingType(elementType) != null
        )
        {
            return null;
        }

        // Preserve MVC's collection binding for submissions containing selected values.
        var isArray = context.Metadata.ModelType.IsArray;
        var binder = isArray
            ? new ArrayModelBinderProvider().GetBinder(context)
            : new CollectionModelBinderProvider().GetBinder(context);
        return binder == null
            ? null
            : new EmptyCollectionModelBinder(
                binder,
                () =>
                    isArray
                        ? Array.CreateInstance(elementType, 0)
                        : Activator.CreateInstance(typeof(List<>).MakeGenericType(elementType))!
            );
    }

    private sealed class EmptyCollectionModelBinder(IModelBinder inner, Func<object> createEmpty)
        : IModelBinder
    {
        public async Task BindModelAsync(ModelBindingContext bindingContext)
        {
            var request = bindingContext.HttpContext.Request;
            if (
                request.HasFormContentType
                && bindingContext.ValueProvider.GetValue(bindingContext.ModelName)
                    == ValueProviderResult.None
            )
            {
                var form = await request.ReadFormAsync(bindingContext.HttpContext.RequestAborted);
                // Cleared multi-value and collection editors submit no values; the marker
                // distinguishes an empty field from a field that was not submitted.
                var indexed = bindingContext.ModelName + "[";
                if (
                    form[MarkerPrefix + bindingContext.ModelName] == "true"
                    && !form.ContainsKey(bindingContext.ModelName)
                    && !form.Keys.Any(key => key.StartsWith(indexed, StringComparison.Ordinal))
                )
                {
                    // Record the empty submission so rendering does not restore previous values.
                    bindingContext.ModelState.SetModelValue(
                        bindingContext.ModelName,
                        Array.Empty<string>(),
                        string.Empty
                    );
                    bindingContext.Result = ModelBindingResult.Success(createEmpty());
                    return;
                }
            }

            await inner.BindModelAsync(bindingContext);
        }
    }
}
