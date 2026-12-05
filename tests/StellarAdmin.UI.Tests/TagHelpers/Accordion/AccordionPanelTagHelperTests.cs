using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Accordion;

public class AccordionPanelTagHelperTests
{
    [Test]
    public async Task ProcessAsync_InClosedItem_RendersHiddenPanelWithInnerContainer()
    {
        // Arrange
        var accordion = new AccordionTagHelper();
        var item = new AccordionItemTagHelper { Value = "shipping" };
        var sut = new AccordionPanelTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            accordion,
            parent =>
                TagHelperRenderer.RenderChildAsync(
                    item,
                    parent,
                    itemContext =>
                        TagHelperRenderer.RenderChildAsync(
                            sut,
                            itemContext,
                            _ => Task.FromResult("Details")
                        )
                )
        );

        // Assert
        var panel = html.QuerySelector("ui-accordion-panel");
        var inner = panel?.QuerySelector(".sa-accordion-content-inner");
        await Assert.That(panel?.GetAttribute("data-slot")).IsEqualTo("accordion-panel");
        await Assert.That(panel?.GetAttribute("hidden")).IsEqualTo("");
        await Assert.That(panel?.HasAttribute("data-closed")).IsTrue();
        await Assert.That(inner?.TextContent).IsEqualTo("Details");
        await Assert.That(inner?.ClassList).Contains("existing-class");
    }

    [Test]
    public async Task ProcessAsync_InOpenItem_RendersVisiblePanel()
    {
        // Arrange
        var accordion = new AccordionTagHelper();
        var item = new AccordionItemTagHelper { Open = true, Value = "shipping" };
        var sut = new AccordionPanelTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            accordion,
            parent =>
                TagHelperRenderer.RenderChildAsync(
                    item,
                    parent,
                    itemContext =>
                        TagHelperRenderer.RenderChildAsync(
                            sut,
                            itemContext,
                            _ => Task.FromResult("Details")
                        )
                )
        );

        // Assert
        var panel = html.QuerySelector("ui-accordion-panel");
        await Assert.That(panel?.HasAttribute("hidden")).IsFalse();
        await Assert.That(panel?.HasAttribute("data-open")).IsTrue();
    }

    [Test]
    public async Task ProcessAsync_WhenHiddenUntilFound_RendersFindableHiddenAttribute()
    {
        // Arrange
        var accordion = new AccordionTagHelper { HiddenUntilFound = true };
        var item = new AccordionItemTagHelper { Value = "shipping" };
        var sut = new AccordionPanelTagHelper { KeepMounted = true };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            accordion,
            parent =>
                TagHelperRenderer.RenderChildAsync(
                    item,
                    parent,
                    itemContext => TagHelperRenderer.RenderChildAsync(sut, itemContext)
                )
        );

        // Assert
        var panel = html.QuerySelector("ui-accordion-panel");
        await Assert.That(panel?.GetAttribute("hidden")).IsEqualTo("until-found");
        await Assert.That(panel?.HasAttribute("keep-mounted")).IsTrue();
    }

    [Test]
    public async Task ProcessAsync_WithNestedAccordion_IsolatesInnerAccordionItems()
    {
        // Arrange
        var outer = new AccordionTagHelper();
        var outerItem = new AccordionItemTagHelper { Open = true, Value = "outer" };
        var panel = new AccordionPanelTagHelper();
        var inner = new AccordionTagHelper { HeadingLevel = 4 };
        var innerItem = new AccordionItemTagHelper { Open = true };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            outer,
            parent =>
                TagHelperRenderer.RenderChildAsync(
                    outerItem,
                    parent,
                    outerItemContext =>
                        TagHelperRenderer.RenderChildAsync(
                            panel,
                            outerItemContext,
                            panelContext =>
                                TagHelperRenderer.RenderChildAsync(
                                    inner,
                                    panelContext,
                                    innerContext =>
                                        TagHelperRenderer.RenderChildAsync(innerItem, innerContext)
                                )
                        )
                )
        );

        // Assert
        var accordions = html.QuerySelectorAll("ui-accordion");
        await Assert.That(accordions.Length).IsEqualTo(2);
        await Assert.That(accordions[0].GetAttribute("default-value")).IsEqualTo("outer");
        await Assert.That(accordions[1].GetAttribute("default-value")).IsEqualTo("item-1");
    }
}
