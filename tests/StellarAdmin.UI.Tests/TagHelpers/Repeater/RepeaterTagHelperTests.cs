using System.ComponentModel.DataAnnotations;
using AngleSharp;
using AngleSharp.Html.Dom;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.DependencyInjection;
using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Repeater;

public class RepeaterTagHelperTests
{
    [Test]
    public async Task ProcessAsync_TableColumnsWithoutLayout_InfersTableLayoutAndRendersRowsTemplateAndMarker()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateRepeater(context, new PricingModel());

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            parent => RenderOptionColumnsAsync(context, parent)
        );

        // Assert
        var repeater = html.QuerySelector("ui-sa-repeater[data-slot=repeater]");
        await Assert.That(repeater).IsNotNull();
        await Assert.That(repeater!.GetAttribute("layout")).IsEqualTo("table");
        await Assert.That(repeater.GetAttribute("data-layout")).IsEqualTo("table");
        await Assert.That(repeater.GetAttribute("name")).IsEqualTo("Options");

        var headers = html.QuerySelectorAll("thead th[scope=col]:not(.sa-repeater-col-actions)")
            .Select(th => th.TextContent.Trim())
            .ToArray();
        await Assert.That(headers).IsEquivalentTo(new[] { "Currency", "Amount" });
        await Assert
            .That(
                html.QuerySelectorAll("thead th[scope=col]:not(.sa-repeater-col-actions)")[1]
                    .GetAttribute("data-align")
            )
            .IsEqualTo("end");

        var rows = html.QuerySelectorAll("tbody > tr[data-slot=repeater-item]");
        await Assert.That(rows.Length).IsEqualTo(2);
        await Assert.That(rows[0].InnerHtml).Contains("Options[0].Currency=AUD");
        await Assert.That(rows[1].InnerHtml).Contains("Options[1].Currency=USD");

        var template = html.QuerySelector("template") as IHtmlTemplateElement;
        await Assert.That(template).IsNotNull();
        await Assert.That(template!.Content.ToHtml()).Contains("Options[__index__].Currency=");

        var marker = html.QuerySelector("input[type=hidden][name='__sa_collection.Options']");
        await Assert.That(marker).IsNotNull();
        await Assert.That(marker!.GetAttribute("value")).IsEqualTo("true");
        await Assert
            .That(html.QuerySelector("ui-sa-repeater-empty")?.HasAttribute("hidden"))
            .IsTrue();
    }

    [Test]
    public async Task ProcessAsync_NoColumnsWithoutLayout_InfersCardsLayoutWithHeaderAndStandaloneAdd()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateRepeater(context, new PricingModel());
        sut.ItemLabel = "Option";
        sut.AddText = "Add option";

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            _ => Task.FromResult(RenderCardBody(context))
        );

        // Assert
        var repeater = html.QuerySelector("ui-sa-repeater")!;
        await Assert.That(repeater.GetAttribute("layout")).IsEqualTo("cards");
        await Assert.That(repeater.GetAttribute("data-layout")).IsEqualTo("cards");

        var items = html.QuerySelectorAll("ui-sa-repeater-items > ui-sa-repeater-item");
        await Assert.That(items.Length).IsEqualTo(2);
        await Assert.That(items[0].QuerySelector(".sa-repeater-item-label")?.TextContent).IsEqualTo("Option");
        await Assert.That(items[0].InnerHtml).Contains("Options[0].Currency=AUD");
        await Assert.That(items[1].InnerHtml).Contains("Options[1].Currency=USD");

        await Assert.That(html.QuerySelector(".sa-repeater-card-footer")).IsNotNull();
        await Assert
            .That(html.QuerySelector("ui-sa-repeater-add button")?.TextContent.Trim())
            .IsEqualTo("Add option");
    }

    [Test]
    public async Task ProcessAsync_StackedLayout_RendersStackedContainerAndAttachedFooter()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateRepeater(context, new PricingModel());
        sut.Layout = RepeaterLayout.Stacked;

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            _ => Task.FromResult(RenderCardBody(context))
        );

        // Assert
        var repeater = html.QuerySelector("ui-sa-repeater")!;
        await Assert.That(repeater.GetAttribute("layout")).IsEqualTo("stacked");
        await Assert.That(repeater.GetAttribute("data-layout")).IsEqualTo("stacked");
        await Assert.That(html.QuerySelector("ui-sa-repeater-add > button.sa-repeater-footer-add")).IsNotNull();
        await Assert.That(html.QuerySelector(".sa-repeater-card-footer")).IsNull();
    }

    [Test]
    public async Task ProcessAsync_SortableNumberedDuplicatableAndLimits_RendersControlsAndAttributes()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateRepeater(context, new PricingModel());
        sut.Sortable = true;
        sut.Numbered = true;
        sut.Duplicatable = true;
        sut.MinItems = 1;
        sut.MaxItems = 5;
        sut.Texts = new RepeaterTexts { Count = "{count} / 5" };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            parent => RenderOptionColumnsAsync(context, parent)
        );

        // Assert
        var repeater = html.QuerySelector("ui-sa-repeater")!;
        await Assert.That(repeater.HasAttribute("sortable")).IsTrue();
        await Assert.That(repeater.HasAttribute("numbered")).IsTrue();
        await Assert.That(repeater.HasAttribute("duplicatable")).IsTrue();
        await Assert.That(repeater.GetAttribute("min-items")).IsEqualTo("1");
        await Assert.That(repeater.GetAttribute("max-items")).IsEqualTo("5");
        await Assert.That(html.QuerySelector("ui-sa-repeater-count")?.TextContent).IsEqualTo("2 / 5");
        await Assert.That(html.QuerySelectorAll("tbody ui-sa-repeater-handle").Length).IsEqualTo(2);
        await Assert.That(html.QuerySelectorAll("tbody .sa-repeater-number").Length).IsEqualTo(2);
        await Assert.That(html.QuerySelectorAll("tbody ui-sa-repeater-duplicate").Length).IsEqualTo(2);
        await Assert.That(html.QuerySelectorAll("tbody ui-sa-repeater-remove").Length).IsEqualTo(2);
    }

    [Test]
    public async Task ProcessAsync_LengthAttribute_SetsMinAndMaxItemsFromMetadata()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateRepeater(context, new PricingModel());

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            _ => Task.FromResult(RenderCardBody(context))
        );

        // Assert
        var repeater = html.QuerySelector("ui-sa-repeater")!;
        await Assert.That(repeater.GetAttribute("min-items")).IsEqualTo("1");
        await Assert.That(repeater.GetAttribute("max-items")).IsEqualTo("6");
        await Assert.That(html.QuerySelector("ui-sa-repeater-count")?.TextContent).IsEqualTo("2 / 6");
    }

    [Test]
    public async Task ProcessAsync_ReadOnly_HidesTemplateAndMutationControls()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateRepeater(context, new PricingModel());
        sut.ReadOnly = true;
        sut.Sortable = true;
        sut.Duplicatable = true;

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            parent => RenderOptionColumnsAsync(context, parent)
        );

        // Assert
        var repeater = html.QuerySelector("ui-sa-repeater")!;
        await Assert.That(repeater.HasAttribute("read-only")).IsTrue();
        await Assert.That(repeater.HasAttribute("data-readonly")).IsTrue();
        await Assert.That(html.QuerySelector("template")).IsNull();
        await Assert.That(html.QuerySelector("ui-sa-repeater-add")).IsNull();
        await Assert.That(html.QuerySelector("ui-sa-repeater-handle")).IsNull();
        await Assert.That(html.QuerySelector("ui-sa-repeater-duplicate")).IsNull();
        await Assert.That(html.QuerySelector("ui-sa-repeater-remove")).IsNull();
    }

    [Test]
    public async Task ProcessAsync_Disabled_SetsDisabledAttributeAndDisablesActionButtons()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateRepeater(context, new PricingModel());
        sut.Disabled = true;

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            _ => Task.FromResult(RenderCardBody(context))
        );

        // Assert
        var repeater = html.QuerySelector("ui-sa-repeater")!;
        await Assert.That(repeater.HasAttribute("disabled")).IsTrue();
        await Assert.That(html.QuerySelector("ui-sa-repeater-add button")?.HasAttribute("disabled")).IsTrue();
        await Assert.That(html.QuerySelector("ui-sa-repeater-remove button")?.HasAttribute("disabled")).IsTrue();
    }

    [Test]
    public async Task ProcessAsync_EmptyCollection_ShowsEmptyState()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateRepeater(context, new PricingModel { Options = [] });
        sut.EmptyText = "No pricing options yet.";

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            _ => Task.FromResult(RenderCardBody(context))
        );

        // Assert
        var empty = html.QuerySelector("ui-sa-repeater-empty");
        await Assert.That(empty).IsNotNull();
        await Assert.That(empty!.HasAttribute("hidden")).IsFalse();
        await Assert.That(empty.TextContent.Trim()).IsEqualTo("No pricing options yet.");
    }

    [Test]
    public async Task ProcessAsync_NewItem_UsesSuppliedDefaultInTemplate()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateRepeater(context, new PricingModel());
        sut.NewItem = new OptionItem { Currency = "NZD", Amount = 75m };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            _ => Task.FromResult(RenderCardBody(context))
        );

        // Assert
        var template = html.QuerySelector("template") as IHtmlTemplateElement;
        await Assert.That(template).IsNotNull();
        await Assert.That(template!.Content.ToHtml()).Contains("Options[__index__].Currency=NZD");
        await Assert.That(template.Content.ToHtml()).Contains("Amount=75");
    }

    [Test]
    public async Task ProcessAsync_ItemPartial_RendersPartialForItemsAndTemplate()
    {
        // Arrange
        using var context = new RenderingContext();
        var viewEngine = new StubViewEngine("_OptionRow");
        var sut = CreateRepeater(context, new PricingModel(), viewEngine);
        sut.ItemPartial = "_OptionRow";
        sut.NewItem = new OptionItem { Currency = "GBP", Amount = 40m };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var items = html.QuerySelectorAll("ui-sa-repeater-items > ui-sa-repeater-item");
        await Assert.That(items.Length).IsEqualTo(2);
        await Assert.That(items[0].InnerHtml).Contains("partial:Options[0]:AUD");
        await Assert.That(items[1].InnerHtml).Contains("partial:Options[1]:USD");
        var template = (IHtmlTemplateElement)html.QuerySelector("template")!;
        await Assert.That(template.Content.ToHtml()).Contains("partial:Options[__index__]:GBP");
    }

    [Test]
    public async Task ProcessAsync_MissingFor_ThrowsInvalidOperationException()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new RepeaterTagHelper(context.Generator, context.Icons, new StubViewEngine())
        {
            ViewContext = context.ViewContext,
        };

        // Act & Assert
        await Assert
            .That(async () => await TagHelperRenderer.RenderAsync(sut))
            .Throws<InvalidOperationException>();
    }

    [Test]
    public async Task ProcessAsync_ForBoundToScalar_ThrowsInvalidOperationException()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new RepeaterTagHelper(context.Generator, context.Icons, new StubViewEngine())
        {
            ViewContext = context.ViewContext,
            For = new ModelExpression(
                "Title",
                context.Metadata.GetModelExplorerForType(typeof(string), "hello")
            ),
        };

        // Act & Assert
        await Assert
            .That(async () => await TagHelperRenderer.RenderAsync(sut))
            .Throws<InvalidOperationException>();
    }

    [Test]
    public async Task ProcessAsync_TableLayoutWithoutColumns_ThrowsInvalidOperationException()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateRepeater(context, new PricingModel());
        sut.Layout = RepeaterLayout.Table;

        // Act & Assert
        await Assert
            .That(async () =>
                await TagHelperRenderer.RenderAsync(
                    sut,
                    _ => Task.FromResult("<div>Not a column</div>")
                )
            )
            .Throws<InvalidOperationException>();
    }

    [Test]
    public async Task ProcessAsync_TableLayoutWithStrayContent_ThrowsInvalidOperationException()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateRepeater(context, new PricingModel());
        sut.Layout = RepeaterLayout.Table;

        // Act & Assert
        await Assert
            .That(async () =>
                await TagHelperRenderer.RenderAsync(
                    sut,
                    async parent =>
                        await RenderOptionColumnsAsync(context, parent) + "<p>Stray content</p>"
                )
            )
            .Throws<InvalidOperationException>();
    }

    [Test]
    [Arguments(RepeaterLayout.Cards)]
    [Arguments(RepeaterLayout.Stacked)]
    public async Task ProcessAsync_NonTableLayoutWithColumns_ThrowsInvalidOperationException(
        RepeaterLayout layout
    )
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateRepeater(context, new PricingModel());
        sut.Layout = layout;

        // Act & Assert
        await Assert
            .That(async () =>
                await TagHelperRenderer.RenderAsync(
                    sut,
                    parent => RenderOptionColumnsAsync(context, parent)
                )
            )
            .Throws<InvalidOperationException>();
    }

    [Test]
    public async Task ProcessAsync_ItemPartialWithTableLayout_ThrowsInvalidOperationException()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateRepeater(context, new PricingModel(), new StubViewEngine("_OptionRow"));
        sut.ItemPartial = "_OptionRow";
        sut.Layout = RepeaterLayout.Table;

        // Act & Assert
        await Assert
            .That(async () => await TagHelperRenderer.RenderAsync(sut))
            .Throws<InvalidOperationException>();
    }

    [Test]
    public async Task ProcessAsync_MissingItemPartial_ThrowsInvalidOperationException()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateRepeater(context, new PricingModel(), new StubViewEngine());
        sut.ItemPartial = "_DoesNotExist";

        // Act & Assert
        await Assert
            .That(async () => await TagHelperRenderer.RenderAsync(sut))
            .Throws<InvalidOperationException>();
    }

    private static RepeaterTagHelper CreateRepeater(
        RenderingContext context,
        PricingModel model,
        ICompositeViewEngine? viewEngine = null
    )
    {
        var explorer = context
            .Metadata.GetModelExplorerForType(typeof(PricingModel), model)
            .GetExplorerForProperty(nameof(PricingModel.Options));

        return new RepeaterTagHelper(
            context.Generator,
            context.Icons,
            viewEngine ?? new StubViewEngine()
        )
        {
            ViewContext = context.ViewContext,
            For = new ModelExpression(nameof(PricingModel.Options), explorer),
        };
    }

    private static async Task<string> RenderOptionColumnsAsync(
        RenderingContext context,
        TagHelperContext parent
    )
    {
        var currencyColumn = new RepeaterColumnTagHelper { Title = "Currency" };
        var amountColumn = new RepeaterColumnTagHelper
        {
            Title = "Amount",
            Align = RepeaterColumnAlign.End,
        };

        var html = CreateHtmlHelper(context);

        var currencyHtml = await TagHelperRenderer.RenderChildAsync(
            currencyColumn,
            parent,
            _ =>
            {
                var item = html.RepeaterItem<OptionItem>();
                var prefix = context.ViewContext.ViewData.TemplateInfo.HtmlFieldPrefix;

                return Task.FromResult($"<span>{prefix}.Currency={item.Currency}</span>");
            }
        );

        var amountHtml = await TagHelperRenderer.RenderChildAsync(
            amountColumn,
            parent,
            _ =>
            {
                var item = html.RepeaterItem<OptionItem>();
                var prefix = context.ViewContext.ViewData.TemplateInfo.HtmlFieldPrefix;

                return Task.FromResult($"<span>{prefix}.Amount={item.Amount}</span>");
            }
        );

        return currencyHtml + amountHtml;
    }

    private static string RenderCardBody(RenderingContext context)
    {
        var item = CreateHtmlHelper(context).RepeaterItem<OptionItem>();
        var prefix = context.ViewContext.ViewData.TemplateInfo.HtmlFieldPrefix;

        return $"<div>{prefix}.Currency={item.Currency};Amount={item.Amount}</div>";
    }

    private static IHtmlHelper CreateHtmlHelper(RenderingContext context)
    {
        var html = context.ViewContext.HttpContext.RequestServices.GetRequiredService<IHtmlHelper>();
        ((IViewContextAware)html).Contextualize(context.ViewContext);

        return html;
    }

    private sealed class PricingModel
    {
        [Length(1, 6)]
        public List<OptionItem> Options { get; set; } =
        [
            new() { Currency = "AUD", Amount = 55m },
            new() { Currency = "USD", Amount = 120m },
        ];
    }

    private sealed class OptionItem
    {
        public string Currency { get; set; } = "";

        public decimal Amount { get; set; }
    }

    private sealed class StubViewEngine(params string[] knownViews) : ICompositeViewEngine
    {
        public IReadOnlyList<IViewEngine> ViewEngines => [];

        public ViewEngineResult FindView(
            ActionContext context,
            string viewName,
            bool isMainPage
        ) =>
            knownViews.Contains(viewName, StringComparer.Ordinal)
                ? ViewEngineResult.Found(viewName, new StubView())
                : ViewEngineResult.NotFound(viewName, [viewName]);

        public ViewEngineResult GetView(
            string? executingFilePath,
            string viewPath,
            bool isMainPage
        ) => ViewEngineResult.NotFound(viewPath, [viewPath]);
    }

    private sealed class StubView : IView
    {
        public string Path => "_OptionRow";

        public Task RenderAsync(ViewContext context)
        {
            var item = (OptionItem)context.ViewData.Model!;
            var prefix = context.ViewData.TemplateInfo.HtmlFieldPrefix;

            return context.Writer.WriteAsync($"<span>partial:{prefix}:{item.Currency}</span>");
        }
    }
}
