using System.Collections.Frozen;
using System.Text.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.DependencyInjection;

namespace StellarAdmin.UI;

// Emits a <script type="module"> for a component's JS entry under _content/StellarAdmin.UI/js/
// plus deduplicated <link rel="modulepreload"> hints for its transitive chunks on full-page loads.
// Deduplicated per HTTP request via HttpContext.Items so repeated components (e.g. tooltips in a
// table) and shared chunks emit once, while htmx partial responses emit only the entry script and
// rely on the browser's ES module map to skip re-executing modules already loaded on the page.
internal static class ModuleScript
{
    private const string ContentPath = "_content/StellarAdmin.UI/js/";
    private const string ManifestResourceName = "StellarAdmin.UI.module-manifest.json";
    private static readonly object EmittedKey = new();
    private static readonly FrozenDictionary<string, string[]> Manifest = LoadManifest();

    public static TagBuilder Create(ViewContext viewContext, string module)
    {
        var script = new TagBuilder("script");
        script.Attributes.Add("type", "module");
        script.Attributes.Add("src", ResolveAssetUrl(viewContext, module));

        return script;
    }

    public static TagBuilder CreatePreload(ViewContext viewContext, string chunk)
    {
        var link = new TagBuilder("link") { TagRenderMode = TagRenderMode.SelfClosing };
        link.Attributes.Add("rel", "modulepreload");
        link.Attributes.Add("href", ResolveAssetUrl(viewContext, chunk));

        return link;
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

        if (!emitted.Add(module))
        {
            return;
        }

        output.PostContent.AppendHtml(Create(viewContext, module));

        if (
            !IsHtmxRequest(viewContext.HttpContext.Request)
            && Manifest.TryGetValue(module, out var chunks)
        )
        {
            foreach (var chunk in chunks)
            {
                if (emitted.Add(chunk))
                {
                    output.PostContent.AppendHtml(CreatePreload(viewContext, chunk));
                }
            }
        }
    }

    internal static IReadOnlyList<string> GetPreloadChunks(string module) =>
        Manifest.TryGetValue(module, out var chunks) ? chunks : [];

    private static bool IsHtmxRequest(HttpRequest request) =>
        request.Headers.ContainsKey("HX-Request");

    private static string ResolveAssetUrl(ViewContext viewContext, string relativePath)
    {
        var request = viewContext.HttpContext.Request;
        var label = ContentPath + relativePath;
        var assets = viewContext
            .HttpContext.GetEndpoint()
            ?.Metadata.GetMetadata<ResourceAssetCollection>();

        if (assets?[label] is { } fingerprinted)
        {
            return $"{request.PathBase}/{fingerprinted}";
        }

        var plainPath = $"{request.PathBase}/{label}";
        var versionProvider =
            viewContext.HttpContext.RequestServices?.GetService<IFileVersionProvider>();

        return versionProvider?.AddFileVersionToPath(request.PathBase, plainPath) ?? plainPath;
    }

    private static FrozenDictionary<string, string[]> LoadManifest()
    {
        using var stream = typeof(ModuleScript).Assembly.GetManifestResourceStream(
            ManifestResourceName
        );
        if (stream is null)
        {
            return FrozenDictionary<string, string[]>.Empty;
        }

        var raw = JsonSerializer.Deserialize<Dictionary<string, string[]>>(stream);
        return raw is null
            ? FrozenDictionary<string, string[]>.Empty
            : raw.ToFrozenDictionary(StringComparer.Ordinal);
    }
}
