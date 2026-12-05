using Microsoft.Extensions.Options;
using StellarAdmin.UI.Icons;
using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Accordion;

public class AccordionTriggerTagHelperTests
{
    [Test]
    public async Task ProcessAsync_WithoutIcon_RendersHeaderHeadingTriggerAndButton()
    {
        // Arrange
        var sut = new AccordionTriggerTagHelper(Options.Create(new IconOptions()));

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut, _ => Task.FromResult("Pricing"));

        // Assert
        var button = html.QuerySelector(
            "ui-accordion-header > h3.sa-accordion-header > ui-accordion-trigger > button.sa-accordion-trigger"
        );
        await Assert.That(button?.GetAttribute("type")).IsEqualTo("button");
        await Assert.That(button?.GetAttribute("data-slot")).IsEqualTo("accordion-trigger");
        await Assert.That(button?.GetAttribute("aria-expanded")).IsEqualTo("false");
        await Assert.That(button?.HasAttribute("data-closed")).IsTrue();
        await Assert.That(button?.QuerySelector(".sa-accordion-trigger-media")).IsNull();
        await Assert.That(button?.TextContent).IsEqualTo("Pricing");
        await Assert.That(button?.QuerySelector(".sa-accordion-trigger-icon > svg")).IsNotNull();
        await Assert
            .That(button?.QuerySelector(".sa-accordion-trigger-icon")?.GetAttribute("aria-hidden"))
            .IsEqualTo("true");
    }

    [Test]
    public async Task ProcessAsync_WithIcon_RendersIconTileBeforeTitle()
    {
        // Arrange
        var sut = new AccordionTriggerTagHelper(Options.Create(new IconOptions())) { Icon = "tag" };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut, _ => Task.FromResult("Pricing"));

        // Assert
        var label = html.QuerySelector("button.sa-accordion-trigger > .sa-accordion-trigger-label");
        await Assert.That(label?.QuerySelector(".sa-accordion-trigger-media > svg")).IsNotNull();
        await Assert.That(label?.TextContent).IsEqualTo("Pricing");
        await Assert
            .That(
                html.QuerySelector("button.sa-accordion-trigger > .sa-accordion-trigger-icon > svg")
            )
            .IsNotNull();
    }

    [Test]
    public async Task ProcessAsync_WithCustomHeadingLevelAndOpenItem_RendersMatchingHeadingAndOpenState()
    {
        // Arrange
        var accordion = new AccordionTagHelper { HeadingLevel = 4 };
        var item = new AccordionItemTagHelper { Open = true, Value = "details" };
        var sut = new AccordionTriggerTagHelper(Options.Create(new IconOptions()));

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
        var heading = html.QuerySelector("ui-accordion-header > h4.sa-accordion-header");
        var button = heading?.QuerySelector("ui-accordion-trigger > button.sa-accordion-trigger");
        await Assert.That(heading?.HasAttribute("data-open")).IsTrue();
        await Assert.That(button?.GetAttribute("aria-expanded")).IsEqualTo("true");
        await Assert.That(button?.HasAttribute("data-open")).IsTrue();
        await Assert.That(button?.HasAttribute("aria-disabled")).IsFalse();
    }

    [Test]
    public async Task ProcessAsync_WhenDisabled_KeepsButtonFocusableWithAriaDisabled()
    {
        // Arrange
        var sut = new AccordionTriggerTagHelper(Options.Create(new IconOptions()))
        {
            Disabled = true,
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut, _ => Task.FromResult("Locked"));

        // Assert
        var trigger = html.QuerySelector("ui-accordion-trigger");
        var button = trigger?.QuerySelector("button.sa-accordion-trigger");
        await Assert.That(trigger?.HasAttribute("disabled")).IsTrue();
        await Assert.That(button?.HasAttribute("disabled")).IsFalse();
        await Assert.That(button?.GetAttribute("aria-disabled")).IsEqualTo("true");
        await Assert.That(button?.HasAttribute("data-disabled")).IsTrue();
    }

    [Test]
    public async Task ProcessAsync_WhenNonCollapsibleOpenItem_MarksButtonAriaDisabledWithoutDataDisabled()
    {
        // Arrange
        var accordion = new AccordionTagHelper { Collapsible = false, DefaultValue = "overview" };
        var item = new AccordionItemTagHelper { Value = "overview" };
        var sut = new AccordionTriggerTagHelper(Options.Create(new IconOptions()));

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
                            _ => Task.FromResult("Overview")
                        )
                )
        );

        // Assert
        var button = html.QuerySelector("button.sa-accordion-trigger");
        await Assert.That(button?.GetAttribute("aria-expanded")).IsEqualTo("true");
        await Assert.That(button?.GetAttribute("aria-disabled")).IsEqualTo("true");
        await Assert.That(button?.HasAttribute("data-disabled")).IsFalse();
    }
}
