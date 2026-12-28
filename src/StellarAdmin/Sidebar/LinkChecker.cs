using System.Collections.Concurrent;
using System.Collections.Frozen;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace StellarAdmin.Sidebar;

// Finds sidebar links and user menu items whose page or action doesn't exist. Development shows them as errors;
// elsewhere they are hidden, and each is logged once. The URL alone can't tell: with a conventional route, a missing
// page still gets one (/?page=%2FMissing).
internal sealed class LinkChecker(
    IActionDescriptorCollectionProvider actions,
    IHostEnvironment environment,
    ILogger<LinkChecker> logger
)
{
    private readonly ConcurrentDictionary<string, byte> _logged = new();
    private volatile ActionIndex? _index;

    public bool ShowsProblems => environment.IsDevelopment();

    public string? FindProblem(IUrlHelper url, SidebarLinkItemBase item) =>
        item switch
        {
            SidebarActionLinkItem actionItem => ActionProblem(
                url,
                actionItem.Label,
                actionItem.Action,
                actionItem.Controller,
                actionItem.Area
            ),
            SidebarPageLinkItem pageItem => PageProblem(
                url,
                pageItem.Label,
                pageItem.Page,
                pageItem.Area
            ),
            _ => null,
        };

    public string? FindProblem(IUrlHelper url, UserMenuItem item) =>
        item switch
        {
            ActionUserMenuItem actionItem => ActionProblem(
                url,
                actionItem.Text,
                actionItem.ActionName,
                actionItem.ControllerName,
                actionItem.Area
            ),
            PageUserMenuItem pageItem => PageProblem(
                url,
                pageItem.Text,
                pageItem.PageName,
                pageItem.Area
            ),
            _ => null,
        };

    private string? ActionProblem(
        IUrlHelper url,
        string text,
        string action,
        string controller,
        string? area
    ) =>
        GetIndex().Actions.Contains(new ActionKey(area ?? "", controller, action))
        && url.Action(action, controller, new { area = area ?? "" }) is not null
            ? null
            : Report(text, $"No action {controller}.{action}{InArea(area)}");

    private string? PageProblem(IUrlHelper url, string text, string page, string? area) =>
        GetIndex().Pages.Contains(new PageKey(area ?? "", page))
        && url.Page(page, new { area = area ?? "" }) is not null
            ? null
            : Report(text, $"No page {page}{InArea(area)}");

    private ActionIndex GetIndex()
    {
        var descriptors = actions.ActionDescriptors;
        var index = _index;
        if (index is not null && index.Version == descriptors.Version)
        {
            return index;
        }

        var actionKeys = new HashSet<ActionKey>();
        var pageKeys = new HashSet<PageKey>();
        foreach (var descriptor in descriptors.Items)
        {
            var area = GetRouteValue(descriptor, "area");
            actionKeys.Add(
                new ActionKey(
                    area,
                    GetRouteValue(descriptor, "controller"),
                    GetRouteValue(descriptor, "action")
                )
            );
            pageKeys.Add(new PageKey(area, GetRouteValue(descriptor, "page")));
        }

        index = new ActionIndex(
            descriptors.Version,
            actionKeys.ToFrozenSet(),
            pageKeys.ToFrozenSet()
        );
        _index = index;
        return index;
    }

    private string Report(string text, string problem)
    {
        if (_logged.TryAdd($"{text}\n{problem}", 0))
        {
            logger.LogWarning("The admin panel link {Text} has no URL: {Problem}", text, problem);
        }

        return problem;
    }

    private static string GetRouteValue(ActionDescriptor descriptor, string key) =>
        descriptor.RouteValues.TryGetValue(key, out var value) ? value ?? "" : "";

    private static string InArea(string? area) =>
        string.IsNullOrEmpty(area) ? "" : $" in area {area}";

    private sealed class ActionIndex(
        int version,
        FrozenSet<ActionKey> actions,
        FrozenSet<PageKey> pages
    )
    {
        public int Version { get; } = version;

        public FrozenSet<ActionKey> Actions { get; } = actions;

        public FrozenSet<PageKey> Pages { get; } = pages;
    }

    private readonly struct ActionKey(string area, string controller, string action)
        : IEquatable<ActionKey>
    {
        public string Area { get; } = area;

        public string Controller { get; } = controller;

        public string Action { get; } = action;

        public bool Equals(ActionKey other) =>
            string.Equals(Area, other.Area, StringComparison.OrdinalIgnoreCase)
            && string.Equals(Controller, other.Controller, StringComparison.OrdinalIgnoreCase)
            && string.Equals(Action, other.Action, StringComparison.OrdinalIgnoreCase);

        public override bool Equals(object? obj) => obj is ActionKey other && Equals(other);

        public override int GetHashCode() =>
            HashCode.Combine(
                StringComparer.OrdinalIgnoreCase.GetHashCode(Area),
                StringComparer.OrdinalIgnoreCase.GetHashCode(Controller),
                StringComparer.OrdinalIgnoreCase.GetHashCode(Action)
            );
    }

    private readonly struct PageKey(string area, string page) : IEquatable<PageKey>
    {
        public string Area { get; } = area;

        public string Page { get; } = page;

        public bool Equals(PageKey other) =>
            string.Equals(Area, other.Area, StringComparison.OrdinalIgnoreCase)
            && string.Equals(Page, other.Page, StringComparison.OrdinalIgnoreCase);

        public override bool Equals(object? obj) => obj is PageKey other && Equals(other);

        public override int GetHashCode() =>
            HashCode.Combine(
                StringComparer.OrdinalIgnoreCase.GetHashCode(Area),
                StringComparer.OrdinalIgnoreCase.GetHashCode(Page)
            );
    }
}
