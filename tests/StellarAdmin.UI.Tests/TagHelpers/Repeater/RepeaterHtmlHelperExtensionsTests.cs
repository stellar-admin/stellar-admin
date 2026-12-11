using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.DependencyInjection;
using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Repeater;

public class RepeaterHtmlHelperExtensionsTests
{
    [Test]
    public async Task RepeaterItem_InsideRepeater_ReturnsCurrentItem()
    {
        // Arrange
        using var context = new RenderingContext();
        var expected = new SampleItem { Name = "Checked bag" };
        var model = new ContainerModel { Items = [expected] };
        var html = CreateHtmlHelper(context);
        var sut = CreateRepeater(context, model);
        SampleItem? observed = null;

        // Act
        await TagHelperRenderer.RenderAsync(
            sut,
            _ =>
            {
                var current = html.RepeaterItem<SampleItem>();
                if (ReferenceEquals(current, expected))
                {
                    observed = current;
                }

                return Task.FromResult($"<span>{current.Name}</span>");
            }
        );

        // Assert
        await Assert.That(observed).IsSameReferenceAs(expected);
    }

    [Test]
    public async Task RepeaterItem_OutsideRepeater_ThrowsInvalidOperationException()
    {
        // Arrange
        using var context = new RenderingContext();
        var html = CreateHtmlHelper(context);

        // Act & Assert
        await Assert
            .That(() => html.RepeaterItem<SampleItem>())
            .Throws<InvalidOperationException>();
    }

    [Test]
    public async Task RepeaterItem_MismatchedType_ThrowsInvalidOperationException()
    {
        // Arrange
        using var context = new RenderingContext();
        var model = new ContainerModel { Items = [new SampleItem { Name = "Checked bag" }] };
        var html = CreateHtmlHelper(context);
        var sut = CreateRepeater(context, model);

        // Act & Assert
        await Assert
            .That(async () =>
                await TagHelperRenderer.RenderAsync(
                    sut,
                    _ =>
                    {
                        html.RepeaterItem<OtherItem>();

                        return Task.FromResult("");
                    }
                )
            )
            .Throws<InvalidOperationException>();
    }

    private static IHtmlHelper CreateHtmlHelper(RenderingContext context)
    {
        var html = context.ViewContext.HttpContext.RequestServices.GetRequiredService<IHtmlHelper>();
        ((IViewContextAware)html).Contextualize(context.ViewContext);

        return html;
    }

    private static RepeaterTagHelper CreateRepeater(
        RenderingContext context,
        ContainerModel model
    )
    {
        var explorer = context
            .Metadata.GetModelExplorerForType(typeof(ContainerModel), model)
            .GetExplorerForProperty(nameof(ContainerModel.Items));

        return new RepeaterTagHelper(context.Generator, context.Icons, new EmptyViewEngine())
        {
            ViewContext = context.ViewContext,
            For = new ModelExpression(nameof(ContainerModel.Items), explorer),
        };
    }

    private sealed class ContainerModel
    {
        public List<SampleItem> Items { get; set; } = [];
    }

    private sealed class SampleItem
    {
        public string Name { get; set; } = "";
    }

    private sealed class OtherItem
    {
        public int Value { get; set; }
    }

    private sealed class EmptyViewEngine : ICompositeViewEngine
    {
        public IReadOnlyList<IViewEngine> ViewEngines => [];

        public ViewEngineResult FindView(
            ActionContext context,
            string viewName,
            bool isMainPage
        ) => ViewEngineResult.NotFound(viewName, [viewName]);

        public ViewEngineResult GetView(
            string? executingFilePath,
            string viewPath,
            bool isMainPage
        ) => ViewEngineResult.NotFound(viewPath, [viewPath]);
    }
}
