using AngleSharp.Html.Dom;
using Microsoft.AspNetCore.Razor.TagHelpers;
using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Tabs;

public class TabsTagHelperTests
{
    [Test]
    public async Task ProcessAsync_WithDefaults_RendersUiTabs()
    {
        // Arrange
        var sut = new TabsTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var tabs = html.QuerySelector("ui-tabs");
        await Assert.That(tabs?.Id).StartsWith("--sa-tabs-");
        await Assert.That(tabs?.ClassList).Contains("sa-tabs-container");
        await Assert.That(tabs?.ClassList).Contains("existing-class");
    }

    [Test]
    public async Task ProcessAsync_WithId_KeepsAuthorId()
    {
        // Arrange
        var sut = new TabsTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            async context =>
                await TagHelperRenderer.RenderChildAsync(
                    new TabTagHelper { For = "summary" },
                    context
                ),
            [new TagHelperAttribute("id", "booking-tabs")]
        );

        // Assert
        await Assert.That(html.QuerySelector("ui-tabs")?.Id).IsEqualTo("booking-tabs");
    }

    [Test]
    public async Task ProcessAsync_WithoutValue_SelectsFirstTabAndPanel()
    {
        // Arrange
        var sut = new TabsTagHelper();

        // Act
        using var html = await RenderTabsAsync(sut);

        // Assert
        await Assert
            .That(
                html.QuerySelector("ui-tabs-tab[value=summary] > button")
                    ?.HasAttribute("data-selected")
            )
            .IsTrue();
        await Assert.That(html.QuerySelector("#summary")?.HasAttribute("hidden")).IsFalse();
        await Assert
            .That(
                html.QuerySelector("ui-tabs-tab[value=itinerary] > button")
                    ?.HasAttribute("data-selected")
            )
            .IsFalse();
        await Assert.That(html.QuerySelector("#itinerary")?.HasAttribute("hidden")).IsTrue();
    }

    [Test]
    public async Task ProcessAsync_WithValue_SelectsNamedTabAndPanel()
    {
        // Arrange
        var sut = new TabsTagHelper { Value = "itinerary" };

        // Act
        using var html = await RenderTabsAsync(sut);

        // Assert
        await Assert
            .That(
                html.QuerySelector("ui-tabs-tab[value=summary] > button")
                    ?.HasAttribute("data-selected")
            )
            .IsFalse();
        await Assert.That(html.QuerySelector("#summary")?.HasAttribute("hidden")).IsTrue();
        await Assert
            .That(
                html.QuerySelector("ui-tabs-tab[value=itinerary] > button")
                    ?.HasAttribute("data-selected")
            )
            .IsTrue();
        await Assert.That(html.QuerySelector("#itinerary")?.HasAttribute("hidden")).IsFalse();
        await Assert
            .That(html.QuerySelector("ui-tabs")?.GetAttribute("default-value"))
            .IsEqualTo("itinerary");
    }

    [Test]
    public async Task ProcessAsync_WithoutValueAndFirstTabDisabled_SelectsFirstEnabledTab()
    {
        // Arrange
        var sut = new TabsTagHelper();

        // Act
        using var html = await RenderTabsAsync(sut, firstTabDisabled: true);

        // Assert
        await Assert
            .That(
                html.QuerySelector("ui-tabs-tab[value=summary] > button")
                    ?.HasAttribute("data-selected")
            )
            .IsFalse();
        await Assert.That(html.QuerySelector("#summary")?.HasAttribute("hidden")).IsTrue();
        await Assert.That(html.QuerySelector("#itinerary")?.HasAttribute("hidden")).IsFalse();
        await Assert
            .That(html.QuerySelector("ui-tabs")?.GetAttribute("default-value"))
            .IsEqualTo("itinerary");
    }

    [Test]
    public async Task ProcessAsync_WithManualActivation_RendersActivation()
    {
        // Arrange
        var sut = new TabsTagHelper { Activation = TabsActivation.Manual };

        // Act
        using var html = await RenderTabsAsync(sut);

        // Assert
        await Assert
            .That(html.QuerySelector("ui-tabs")?.GetAttribute("activation"))
            .IsEqualTo("manual");
    }

    [Test]
    public async Task ProcessAsync_WithAutomaticActivation_OmitsActivation()
    {
        // Arrange
        var sut = new TabsTagHelper { Activation = TabsActivation.Automatic };

        // Act
        using var html = await RenderTabsAsync(sut);

        // Assert
        await Assert.That(html.QuerySelector("ui-tabs")?.HasAttribute("activation")).IsFalse();
    }

    private static Task<IHtmlDocument> RenderTabsAsync(
        TabsTagHelper sut,
        bool firstTabDisabled = false
    ) =>
        TagHelperRenderer.RenderAsync(
            sut,
            async context =>
                await TagHelperRenderer.RenderChildAsync(
                    new TabListTagHelper(),
                    context,
                    async list =>
                        await TagHelperRenderer.RenderChildAsync(
                            new TabTagHelper { For = "summary", Disabled = firstTabDisabled },
                            list
                        )
                        + await TagHelperRenderer.RenderChildAsync(
                            new TabTagHelper { For = "itinerary" },
                            list
                        )
                )
                + await RenderPanelAsync(context, "summary")
                + await RenderPanelAsync(context, "itinerary")
        );

    private static Task<string> RenderPanelAsync(TagHelperContext context, string id) =>
        TagHelperRenderer.RenderChildAsync(
            new TabPanelTagHelper(),
            context,
            outputAttributes: [new TagHelperAttribute("id", id)]
        );
}
