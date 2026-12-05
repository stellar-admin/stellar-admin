using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Accordion;

public class AccordionItemTagHelperTests
{
    [Test]
    public async Task ProcessAsync_WithoutValue_GeneratesSequentialValues()
    {
        // Arrange
        var accordion = new AccordionTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            accordion,
            async parent =>
                await TagHelperRenderer.RenderChildAsync(new AccordionItemTagHelper(), parent)
                + await TagHelperRenderer.RenderChildAsync(new AccordionItemTagHelper(), parent)
        );

        // Assert
        var items = html.QuerySelectorAll("ui-accordion-item");
        await Assert.That(items.Length).IsEqualTo(2);
        await Assert.That(items[0].GetAttribute("value")).IsEqualTo("item-1");
        await Assert.That(items[1].GetAttribute("value")).IsEqualTo("item-2");
        await Assert.That(items[0].HasAttribute("data-closed")).IsTrue();
    }

    [Test]
    public async Task ProcessAsync_WhenMatchedByAccordionDefaultValue_RendersOpenState()
    {
        // Arrange
        var accordion = new AccordionTagHelper { DefaultValue = "shipping" };
        var sut = new AccordionItemTagHelper { Value = "shipping" };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            accordion,
            parent => TagHelperRenderer.RenderChildAsync(sut, parent)
        );

        // Assert
        var item = html.QuerySelector("ui-accordion-item");
        await Assert.That(item?.GetAttribute("value")).IsEqualTo("shipping");
        await Assert.That(item?.HasAttribute("data-open")).IsTrue();
        await Assert.That(item?.HasAttribute("data-closed")).IsFalse();
    }

    [Test]
    public async Task ProcessAsync_WhenDisabled_RendersDisabledAttributeAndDataState()
    {
        // Arrange
        var accordion = new AccordionTagHelper();
        var sut = new AccordionItemTagHelper { Disabled = true, Value = "premium" };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            accordion,
            parent => TagHelperRenderer.RenderChildAsync(sut, parent)
        );

        // Assert
        var item = html.QuerySelector("ui-accordion-item");
        await Assert.That(item?.HasAttribute("disabled")).IsTrue();
        await Assert.That(item?.HasAttribute("data-disabled")).IsTrue();
    }

    [Test]
    public async Task ProcessAsync_WhenAccordionDisabled_InheritsDataDisabledWithoutLocalDisabledAttribute()
    {
        // Arrange
        var accordion = new AccordionTagHelper { Disabled = true };
        var sut = new AccordionItemTagHelper { Value = "shipping" };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            accordion,
            parent => TagHelperRenderer.RenderChildAsync(sut, parent)
        );

        // Assert
        var item = html.QuerySelector("ui-accordion-item");
        await Assert.That(item?.HasAttribute("disabled")).IsFalse();
        await Assert.That(item?.HasAttribute("data-disabled")).IsTrue();
    }
}
