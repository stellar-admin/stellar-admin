using System.Globalization;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Slider;

public partial class SliderTagHelperTests
{
    [Test]
    public async Task ProcessAsync_TemplateModelExpression_NamesHostFromPrefix()
    {
        // Arrange
        using var context = new RenderingContext();
        context.ViewContext.ViewData.TemplateInfo.HtmlFieldPrefix = "Booking.Passengers";
        var sut = new SliderTagHelper(context.Generator)
        {
            ViewContext = context.ViewContext,
            For = new ModelExpression("", context.Metadata.GetModelExplorerForType(typeof(int), 4)),
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var host = html.QuerySelector("ui-slider");
        await Assert.That(host?.GetAttribute("name")).IsEqualTo("Booking.Passengers");
        await Assert.That(host?.GetAttribute("default-value")).IsEqualTo("4");
    }

    [Test]
    [Arguments(0, "1")]
    [Arguments(12, "9")]
    public async Task ProcessAsync_BoundValueOutsideBounds_ClampsDefaultValue(
        int model,
        string expected
    )
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new SliderTagHelper(context.Generator)
        {
            ViewContext = context.ViewContext,
            For = new ModelExpression(
                "Passengers",
                context.Metadata.GetModelExplorerForType(typeof(int), model)
            ),
            Max = 9,
            Min = 1,
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        await Assert
            .That(html.QuerySelector("ui-slider")?.GetAttribute("default-value"))
            .IsEqualTo(expected);
    }

    [Test]
    public async Task ProcessAsync_WhenValueIsARange_RendersSlashSeparatedValueAndThumbPerValue()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new SliderTagHelper(context.Generator)
        {
            ViewContext = context.ViewContext,
            Name = "price",
            Value = "20/80",
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        await Assert
            .That(html.QuerySelector("ui-slider")?.GetAttribute("default-value"))
            .IsEqualTo("20/80");
        var indexes = html.QuerySelectorAll("ui-slider-thumb")
            .Select(thumb => thumb.GetAttribute("index"));
        await Assert.That(string.Join(" ", indexes)).IsEqualTo("0 1");
        await Assert
            .That(html.QuerySelector("input[type=hidden]")?.GetAttribute("name"))
            .IsEqualTo("__sa_slider_range.price");
    }

    [Test]
    public async Task ProcessAsync_WhenStepsAreSet_RendersUiSdkAttributes()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new SliderTagHelper(context.Generator)
        {
            ViewContext = context.ViewContext,
            Step = 5,
            LargeStep = 25,
            MinStepsBetweenThumbs = 2,
            Value = "20/80",
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var host = html.QuerySelector("ui-slider");
        await Assert.That(host?.GetAttribute("step")).IsEqualTo("5");
        await Assert.That(host?.GetAttribute("large-step")).IsEqualTo("25");
        await Assert.That(host?.GetAttribute("min-steps-between-thumbs")).IsEqualTo("2");
    }

    [Test]
    public async Task ProcessAsync_WhenStepsAreNotSet_OmitsLargeStepAndThumbDistance()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new SliderTagHelper(context.Generator) { ViewContext = context.ViewContext };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var host = html.QuerySelector("ui-slider");
        await Assert.That(host?.HasAttribute("large-step")).IsFalse();
        await Assert.That(host?.HasAttribute("min-steps-between-thumbs")).IsFalse();
    }

    [Test]
    [Arguments(null, "de-DE")]
    [Arguments("fr-FR", "fr-FR")]
    public async Task ProcessAsync_RendersLocaleFromAttributeOrCurrentCulture(
        string? locale,
        string expected
    )
    {
        // Arrange
        CultureInfo.CurrentCulture = new CultureInfo("de-DE");
        using var context = new RenderingContext();
        var sut = new SliderTagHelper(context.Generator)
        {
            ViewContext = context.ViewContext,
            Locale = locale,
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        await Assert
            .That(html.QuerySelector("ui-slider")?.GetAttribute("locale"))
            .IsEqualTo(expected);
    }

    [Test]
    public async Task ProcessAsync_ReadOnly_MarksHostReadOnlyAndKeepsItEnabled()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new SliderTagHelper(context.Generator)
        {
            ViewContext = context.ViewContext,
            Name = "budget",
            Value = "60",
            ReadOnly = true,
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var host = html.QuerySelector("ui-slider");
        await Assert.That(host?.HasAttribute("read-only")).IsTrue();
        await Assert.That(host?.GetAttribute("data-readonly")).IsEqualTo("true");
        await Assert.That(host?.HasAttribute("disabled")).IsFalse();
    }

    [Test]
    public async Task ProcessAsync_Disabled_DisablesHostAndRangeMarker()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new SliderTagHelper(context.Generator)
        {
            ViewContext = context.ViewContext,
            Name = "budget",
            Value = "20/80",
            Disabled = true,
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        await Assert.That(html.QuerySelector("ui-slider")?.HasAttribute("disabled")).IsTrue();
        await Assert
            .That(html.QuerySelector("input[type=hidden]")?.HasAttribute("disabled"))
            .IsTrue();
    }
}
