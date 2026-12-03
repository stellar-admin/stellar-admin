using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Primitives;

namespace StellarAdmin.UI;

// ui-sdk's slider posts a range as one "start/end" value. The slider renders a marker for its name,
// and this provider offers that name's value split into one value per thumb, so a collection binds.
internal sealed class SliderRangeValueProviderFactory : IValueProviderFactory
{
    internal const string MarkerPrefix = "__sa_slider_range.";

    public async Task CreateValueProviderAsync(ValueProviderFactoryContext context)
    {
        var request = context.ActionContext.HttpContext.Request;
        if (!request.HasFormContentType)
        {
            return;
        }

        var form = await request.ReadFormAsync(context.ActionContext.HttpContext.RequestAborted);
        var values = new Dictionary<string, StringValues>(StringComparer.OrdinalIgnoreCase);
        foreach (var (key, marker) in form)
        {
            if (
                !key.StartsWith(MarkerPrefix, StringComparison.Ordinal)
                || marker != "true"
                || form[key[MarkerPrefix.Length..]] is not { Count: 1 } posted
            )
            {
                continue;
            }

            values[key[MarkerPrefix.Length..]] = new StringValues(
                posted.ToString().Split('/', StringSplitOptions.TrimEntries)
            );
        }

        if (values.Count > 0)
        {
            // Ahead of the form's own provider, which would offer the joined value
            context.ValueProviders.Insert(0, new SliderRangeValueProvider(values));
        }
    }
}

internal sealed class SliderRangeValueProvider(Dictionary<string, StringValues> values)
    : BindingSourceValueProvider(BindingSource.Form)
{
    private readonly PrefixContainer _prefixes = new(values.Keys);

    public override bool ContainsPrefix(string prefix) => _prefixes.ContainsPrefix(prefix);

    public override ValueProviderResult GetValue(string key) =>
        values.TryGetValue(key, out var value)
            ? new ValueProviderResult(value)
            : ValueProviderResult.None;
}
