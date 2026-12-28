using System.Collections.Concurrent;
using System.Linq.Expressions;
using System.Reflection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using StellarAdmin.Areas.StellarAdmin.ViewModels.Internal;
using StellarAdmin.Widgets;

namespace StellarAdmin.Areas.StellarAdmin.Controllers;

internal sealed partial class ResourceController<TResource>
{
    // The pages a widget's request names, besides the index
    private const string WidgetPageCreate = "create";
    private const string WidgetPageEdit = "edit";
    private const string WidgetPageView = "view";

    // A widget's content, loaded after its page has rendered or again when it refreshes. The page is the view, create
    // or edit page, or the index without one.
    [HttpGet]
    public async Task<IActionResult> Widget(
        [FromRoute] string? id,
        [FromQuery] string? page,
        CancellationToken cancellationToken
    )
    {
        var configured = page switch
        {
            null => _resourceOptions.Index.Widgets,
            WidgetPageView when HasViewPage => _resourceOptions.View!.Widgets,
            WidgetPageCreate when HasCreatePage => _resourceOptions.Create!.Widgets,
            WidgetPageEdit when HasEditPage => _resourceOptions.Edit!.Widgets,
            _ => null,
        };
        if (configured is null)
        {
            return NotFound();
        }

        return await widgets.LoadAsync(
            this,
            configured,
            GetWidgetPage(page),
            id,
            (name, parameters) => CreateWidgetUrl(page, name, parameters),
            cancellationToken
        );
    }

    // Names the page in its widgets' protected parameters, so one page's parameters are refused by another's widget
    private string GetWidgetPage(string? page) =>
        $"{ControllerContext.ActionDescriptor.ControllerName}/{page ?? "index"}";

    private string CreateWidgetUrl(string? page, string name, string? parameters) =>
        Url.Action(
            nameof(Widget),
            new
            {
                id = name,
                page,
                p = parameters,
            }
        )!;

    // The page's widgets by placement. An index request that doesn't render them still has their placements, since
    // the search box it renders replaces them on a search.
    private async Task<PageWidgetsViewModel> RenderWidgetsAsync(
        IReadOnlyList<WidgetOptions> configured,
        Func<WidgetContext> createContext,
        string? page,
        CancellationToken cancellationToken,
        bool render = true
    )
    {
        if (configured.Count == 0)
        {
            return PageWidgetsViewModel.Empty;
        }

        var context = render ? createContext() : null;

        return new(
            await RenderAsync(WidgetPlacement.Top),
            await RenderAsync(WidgetPlacement.Aside),
            await RenderAsync(WidgetPlacement.Bottom)
        );

        async Task<IReadOnlyList<WidgetViewModel>?> RenderAsync(WidgetPlacement placement)
        {
            var placed = configured.Where(widget => widget.Placement == placement).ToArray();

            if (placed.Length == 0)
            {
                return null;
            }

            return !render
                ? []
                : await widgets.RenderAsync(
                    placed,
                    context!,
                    GetWidgetPage(page),
                    (name, parameters) => CreateWidgetUrl(page, name, parameters),
                    cancellationToken
                );
        }
    }

    // The context of a create page's widgets, whose type is closed over the page's model
    private WidgetContext CreateCreateWidgetContext(Type modelType) =>
        modelType == typeof(TResource)
            ? new CreateWidgetContext<TResource>(HttpContext)
            : WidgetContextFactories.CreateCreate(modelType, HttpContext);

    // The context of a view or edit page's widgets, whose type is closed over the page's model
    private WidgetContext CreateRecordWidgetContext(Type modelType, string id, object resource) =>
        modelType == typeof(TResource)
            ? new RecordWidgetContext<TResource>(HttpContext, id, (TResource)resource)
            : WidgetContextFactories.CreateRecord(modelType, HttpContext, id, resource);
}

internal static class WidgetContextFactories
{
    private static readonly ConcurrentDictionary<Type, Func<HttpContext, WidgetContext>> CreateCache = new();
    private static readonly ConcurrentDictionary<
        Type,
        Func<HttpContext, string, object, WidgetContext>
    > RecordCache = new();

    public static WidgetContext CreateCreate(Type modelType, HttpContext httpContext) =>
        CreateCache.GetOrAdd(modelType, CompileCreate)(httpContext);

    public static WidgetContext CreateRecord(
        Type modelType,
        HttpContext httpContext,
        string id,
        object resource
    ) => RecordCache.GetOrAdd(modelType, CompileRecord)(httpContext, id, resource);

    private static Func<HttpContext, WidgetContext> CompileCreate(Type modelType)
    {
        var ctor = typeof(CreateWidgetContext<>)
            .MakeGenericType(modelType)
            .GetConstructor(
                BindingFlags.Instance | BindingFlags.NonPublic,
                null,
                [typeof(HttpContext)],
                null
            )!;
        var httpContext = Expression.Parameter(typeof(HttpContext), "httpContext");
        var body = Expression.Convert(Expression.New(ctor, httpContext), typeof(WidgetContext));

        return Expression.Lambda<Func<HttpContext, WidgetContext>>(body, httpContext).Compile();
    }

    private static Func<HttpContext, string, object, WidgetContext> CompileRecord(Type modelType)
    {
        var ctor = typeof(RecordWidgetContext<>)
            .MakeGenericType(modelType)
            .GetConstructor(
                BindingFlags.Instance | BindingFlags.NonPublic,
                null,
                [typeof(HttpContext), typeof(string), modelType],
                null
            )!;
        var httpContext = Expression.Parameter(typeof(HttpContext), "httpContext");
        var id = Expression.Parameter(typeof(string), "id");
        var resource = Expression.Parameter(typeof(object), "resource");
        var body = Expression.Convert(
            Expression.New(ctor, httpContext, id, Expression.Convert(resource, modelType)),
            typeof(WidgetContext)
        );

        return Expression
            .Lambda<Func<HttpContext, string, object, WidgetContext>>(
                body,
                httpContext,
                id,
                resource
            )
            .Compile();
    }
}
