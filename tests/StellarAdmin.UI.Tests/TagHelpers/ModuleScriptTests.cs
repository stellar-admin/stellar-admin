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

    private sealed class StubFileVersionProvider(string version) : IFileVersionProvider
    {
        public string AddFileVersionToPath(PathString requestPathBase, string path) =>
            $"{path}?v={version}";
    }
}
