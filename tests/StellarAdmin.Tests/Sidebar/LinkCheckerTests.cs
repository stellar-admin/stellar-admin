using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using StellarAdmin.Sidebar;

namespace StellarAdmin.Tests.Sidebar;

public class LinkCheckerTests
{
    [Test]
    public async Task FindProblem_WhenActionExistsCaseInsensitively_ReturnsNull()
    {
        // Arrange
        var provider = new FakeActionDescriptorCollectionProvider(
            version: 1,
            CreateActionDescriptor(controller: "Orders", action: "Index", area: "StellarAdmin")
        );
        var checker = CreateChecker(provider);
        var url = new FakeUrlHelper(actionUrl: "/admin/orders");
        var item = new SidebarActionLinkItem("Orders", "orders", "index", "stellaradmin");

        // Act
        var problem = checker.FindProblem(url, item);

        // Assert
        await Assert.That(problem).IsNull();
    }

    [Test]
    public async Task FindProblem_WhenActionIsOutsideAreaAndAreaIsNull_ReturnsNull()
    {
        // Arrange
        var provider = new FakeActionDescriptorCollectionProvider(
            version: 1,
            CreateActionDescriptor(controller: "Home", action: "Index", area: null)
        );
        var checker = CreateChecker(provider);
        var url = new FakeUrlHelper(actionUrl: "/");
        var item = new SidebarActionLinkItem("Home", "Home", "Index", area: null);

        // Act
        var problem = checker.FindProblem(url, item);

        // Assert
        await Assert.That(problem).IsNull();
    }

    [Test]
    public async Task FindProblem_WhenActionDoesNotExist_ReturnsProblemAndSkipsUrlGeneration()
    {
        // Arrange
        var provider = new FakeActionDescriptorCollectionProvider(
            version: 1,
            CreateActionDescriptor(controller: "Home", action: "Index", area: null)
        );
        var checker = CreateChecker(provider);
        var url = new FakeUrlHelper(actionUrl: "/");
        var item = new SidebarActionLinkItem("Missing", "Reports", "Index", "Admin");

        // Act
        var problem = checker.FindProblem(url, item);

        // Assert
        await Assert.That(problem).IsEqualTo("No action Reports.Index in area Admin");
        await Assert.That(url.ActionCalls).IsEqualTo(0);
    }

    [Test]
    public async Task FindProblem_WhenActionDescriptorExistsButUrlGenerationReturnsNull_ReturnsProblem()
    {
        // Arrange
        var provider = new FakeActionDescriptorCollectionProvider(
            version: 1,
            CreateActionDescriptor(controller: "Orders", action: "Details", area: "Admin")
        );
        var checker = CreateChecker(provider);
        var url = new FakeUrlHelper(actionUrl: null);
        var item = new SidebarActionLinkItem("Details", "Orders", "Details", "Admin");

        // Act
        var problem = checker.FindProblem(url, item);

        // Assert
        await Assert.That(problem).IsEqualTo("No action Orders.Details in area Admin");
        await Assert.That(url.ActionCalls).IsEqualTo(1);
    }

    [Test]
    public async Task FindProblem_WhenPageExists_ReturnsNull()
    {
        // Arrange
        var provider = new FakeActionDescriptorCollectionProvider(
            version: 1,
            CreatePageDescriptor(page: "/Reports/Summary", area: "Admin")
        );
        var checker = CreateChecker(provider);
        var url = new FakeUrlHelper(pageUrl: "/Admin/Reports/Summary");
        var item = new SidebarPageLinkItem("Summary", "/reports/summary", "admin");

        // Act
        var problem = checker.FindProblem(url, item);

        // Assert
        await Assert.That(problem).IsNull();
    }

    [Test]
    public async Task FindProblem_WhenActionDescriptorVersionChanges_RebuildsIndex()
    {
        // Arrange
        var provider = new FakeActionDescriptorCollectionProvider(
            version: 1,
            CreateActionDescriptor(controller: "Home", action: "Index", area: null)
        );
        var checker = CreateChecker(provider);
        var url = new FakeUrlHelper(actionUrl: "/reports");
        var item = new SidebarActionLinkItem("Reports", "Reports", "Index", area: null);

        var initialProblem = checker.FindProblem(url, item);

        // Act
        provider.Update(
            version: 2,
            CreateActionDescriptor(controller: "Reports", action: "Index", area: null)
        );
        var updatedProblem = checker.FindProblem(url, item);

        // Assert
        await Assert.That(initialProblem).IsEqualTo("No action Reports.Index");
        await Assert.That(updatedProblem).IsNull();
    }

    [Test]
    public async Task FindProblem_WhenUserMenuPageMissing_ReturnsProblem()
    {
        // Arrange
        var provider = new FakeActionDescriptorCollectionProvider(version: 1);
        var checker = CreateChecker(provider);
        var url = new FakeUrlHelper(pageUrl: "/Account/Manage");
        var item = UserMenuItem.Page("Account", "/Account/Manage", "Identity");

        // Act
        var problem = checker.FindProblem(url, item);

        // Assert
        await Assert.That(problem).IsEqualTo("No page /Account/Manage in area Identity");
        await Assert.That(url.RouteUrlCalls).IsEqualTo(0);
    }

    private static LinkChecker CreateChecker(IActionDescriptorCollectionProvider provider) =>
        new(provider, new FakeHostEnvironment(), NullLogger<LinkChecker>.Instance);

    private static ActionDescriptor CreateActionDescriptor(
        string controller,
        string action,
        string? area
    )
    {
        var descriptor = new ActionDescriptor
        {
            RouteValues = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
            {
                ["controller"] = controller,
                ["action"] = action,
            },
        };
        if (area is not null)
        {
            descriptor.RouteValues["area"] = area;
        }

        return descriptor;
    }

    private static ActionDescriptor CreatePageDescriptor(string page, string? area)
    {
        var descriptor = new ActionDescriptor
        {
            RouteValues = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
            {
                ["page"] = page,
            },
        };
        if (area is not null)
        {
            descriptor.RouteValues["area"] = area;
        }

        return descriptor;
    }

    private sealed class FakeActionDescriptorCollectionProvider : IActionDescriptorCollectionProvider
    {
        public ActionDescriptorCollection ActionDescriptors { get; private set; }

        public FakeActionDescriptorCollectionProvider(
            int version,
            params ActionDescriptor[] descriptors
        )
        {
            ActionDescriptors = new ActionDescriptorCollection(descriptors, version);
        }

        public void Update(int version, params ActionDescriptor[] descriptors)
        {
            ActionDescriptors = new ActionDescriptorCollection(descriptors, version);
        }
    }

    private sealed class FakeUrlHelper(string? actionUrl = null, string? pageUrl = null)
        : IUrlHelper
    {
        public ActionContext ActionContext { get; } =
            new(new DefaultHttpContext(), new RouteData(), new ActionDescriptor());

        public int ActionCalls { get; private set; }

        public int RouteUrlCalls { get; private set; }

        public string? Action(UrlActionContext actionContext)
        {
            ActionCalls++;
            return actionUrl;
        }

        public string? Content(string? contentPath) => contentPath;

        public bool IsLocalUrl(string? url) => true;

        public string? Link(string? routeName, object? values) => null;

        public string? RouteUrl(UrlRouteContext routeContext)
        {
            RouteUrlCalls++;
            return pageUrl;
        }
    }

    private sealed class FakeHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;

        public string ApplicationName { get; set; } = "Test";

        public string ContentRootPath { get; set; } = "";

        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
