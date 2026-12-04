using AngleSharp.Html.Dom;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Toaster;

public class ToasterTagHelperTests
{
    [Test]
    public async Task ProcessAsync_WhenAttributesAreNotSet_RendersDefaults()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateSut(context);

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var region = html.QuerySelector("ui-toast-region");
        await Assert.That(region?.GetAttribute("data-duration")).IsEqualTo("5000");
        await Assert.That(region?.GetAttribute("max-visible")).IsEqualTo("3");
        await Assert.That(region?.GetAttribute("side")).IsEqualTo("bottom");
        await Assert.That(region?.GetAttribute("align")).IsEqualTo("end");
        await Assert.That(region?.QuerySelector("script[type=\"application/json\"]")).IsNull();
        await Assert
            .That(region?.QuerySelector("script[type=\"module\"]")?.GetAttribute("src"))
            .IsEqualTo("/_content/StellarAdmin.UI/js/toast.js");
    }

    [Test]
    public async Task ProcessAsync_WhenAttributesAreSet_RendersThem()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateSut(context);
        sut.Duration = TimeSpan.FromSeconds(8);
        sut.Limit = 5;
        sut.Position = ToasterPosition.TopCenter;

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var region = html.QuerySelector("ui-toast-region");
        await Assert.That(region?.GetAttribute("data-duration")).IsEqualTo("8000");
        await Assert.That(region?.GetAttribute("max-visible")).IsEqualTo("5");
        await Assert.That(region?.GetAttribute("side")).IsEqualTo("top");
        await Assert.That(region?.GetAttribute("align")).IsEqualTo("center");
    }

    [Test]
    public async Task ProcessAsync_WhenClassIsSet_AppliesItToRegion()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateSut(context);

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var region = html.QuerySelector("ui-toast-region");
        await Assert.That(region?.ClassList.Contains("sa-toast-viewport")).IsTrue();
        await Assert.That(region?.ClassList.Contains("existing-class")).IsTrue();
    }

    [Test]
    public async Task ProcessAsync_Always_RendersTemplateWithIconForEachType()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateSut(context);

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var template = html.QuerySelector("ui-toast-region > template") as IHtmlTemplateElement;
        var toast = template?.Content.QuerySelector("ui-toast");
        var icons = toast
            ?.QuerySelectorAll("[data-slot=toast-icon] [data-show]")
            .Select(icon => icon.GetAttribute("data-show") ?? "");
        await Assert.That(toast?.QuerySelector("ui-toast-title")).IsNotNull();
        await Assert.That(toast?.QuerySelector("ui-toast-description")).IsNotNull();
        await Assert.That(toast?.QuerySelector("ui-toast-close > button")).IsNotNull();
        await Assert.That(toast?.QuerySelector("ui-toast-action > a")).IsNotNull();
        await Assert
            .That(icons)
            .IsEquivalentTo(new[] { "success", "info", "warning", "error", "loading" });
    }

    [Test]
    public async Task ProcessAsync_WhenDurationIsNegative_ThrowsInvalidOperationException()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateSut(context);
        sut.Duration = TimeSpan.FromSeconds(-1);

        // Act
        Func<Task> act = async () =>
        {
            using var html = await TagHelperRenderer.RenderAsync(sut);
        };

        // Assert
        await Assert.That(act).Throws<InvalidOperationException>();
    }

    [Test]
    public async Task ProcessAsync_WhenLimitIsLessThanOne_ThrowsInvalidOperationException()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateSut(context);
        sut.Limit = 0;

        // Act
        Func<Task> act = async () =>
        {
            using var html = await TagHelperRenderer.RenderAsync(sut);
        };

        // Assert
        await Assert.That(act).Throws<InvalidOperationException>();
    }

    private static ToasterTagHelper CreateSut(RenderingContext context)
    {
        context.ViewContext.TempData = new TempDataDictionary(
            context.ViewContext.HttpContext,
            new EmptyTempDataProvider()
        );

        return new ToasterTagHelper(context.Icons) { ViewContext = context.ViewContext };
    }

    private sealed class EmptyTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) =>
            new Dictionary<string, object>();

        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }
}
