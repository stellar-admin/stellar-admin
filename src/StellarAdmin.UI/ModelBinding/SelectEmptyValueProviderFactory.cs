using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace StellarAdmin.UI;

// A cleared single-value ui-select omits its name from the form post. The select renders a hidden
// marker for its name, and this provider offers an empty value when the marker posts without a
// value so model binding clears nullable properties and validates required ones instead of keeping
// prior values.
internal sealed class SelectEmptyValueProviderFactory : IValueProviderFactory
{
    internal const string MarkerPrefix = "__sa_select.";

    public async Task CreateValueProviderAsync(ValueProviderFactoryContext context)
    {
        var request = context.ActionContext.HttpContext.Request;
        if (!request.HasFormContentType)
        {
            return;
        }

        var form = await request.ReadFormAsync(context.ActionContext.HttpContext.RequestAborted);
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (key, marker) in form)
        {
            if (!key.StartsWith(MarkerPrefix, StringComparison.Ordinal) || marker != "true")
            {
                continue;
            }

            var name = key[MarkerPrefix.Length..];
            if (name.Length > 0 && !form.ContainsKey(name))
            {
                names.Add(name);
            }
        }

        if (names.Count > 0)
        {
            context.ValueProviders.Add(new SelectEmptyValueProvider(names));
        }
    }
}

internal sealed class SelectEmptyValueProvider(HashSet<string> names)
    : BindingSourceValueProvider(BindingSource.Form)
{
    private readonly PrefixContainer _prefixes = new(names);

    public override bool ContainsPrefix(string prefix) => _prefixes.ContainsPrefix(prefix);

    public override ValueProviderResult GetValue(string key) =>
        names.Contains(key) ? new ValueProviderResult(string.Empty) : ValueProviderResult.None;
}
