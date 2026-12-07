using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace StellarAdmin.UI;

internal sealed class EmptyCollectionValueProviderFactory : IValueProviderFactory
{
    public async Task CreateValueProviderAsync(ValueProviderFactoryContext context)
    {
        var request = context.ActionContext.HttpContext.Request;
        if (!request.HasFormContentType)
        {
            return;
        }

        var form = await request.ReadFormAsync(context.ActionContext.HttpContext.RequestAborted);
        var names = form.Where(pair =>
                pair.Key.StartsWith(
                    EmptyCollectionModelBinderProvider.MarkerPrefix,
                    StringComparison.Ordinal
                )
                && pair.Value == "true"
            )
            .Select(pair => pair.Key[EmptyCollectionModelBinderProvider.MarkerPrefix.Length..])
            .ToArray();
        if (names.Length > 0)
        {
            context.ValueProviders.Add(new EmptyCollectionPresenceValueProvider(names));
        }
    }
}

internal sealed class EmptyCollectionPresenceValueProvider(string[] names)
    : BindingSourceValueProvider(BindingSource.Form)
{
    private readonly PrefixContainer _prefixes = new(names);

    public override bool ContainsPrefix(string prefix) => _prefixes.ContainsPrefix(prefix);

    public override ValueProviderResult GetValue(string key) => ValueProviderResult.None;
}
