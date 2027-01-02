using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.InputOtp;

public partial class InputOtpTagHelperTests
{
    [Test]
    public async Task ProcessAsync_WhenAttributesAreSet_RendersThemOnOtpInput()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new InputOtpTagHelper(context.Generator, context.Icons)
        {
            ViewContext = context.ViewContext,
            Name = "code",
            Value = "ab",
            MaxLength = 4,
            Pattern = "alphanumeric",
            InputMode = "text",
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var root = html.QuerySelector("ui-otp-input");
        await Assert.That(root?.GetAttribute("max-length")).IsEqualTo("4");
        await Assert.That(root?.GetAttribute("default-value")).IsEqualTo("ab");
        await Assert.That(root?.GetAttribute("pattern")).IsEqualTo("alphanumeric");
        await Assert.That(root?.GetAttribute("input-mode")).IsEqualTo("text");
    }

    [Test]
    public async Task ProcessAsync_WhenAttributesAreNotSet_LeavesDefaultsToOtpInput()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new InputOtpTagHelper(context.Generator, context.Icons)
        {
            ViewContext = context.ViewContext,
            Name = "code",
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var root = html.QuerySelector("ui-otp-input");
        await Assert.That(root?.GetAttribute("max-length")).IsEqualTo("6");
        await Assert.That(root?.HasAttribute("default-value")).IsFalse();
        await Assert.That(root?.HasAttribute("pattern")).IsFalse();
        await Assert.That(root?.HasAttribute("input-mode")).IsFalse();
    }

    [Test]
    public async Task ProcessAsync_Always_RendersInputInsideControlPart()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new InputOtpTagHelper(context.Generator, context.Icons)
        {
            ViewContext = context.ViewContext,
            Name = "code",
            Value = "12",
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            outputAttributes: [new("id", "verification-code")]
        );

        // Assert
        var input = html.QuerySelector("ui-otp-input > ui-otp-input-control > input");
        await Assert.That(input?.GetAttribute("name")).IsEqualTo("code");
        await Assert.That(input?.GetAttribute("value")).IsEqualTo("12");
        await Assert.That(input?.Id).IsEqualTo("verification-code");
        await Assert.That(html.QuerySelector("ui-otp-input")?.HasAttribute("id")).IsFalse();
    }

    [Test]
    public async Task ProcessAsync_WhenCodeIsSet_SeedsSlotsWithItsCharacters()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new InputOtpTagHelper(context.Generator, context.Icons)
        {
            ViewContext = context.ViewContext,
            Name = "code",
            Value = "12",
            MaxLength = 4,
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var slots = html.QuerySelectorAll("ui-otp-input-slot");
        await Assert
            .That(slots.Select(slot => slot.TextContent).ToList())
            .IsEquivalentTo(new[] { "1", "2", "", "" });
        await Assert.That(slots.All(slot => slot.HasAttribute("data-text"))).IsTrue();
    }

    [Test]
    public async Task ProcessAsync_ReadOnly_MarksOtpInputAndInputReadOnly()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new InputOtpTagHelper(context.Generator, context.Icons)
        {
            ViewContext = context.ViewContext,
            Name = "code",
            Value = "123456",
            ReadOnly = true,
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var root = html.QuerySelector("ui-otp-input");
        var input = html.QuerySelector("ui-otp-input-control > input");
        await Assert.That(root?.HasAttribute("read-only")).IsTrue();
        await Assert.That(root?.HasAttribute("disabled")).IsFalse();
        await Assert.That(input?.HasAttribute("readonly")).IsTrue();
        await Assert.That(input?.HasAttribute("disabled")).IsFalse();
    }

    [Test]
    public async Task ProcessAsync_Disabled_MarksOtpInputAndInputDisabled()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new InputOtpTagHelper(context.Generator, context.Icons)
        {
            ViewContext = context.ViewContext,
            Name = "code",
            Disabled = true,
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        await Assert.That(html.QuerySelector("ui-otp-input")?.HasAttribute("disabled")).IsTrue();
        await Assert
            .That(html.QuerySelector("ui-otp-input-control > input")?.HasAttribute("disabled"))
            .IsTrue();
    }

    [Test]
    public async Task ProcessAsync_WhenSlotHasIndex_RendersIndexAndItsCharacter()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new InputOtpTagHelper(context.Generator, context.Icons)
        {
            ViewContext = context.ViewContext,
            Name = "code",
            Value = "123",
            MaxLength = 3,
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            async parent =>
                await TagHelperRenderer.RenderChildAsync(
                    new InputOtpSlotTagHelper { Index = 2 },
                    parent
                )
        );

        // Assert
        var slot = html.QuerySelector("ui-otp-input-slot");
        await Assert.That(slot?.GetAttribute("index")).IsEqualTo("2");
        await Assert.That(slot?.TextContent).IsEqualTo("3");
        await Assert.That(slot?.HasAttribute("data-text")).IsTrue();
    }
}
