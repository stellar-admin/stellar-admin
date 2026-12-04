using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.DependencyInjection;

namespace StellarAdmin.UI;

// Emits a <script type="module"> for a component's JS entry under _content/StellarAdmin.UI/js/.
// Deduplicated per HTTP request via HttpContext.Items so repeated components (e.g. tooltips in a
// table) emit one tag, while htmx partial responses still emit once and rely on the browser's ES
// module map to skip re-executing modules already loaded on the page.
internal static class ModuleScript
{
    private const string ContentPath = "_content/StellarAdmin.UI/js/";
    private static readonly object EmittedKey = new();

    public static TagBuilder Create(ViewContext viewContext, string module)
    {
        var request = viewContext.HttpContext.Request;
        var label = ContentPath + module;
        var assets = viewContext
            .HttpContext.GetEndpoint()
            ?.Metadata.GetMetadata<ResourceAssetCollection>();

        string src;
        if (assets?[label] is { } fingerprinted)
        {
            src = $"{request.PathBase}/{fingerprinted}";
        }
        else
        {
            var plainPath = $"{request.PathBase}/{label}";
            var versionProvider =
                viewContext.HttpContext.RequestServices?.GetService<IFileVersionProvider>();
            src = versionProvider?.AddFileVersionToPath(request.PathBase, plainPath) ?? plainPath;
        }

        var script = new TagBuilder("script");
        script.Attributes.Add("type", "module");
        script.Attributes.Add("src", src);

        return script;
    }

    public static void AppendOnce(TagHelperOutput output, ViewContext? viewContext, string module)
    {
        if (viewContext is null)
        {
            return;
        }

        var items = viewContext.HttpContext.Items;
        if (items[EmittedKey] is not HashSet<string> emitted)
        {
            emitted = new HashSet<string>(StringComparer.Ordinal);
            items[EmittedKey] = emitted;
        }

        if (emitted.Add(module))
        {
            output.PostContent.AppendHtml(Create(viewContext, module));
        }
    }
}
