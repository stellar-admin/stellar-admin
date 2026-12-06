using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Avatar;

public class AvatarTagHelperTests
{
    [Test]
    [Arguments("Amsterdam", "AM")]
    [Arguments("Hong Kong", "HK")]
    [Arguments("los angeles international", "LA")]
    [Arguments("  Jane   Doe ", "JD")]
    [Arguments("X", "X")]
    [Arguments("Bath & Personal Care", "BP")]
    [Arguments("& Co", "CO")]
    public async Task ProcessAsync_WithNameAndNoSource_RendersSpanAndInitialsWithScreenReaderName(
        string name,
        string expected
    )
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new AvatarTagHelper { Name = name, ViewContext = context.ViewContext };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var root = html.QuerySelector("span[data-slot=avatar]");
        var fallback = html.QuerySelector("span[data-slot=avatar-fallback]");
        await Assert.That(root).IsNotNull();
        await Assert.That(html.QuerySelector("ui-avatar")).IsNull();
        await Assert.That(html.QuerySelector("img")).IsNull();
        await Assert.That(html.QuerySelector("script")).IsNull();
        await Assert
            .That(fallback?.QuerySelector("[aria-hidden='true']")?.TextContent)
            .IsEqualTo(expected);
        await Assert.That(fallback?.QuerySelector(".sr-only")?.TextContent).IsEqualTo(name);
    }

    [Test]
    [Arguments("")]
    [Arguments("   ")]
    public async Task ProcessAsync_WithEmptyOrWhitespaceSource_RendersSpanFallbackWithoutScript(
        string source
    )
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new AvatarTagHelper
        {
            Name = "Ada Lovelace",
            Source = source,
            ViewContext = context.ViewContext,
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        await Assert.That(html.QuerySelector("span[data-slot=avatar]")).IsNotNull();
        await Assert.That(html.QuerySelector("ui-avatar")).IsNull();
        await Assert.That(html.QuerySelector("img")).IsNull();
        await Assert.That(html.QuerySelector("script")).IsNull();
    }

    [Test]
    public async Task ProcessAsync_WithInitialsOnly_RendersPlainFallbackText()
    {
        // Arrange
        var sut = new AvatarTagHelper { Initials = "IB" };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var fallback = html.QuerySelector("span[data-slot=avatar-fallback]")!;
        await Assert.That(fallback.Children.Length).IsEqualTo(0);
        await Assert.That(fallback.TextContent).IsEqualTo("IB");
    }

    [Test]
    public async Task ProcessAsync_WithInitialsAndName_RendersInitialsVisuallyAndNameForScreenReaders()
    {
        // Arrange
        var sut = new AvatarTagHelper { Name = "Hong Kong", Initials = "hk" };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var fallback = html.QuerySelector("span[data-slot=avatar-fallback]")!;
        await Assert
            .That(fallback.QuerySelector("[aria-hidden='true']")?.TextContent)
            .IsEqualTo("hk");
        await Assert.That(fallback.QuerySelector(".sr-only")?.TextContent).IsEqualTo("Hong Kong");
    }

    [Test]
    public async Task ProcessAsync_WithMarkupInName_EncodesVisualInitialsAndScreenReaderName()
    {
        // Arrange
        var sut = new AvatarTagHelper { Name = "A<b" };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var fallback = html.QuerySelector("[data-slot=avatar-fallback]")!;
        var visual = fallback.QuerySelector("[aria-hidden='true']")!;
        var srOnly = fallback.QuerySelector(".sr-only")!;
        await Assert.That(visual.Children.Length).IsEqualTo(0);
        await Assert.That(visual.TextContent).IsEqualTo("A<");
        await Assert.That(srOnly.Children.Length).IsEqualTo(0);
        await Assert.That(srOnly.TextContent).IsEqualTo("A<b");
    }

    [Test]
    public async Task ProcessAsync_WithMarkupInInitials_EncodesIt()
    {
        // Arrange
        var sut = new AvatarTagHelper { Initials = "<b>" };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var fallback = html.QuerySelector("[data-slot=avatar-fallback]")!;
        await Assert.That(fallback.Children.Length).IsEqualTo(0);
        await Assert.That(fallback.TextContent).IsEqualTo("<b>");
    }

    [Test]
    public async Task ProcessAsync_WithSource_RendersUiAvatarWithImageFallbackAndModuleScript()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new AvatarTagHelper
        {
            Name = "Ada Lovelace",
            Source = "/avatars/ada.jpg",
            ViewContext = context.ViewContext,
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var root = html.QuerySelector("ui-avatar[data-slot=avatar]");
        var image = html.QuerySelector("ui-avatar > img[data-slot=avatar-image]");
        var fallback = html.QuerySelector(
            "ui-avatar > ui-avatar-fallback[data-slot=avatar-fallback]"
        );
        var script = html.QuerySelector("ui-avatar > script[type=module]");
        await Assert.That(root).IsNotNull();
        await Assert.That(root?.GetAttribute("data-size")).IsEqualTo("default");
        await Assert.That(root?.ClassList).Contains("sa-avatar");
        await Assert.That(image?.GetAttribute("src")).IsEqualTo("/avatars/ada.jpg");
        await Assert.That(image?.GetAttribute("alt")).IsEqualTo("Ada Lovelace");
        await Assert.That(image?.ClassList).Contains("sa-avatar-image");
        await Assert.That(fallback).IsNotNull();
        await Assert.That(fallback?.HasAttribute("delay")).IsFalse();
        await Assert
            .That(fallback?.QuerySelector("[aria-hidden='true']")?.TextContent)
            .IsEqualTo("AL");
        await Assert
            .That(fallback?.QuerySelector(".sr-only")?.TextContent)
            .IsEqualTo("Ada Lovelace");
        await Assert
            .That(script?.GetAttribute("src"))
            .IsEqualTo("/_content/StellarAdmin.UI/js/avatar.js");
    }

    [Test]
    public async Task ProcessAsync_WithSourceAndFallbackDelay_SetsDelayAttribute()
    {
        // Arrange
        var sut = new AvatarTagHelper
        {
            FallbackDelay = 300,
            Name = "Ada Lovelace",
            Source = "/avatars/ada.jpg",
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var fallback = html.QuerySelector("ui-avatar-fallback");
        await Assert.That(fallback?.GetAttribute("delay")).IsEqualTo("300");
    }

    [Test]
    [Arguments(0)]
    [Arguments(-100)]
    public async Task ProcessAsync_WithNonPositiveFallbackDelay_OmitsDelayAttribute(int delay)
    {
        // Arrange
        var sut = new AvatarTagHelper { FallbackDelay = delay, Source = "/avatars/ada.jpg" };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var fallback = html.QuerySelector("ui-avatar-fallback");
        await Assert.That(fallback?.HasAttribute("delay")).IsFalse();
    }

    [Test]
    public async Task ProcessAsync_WithSourceAndNoName_SetsEmptyAltAndNonBreakingSpaceFallback()
    {
        // Arrange
        var sut = new AvatarTagHelper { Source = "/avatars/ada.jpg" };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var image = html.QuerySelector("img[data-slot=avatar-image]");
        var fallback = html.QuerySelector("ui-avatar-fallback[data-slot=avatar-fallback]");
        await Assert.That(image?.GetAttribute("alt")).IsEqualTo(string.Empty);
        await Assert.That(fallback?.Children.Length).IsEqualTo(0);
        await Assert.That(fallback?.TextContent).IsEqualTo("\u00A0");
    }

    [Test]
    public async Task ProcessAsync_WithSourceRenderedTwiceInSameRequest_EmitsModuleScriptOnce()
    {
        // Arrange
        using var context = new RenderingContext();
        var first = new AvatarTagHelper
        {
            Source = "/avatars/first.jpg",
            ViewContext = context.ViewContext,
        };
        var second = new AvatarTagHelper
        {
            Source = "/avatars/second.jpg",
            ViewContext = context.ViewContext,
        };

        // Act
        using var firstHtml = await TagHelperRenderer.RenderAsync(first);
        using var secondHtml = await TagHelperRenderer.RenderAsync(second);

        // Assert
        await Assert.That(firstHtml.QuerySelector("script[type=module]")).IsNotNull();
        await Assert.That(secondHtml.QuerySelector("script[type=module]")).IsNull();
    }
}
