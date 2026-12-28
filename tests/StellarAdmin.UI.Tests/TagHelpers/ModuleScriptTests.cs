using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.DependencyInjection;
using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers;

public class ModuleScriptTests
{
    [Test]
    public async Task AppendOnce_WhenCalledTwiceInSameHttpContext_EmitsScriptOnlyOnce()
    {
        // Arrange
        using var context = new RenderingContext();
        var first = new TooltipTagHelper { ViewContext = context.ViewContext };
        var second = new TooltipTagHelper { ViewContext = context.ViewContext };

        // Act
        using var firstHtml = await TagHelperRenderer.RenderAsync(first);
        using var secondHtml = await TagHelperRenderer.RenderAsync(second);

        // Assert
        var firstScript = firstHtml.QuerySelector("ui-tooltip > script");
        await Assert.That(firstScript?.GetAttribute("type")).IsEqualTo("module");
        await Assert
            .That(firstScript?.GetAttribute("src"))
            .IsEqualTo("/_content/StellarAdmin.UI/js/tooltip.js");
        await Assert.That(secondHtml.QuerySelector("ui-tooltip > script")).IsNull();
    }

    [Test]
    public async Task AppendOnce_InFreshHttpContext_EmitsScriptAgain()
    {
        // Arrange
        using var firstContext = new RenderingContext();
        using var secondContext = new RenderingContext();
        var first = new TooltipTagHelper { ViewContext = firstContext.ViewContext };
        var second = new TooltipTagHelper { ViewContext = secondContext.ViewContext };

        // Act
        using var firstHtml = await TagHelperRenderer.RenderAsync(first);
        using var secondHtml = await TagHelperRenderer.RenderAsync(second);

        // Assert
        await Assert.That(firstHtml.QuerySelector("ui-tooltip > script")).IsNotNull();
        await Assert.That(secondHtml.QuerySelector("ui-tooltip > script")).IsNotNull();
    }

    [Test]
    public async Task AppendOnce_WithoutStaticAssetCollection_UsesFileVersionProviderFallback()
    {
        // Arrange
        using var context = new RenderingContext();
        context.ViewContext.HttpContext.Request.PathBase = "/app";
        var services = new ServiceCollection();
        services.AddSingleton<IFileVersionProvider>(new StubFileVersionProvider("v123"));
        context.ViewContext.HttpContext.RequestServices = services.BuildServiceProvider();
        var sut = new DialogTagHelper { ViewContext = context.ViewContext };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        await Assert
            .That(html.QuerySelector("ui-dialog > script")?.GetAttribute("src"))
            .IsEqualTo("/app/_content/StellarAdmin.UI/js/dialog.js?v=v123");
    }

    [Test]
    public async Task AppendOnce_WithStaticAssetCollection_PrefersFingerprintedAssetUrl()
    {
        // Arrange
        using var context = new RenderingContext();
        context.ViewContext.HttpContext.Request.PathBase = "/app";
        const string label = "_content/StellarAdmin.UI/js/popover.js";
        var assets = new ResourceAssetCollection([
            new ResourceAsset(
                "_content/StellarAdmin.UI/js/popover.hash42.js",
                [new ResourceAssetProperty("label", label)]
            ),
        ]);
        context.ViewContext.HttpContext.SetEndpoint(
            new Endpoint(null, new EndpointMetadataCollection(new object[] { assets }), "Page")
        );
        var sut = new PopoverTagHelper { ViewContext = context.ViewContext };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        await Assert
            .That(html.QuerySelector("ui-popover > script")?.GetAttribute("src"))
            .IsEqualTo("/app/_content/StellarAdmin.UI/js/popover.hash42.js");
    }

    [Test]
    public async Task TableTagHelper_WithoutSelectionOrRowDetails_DoesNotEmitModuleScript()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new TableTagHelper { ViewContext = context.ViewContext };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        await Assert.That(html.QuerySelector("script")).IsNull();
    }

    [Test]
    public async Task TableTagHelper_WithSelection_EmitsTableModuleScript()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new TableTagHelper { ViewContext = context.ViewContext, Selection = true };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        await Assert
            .That(html.QuerySelector("ui-sa-table > script")?.GetAttribute("src"))
            .IsEqualTo("/_content/StellarAdmin.UI/js/table.js");
    }

    [Test]
    public async Task AppendOnce_OnFullPageLoad_EmitsDeduplicatedModulePreloadLinksForTransitiveChunks()
    {
        // Arrange
        using var context = new RenderingContext();
        var tooltip = new TooltipTagHelper { ViewContext = context.ViewContext };
        var dialog = new DialogTagHelper { ViewContext = context.ViewContext };
        var tooltipChunks = ModuleScript.GetPreloadChunks("tooltip.js");
        var dialogChunks = ModuleScript.GetPreloadChunks("dialog.js");
        var expectedUniqueChunks = tooltipChunks.Union(dialogChunks).ToArray();

        // Act
        using var tooltipHtml = await TagHelperRenderer.RenderAsync(tooltip);
        using var dialogHtml = await TagHelperRenderer.RenderAsync(dialog);

        // Assert
        var tooltipLinks = tooltipHtml
            .QuerySelectorAll("ui-tooltip > link[rel='modulepreload']")
            .Select(el => el.GetAttribute("href"))
            .ToArray();
        var dialogLinks = dialogHtml
            .QuerySelectorAll("ui-dialog > link[rel='modulepreload']")
            .Select(el => el.GetAttribute("href"))
            .ToArray();
        var allLinks = tooltipLinks.Concat(dialogLinks).ToArray();

        await Assert.That(tooltipChunks.Count).IsGreaterThan(0);
        await Assert.That(tooltipLinks.Length).IsEqualTo(tooltipChunks.Count);
        await Assert.That(allLinks.Length).IsEqualTo(expectedUniqueChunks.Length);
        await Assert.That(allLinks.Distinct().Count()).IsEqualTo(allLinks.Length);
        await Assert.That(dialogLinks.Length).IsLessThan(dialogChunks.Count);
    }

    [Test]
    public async Task AppendOnce_OnHtmxRequest_SkipsModulePreloadLinks()
    {
        // Arrange
        using var context = new RenderingContext();
        context.ViewContext.HttpContext.Request.Headers["HX-Request"] = "true";
        var sut = new TooltipTagHelper { ViewContext = context.ViewContext };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        await Assert
            .That(html.QuerySelector("ui-tooltip > script")?.GetAttribute("src"))
            .IsEqualTo("/_content/StellarAdmin.UI/js/tooltip.js");
        await Assert.That(html.QuerySelectorAll("link[rel='modulepreload']").Length).IsEqualTo(0);
    }

    private sealed class StubFileVersionProvider(string version) : IFileVersionProvider
    {
        public string AddFileVersionToPath(PathString requestPathBase, string path) =>
            $"{path}?v={version}";
    }
}
