using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Accordion;

public class AccordionTagHelperTests
{
    [Test]
    public async Task ProcessAsync_WithDefaults_RendersUiAccordionWithDefaultVariant()
    {
        // Arrange
        var sut = new AccordionTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var accordion = html.QuerySelector("ui-accordion");
        await Assert.That(accordion?.GetAttribute("data-slot")).IsEqualTo("accordion");
        await Assert.That(accordion?.GetAttribute("data-variant")).IsEqualTo("default");
        await Assert.That(accordion?.ClassList).Contains("sa-accordion");
        await Assert.That(accordion?.ClassList).DoesNotContain("sa-accordion-variant-contained");
        await Assert.That(accordion?.ClassList).Contains("existing-class");
        await Assert.That(accordion?.HasAttribute("multiple")).IsFalse();
        await Assert.That(accordion?.HasAttribute("collapsible")).IsFalse();
        await Assert.That(accordion?.HasAttribute("disabled")).IsFalse();
        await Assert.That(accordion?.HasAttribute("default-value")).IsFalse();
    }

    [Test]
    public async Task ProcessAsync_WhenContained_RendersContainedVariant()
    {
        // Arrange
        var sut = new AccordionTagHelper { Variant = AccordionVariant.Contained };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var accordion = html.QuerySelector("ui-accordion");
        await Assert.That(accordion?.GetAttribute("data-variant")).IsEqualTo("contained");
        await Assert.That(accordion?.ClassList).Contains("sa-accordion-variant-contained");
    }

    [Test]
    public async Task ProcessAsync_WithBehaviorAttributes_RendersUiSdkAttributes()
    {
        // Arrange
        var sut = new AccordionTagHelper
        {
            Collapsible = false,
            DefaultValue = "shipping",
            Disabled = true,
            HiddenUntilFound = true,
            KeepMounted = true,
            Multiple = true,
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var accordion = html.QuerySelector("ui-accordion");
        await Assert.That(accordion?.HasAttribute("multiple")).IsTrue();
        await Assert.That(accordion?.GetAttribute("collapsible")).IsEqualTo("false");
        await Assert.That(accordion?.HasAttribute("disabled")).IsTrue();
        await Assert.That(accordion?.HasAttribute("data-disabled")).IsTrue();
        await Assert.That(accordion?.HasAttribute("keep-mounted")).IsTrue();
        await Assert.That(accordion?.HasAttribute("hidden-until-found")).IsTrue();
        await Assert.That(accordion?.GetAttribute("default-value")).IsEqualTo("shipping");
    }

    [Test]
    public async Task ProcessAsync_WithOpenItems_CollectsDefaultValueOnRoot()
    {
        // Arrange
        var sut = new AccordionTagHelper { Multiple = true };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            async parent =>
                await TagHelperRenderer.RenderChildAsync(
                    new AccordionItemTagHelper { Open = true, Value = "first" },
                    parent
                )
                + await TagHelperRenderer.RenderChildAsync(
                    new AccordionItemTagHelper { Value = "second" },
                    parent
                )
                + await TagHelperRenderer.RenderChildAsync(
                    new AccordionItemTagHelper { Open = true },
                    parent
                )
        );

        // Assert
        var accordion = html.QuerySelector("ui-accordion");
        await Assert.That(accordion?.GetAttribute("default-value")).IsEqualTo("first,item-1");
    }

    [Test]
    public async Task ProcessAsync_WhenSingleAndMultipleItemsHaveOpen_KeepsOnlyFirstOpen()
    {
        // Arrange
        var sut = new AccordionTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            async parent =>
                await TagHelperRenderer.RenderChildAsync(
                    new AccordionItemTagHelper { Open = true, Value = "first" },
                    parent
                )
                + await TagHelperRenderer.RenderChildAsync(
                    new AccordionItemTagHelper { Open = true, Value = "second" },
                    parent
                )
        );

        // Assert
        var accordion = html.QuerySelector("ui-accordion");
        var items = html.QuerySelectorAll("ui-accordion-item");
        await Assert.That(accordion?.GetAttribute("default-value")).IsEqualTo("first");
        await Assert.That(items[0].HasAttribute("data-open")).IsTrue();
        await Assert.That(items[1].HasAttribute("data-closed")).IsTrue();
    }

    [Test]
    public async Task ProcessAsync_WhenHeadingLevelOutOfRange_ThrowsArgumentOutOfRangeException()
    {
        // Arrange
        var sut = new AccordionTagHelper { HeadingLevel = 7 };

        // Act & Assert
        await Assert
            .That(async () => await TagHelperRenderer.RenderAsync(sut))
            .Throws<ArgumentOutOfRangeException>();
    }
}
