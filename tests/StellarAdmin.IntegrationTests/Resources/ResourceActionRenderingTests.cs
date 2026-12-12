using System.Net;
using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using StellarAdmin.IntegrationTests.Fixtures;
using StellarAdmin.IntegrationTests.Infrastructure;
using StellarAdmin.Resources;
using StellarAdmin.Testing;

namespace StellarAdmin.IntegrationTests.Resources;

public class ResourceActionRenderingTests
{
    [Test]
    public async Task IndexHeader_RendersAutoAndInlineAsButtons_AndOverflowInMenu()
    {
        // Arrange
        await using var sut = await StellarAdminTestHost.CreateAsync(
            new ProductState([]),
            resource =>
            {
                resource.Actions(actions =>
                {
                    actions.AddAction<NoOpResourceHandler>(
                        "sync",
                        action =>
                        {
                            action.Label = "Sync now";
                            action.Icon = "refresh-cw";
                            action.Display = ResourceActionDisplay.Auto;
                        }
                    );
                    actions.AddAction<NoOpResourceHandler>(
                        "purge",
                        action =>
                        {
                            action.Label = "Purge cache";
                            action.Destructive = true;
                            action.Display = ResourceActionDisplay.Inline;
                            action.Confirm(confirm =>
                            {
                                confirm.Title = "Purge cache?";
                                confirm.Message = "All cached entries will be cleared.";
                                confirm.ConfirmLabel = "Purge";
                            });
                        }
                    );
                    actions.AddAction<ReasonInput, NoOpResourceInputHandler>(
                        "export",
                        action =>
                        {
                            action.Label = "Export";
                            action.Display = ResourceActionDisplay.Overflow;
                            action.Form(form => form.Fields(fields => fields.Add(m => m.Reason)));
                        }
                    );
                    actions.AddAction<NoOpResourceHandler>(
                        "create-only",
                        action => action.Placement = ResourceActionPlacement.Create
                    );
                });
            }
        );
        using var client = sut.CreateClient();

        // Act
        var html = await client.GetStringAsync("/stellaradmin/products");
        var document = await new HtmlParser().ParseDocumentAsync(html);
        var headerActions = document.QuerySelector("[data-slot='page-header-actions']");

        // Assert
        await Assert.That(headerActions).IsNotNull();

        var syncForm = headerActions!.QuerySelector("form[data-action-name='sync']");
        await Assert.That(syncForm).IsNotNull();
        await Assert.That(syncForm!.GetAttribute("data-resource-action")).IsEqualTo("immediate");
        await Assert
            .That(syncForm.GetAttribute("action"))
            .Contains("/stellaradmin/products/action/sync");
        await Assert.That(syncForm.GetAttribute("action")).Contains("origin=index");
        await Assert.That(syncForm.QuerySelector("input[name='__RequestVerificationToken']")).IsNotNull();

        var purgeForm = headerActions.QuerySelector("form[data-action-name='purge']");
        await Assert.That(purgeForm).IsNotNull();
        await Assert.That(purgeForm!.GetAttribute("data-resource-action")).IsEqualTo("confirm");
        await Assert.That(purgeForm.GetAttribute("data-action-title")).IsEqualTo("Purge cache?");
        await Assert
            .That(purgeForm.GetAttribute("data-action-message"))
            .IsEqualTo("All cached entries will be cleared.");
        await Assert.That(purgeForm.GetAttribute("data-action-confirm-label")).IsEqualTo("Purge");
        await Assert.That(purgeForm.GetAttribute("data-action-destructive")).IsEqualTo("true");
        await Assert
            .That(purgeForm.QuerySelector("button")!.ClassList.Contains("sa-button-variant-outline-destructive"))
            .IsTrue();

        var overflowTrigger = headerActions.QuerySelector("[data-page-actions-overflow]");
        await Assert.That(overflowTrigger).IsNotNull();
        var exportTrigger = headerActions.QuerySelector(
            "ui-menu-content [data-action-name='export']"
        );
        await Assert.That(exportTrigger).IsNotNull();
        await Assert
            .That(exportTrigger!.GetAttribute("data-action-open"))
            .Contains("/stellaradmin/products/action/export");

        await Assert
            .That(headerActions.QuerySelector("[data-action-name='create-only']"))
            .IsNull();
        await Assert.That(document.GetElementById("--action-confirmation-dialog")).IsNotNull();
        await Assert.That(document.GetElementById("--action-form-dialog")).IsNotNull();
    }

    [Test]
    public async Task IndexPage_WithOnlyImmediateActions_OmitsConfirmAndFormDialogs()
    {
        // Arrange
        await using var sut = await StellarAdminTestHost.CreateAsync(
            new ProductState([]),
            resource =>
                resource.Actions(actions => actions.AddAction<NoOpResourceHandler>("refresh"))
        );
        using var client = sut.CreateClient();

        // Act
        var html = await client.GetStringAsync("/stellaradmin/products");
        var document = await new HtmlParser().ParseDocumentAsync(html);

        // Assert
        await Assert.That(document.GetElementById("--action-confirmation-dialog")).IsNull();
        await Assert.That(document.GetElementById("--action-form-dialog")).IsNull();
    }

    [Test]
    public async Task IndexTable_RendersInlineButtonsAndOverflowMenu_AndFiltersByVisibleWhen()
    {
        // Arrange
        var state = new ProductState(
            [new(1, "Expensive Watch", 250m), new(2, "Cheap Pen", 5m)]
        );
        await using var sut = await StellarAdminTestHost.CreateAsync(
            state,
            resource =>
            {
                resource.UseKey(product => product.Id);
                resource.Actions(actions =>
                {
                    actions.AddRecordAction<NoOpRecordHandler>(
                        "duplicate",
                        action =>
                        {
                            action.Label = "Duplicate";
                            action.Icon = "copy";
                            action.Display = ResourceActionDisplay.Inline;
                        }
                    );
                    actions.AddRecordAction<NoOpRecordHandler>(
                        "discount",
                        action =>
                        {
                            action.Label = "Apply discount";
                            action.Destructive = true;
                            action.Display = ResourceActionDisplay.Auto;
                            action.VisibleWhen(product => product.Price >= 100m);
                            action.Confirm();
                        }
                    );
                    actions.AddRecordAction<NoOpRecordHandler>(
                        "view-only",
                        action => action.Placement = RecordActionPlacement.View
                    );
                });
            }
        );
        using var client = sut.CreateClient();

        // Act
        var html = await client.GetStringAsync("/stellaradmin/products");
        var document = await new HtmlParser().ParseDocumentAsync(html);
        var rows = document.QuerySelectorAll("tbody tr");

        // Assert
        await Assert.That(rows.Length).IsEqualTo(2);

        // Row 1 (Expensive Watch): inline Duplicate + overflow Apply discount
        var row1 = rows[0];
        var row1Duplicate = row1.QuerySelector("form[data-action-name='duplicate']");
        await Assert.That(row1Duplicate).IsNotNull();
        await Assert.That(row1Duplicate!.Closest("ui-menu-content")).IsNull();
        await Assert.That(row1Duplicate.GetAttribute("action")).Contains("key=1");
        await Assert.That(row1.QuerySelector("[data-row-actions-overflow]")).IsNotNull();
        var row1Discount = row1.QuerySelector("ui-menu-content form[data-action-name='discount']");
        await Assert.That(row1Discount).IsNotNull();
        await Assert.That(row1Discount!.GetAttribute("action")).Contains("key=1");
        await Assert
            .That(row1Discount.QuerySelector("ui-menu-item")!.HasAttribute("destructive"))
            .IsTrue();
        await Assert.That(row1.QuerySelector("[data-action-name='view-only']")).IsNull();

        // Row 2 (Cheap Pen): inline Duplicate only; no overflow menu rendered
        var row2 = rows[1];
        await Assert.That(row2.QuerySelector("form[data-action-name='duplicate']")).IsNotNull();
        await Assert.That(row2.QuerySelector("[data-row-actions-overflow]")).IsNull();
        await Assert.That(row2.QuerySelector("[data-action-name='discount']")).IsNull();

        await Assert.That(document.GetElementById("--action-confirmation-dialog")).IsNotNull();
        await Assert.That(document.GetElementById("--action-form-dialog")).IsNull();
    }

    [Test]
    public async Task IndexTable_WhenRowActionsCustomActionsDisabled_OmitsRecordActions()
    {
        // Arrange
        var state = new ProductState([new(1, "Notebook", 12m)]);
        await using var sut = await StellarAdminTestHost.CreateAsync(
            state,
            resource =>
            {
                resource.UseKey(product => product.Id);
                resource.Index(index =>
                    index.AddTable(
                        "table",
                        table => table.RowActions(rowActions => rowActions.CustomActions = false)
                    )
                );
                resource.Actions(actions =>
                {
                    actions.AddAction<NoOpResourceHandler>("clear-cache");
                    actions.AddRecordAction<NoOpRecordHandler>(
                        "duplicate",
                        action => action.Display = ResourceActionDisplay.Inline
                    );
                });
            }
        );
        using var client = sut.CreateClient();

        // Act
        var html = await client.GetStringAsync("/stellaradmin/products");
        var document = await new HtmlParser().ParseDocumentAsync(html);

        // Assert
        await Assert
            .That(document.QuerySelector("[data-slot='page-header-actions'] [data-action-name='clear-cache']"))
            .IsNotNull();
        await Assert.That(document.QuerySelector("tbody [data-action-name='duplicate']")).IsNull();
    }

    [Test]
    public async Task IndexCards_RendersVisibleRecordActionsInCardMenu()
    {
        // Arrange
        var state = new ProductState(
            [new(1, "Expensive Watch", 250m), new(2, "Cheap Pen", 5m)]
        );
        await using var sut = await StellarAdminTestHost.CreateAsync(
            state,
            resource =>
            {
                resource.UseKey(product => product.Id);
                resource.Index(index => index.AddCards("cards"));
                resource.Actions(actions =>
                {
                    actions.AddRecordAction<NoOpRecordHandler>(
                        "archive",
                        action =>
                        {
                            action.Label = "Archive";
                            action.Destructive = true;
                            action.VisibleWhen(product => product.Price >= 100m);
                        }
                    );
                });
            }
        );
        using var client = sut.CreateClient();

        // Act
        var html = await client.GetStringAsync("/stellaradmin/products?layout=cards");
        var document = await new HtmlParser().ParseDocumentAsync(html);
        var card1 = document.QuerySelector(".sa-resource-card[data-key='1']");
        var card2 = document.QuerySelector(".sa-resource-card[data-key='2']");

        // Assert
        await Assert.That(card1).IsNotNull();
        await Assert.That(card2).IsNotNull();
        await Assert
            .That(card1!.QuerySelector("ui-menu-content form[data-action-name='archive']"))
            .IsNotNull();
        await Assert.That(card2!.QuerySelector("[data-action-name='archive']")).IsNull();
    }

    [Test]
    public async Task CreatePage_RendersOnlyCreateResourceActions()
    {
        // Arrange
        await using var sut = await StellarAdminTestHost.CreateAsync(
            new ProductState([]),
            resource =>
            {
                resource.UseKey(product => product.Id);
                resource.AllowCreate(create =>
                    create.Fields(fields => fields.Add(product => product.Name))
                );
                resource.Actions(actions =>
                {
                    actions.AddAction<NoOpResourceHandler>(
                        "import-template",
                        action => action.Placement = ResourceActionPlacement.Create
                    );
                    actions.AddAction<NoOpResourceHandler>(
                        "index-only",
                        action => action.Placement = ResourceActionPlacement.Index
                    );
                    actions.AddRecordAction<NoOpRecordHandler>("record-action");
                });
            }
        );
        using var client = sut.CreateClient();

        // Act
        var html = await client.GetStringAsync("/stellaradmin/products/create");
        var document = await new HtmlParser().ParseDocumentAsync(html);
        var headerActions = document.QuerySelector("[data-slot='page-header-actions']");

        // Assert
        await Assert.That(headerActions).IsNotNull();
        var importForm = headerActions!.QuerySelector("form[data-action-name='import-template']");
        await Assert.That(importForm).IsNotNull();
        await Assert.That(importForm!.GetAttribute("action")).Contains("origin=create");
        await Assert.That(headerActions.QuerySelector("[data-action-name='index-only']")).IsNull();
        await Assert
            .That(headerActions.QuerySelector("[data-action-name='record-action']"))
            .IsNull();
    }

    [Test]
    public async Task ViewPage_RendersPlacedResourceAndVisibleRecordActions()
    {
        // Arrange
        var state = new ProductState([new(1, "Expensive Watch", 250m), new(2, "Cheap Pen", 5m)]);
        await using var sut = await StellarAdminTestHost.CreateAsync(
            state,
            resource =>
            {
                resource.UseKey(product => product.Id);
                resource.AllowView(view => view.Fields(fields => fields.Add(product => product.Name)));
                resource.Actions(actions =>
                {
                    actions.AddAction<NoOpResourceHandler>(
                        "refresh-prices",
                        action => action.Placement = ResourceActionPlacement.View
                    );
                    actions.AddRecordAction<ReasonInput, NoOpRecordInputHandler>(
                        "archive",
                        action =>
                        {
                            action.Label = "Archive";
                            action.Destructive = true;
                            action.Display = ResourceActionDisplay.Overflow;
                            action.VisibleWhen(product => product.Price >= 100m);
                            action.Form(form => form.Fields(fields => fields.Add(m => m.Reason)));
                        }
                    );
                });
            }
        );
        using var client = sut.CreateClient();

        // Act
        var watchHtml = await client.GetStringAsync("/stellaradmin/products/view/1");
        var penHtml = await client.GetStringAsync("/stellaradmin/products/view/2");
        var parser = new HtmlParser();
        var watchDoc = await parser.ParseDocumentAsync(watchHtml);
        var penDoc = await parser.ParseDocumentAsync(penHtml);

        // Assert
        var watchHeader = watchDoc.QuerySelector("[data-slot='page-header-actions']")!;
        var refreshForm = watchHeader.QuerySelector("form[data-action-name='refresh-prices']");
        await Assert.That(refreshForm).IsNotNull();
        await Assert.That(refreshForm!.GetAttribute("action")).Contains("origin=view");
        var archiveTrigger = watchHeader.QuerySelector("ui-menu-content [data-action-name='archive']");
        await Assert.That(archiveTrigger).IsNotNull();
        await Assert.That(archiveTrigger!.GetAttribute("data-action-open")).Contains("key=1");
        await Assert.That(archiveTrigger.GetAttribute("data-action-open")).Contains("origin=view");
        await Assert.That(watchDoc.GetElementById("--action-form-dialog")).IsNotNull();

        var penHeader = penDoc.QuerySelector("[data-slot='page-header-actions']")!;
        await Assert.That(penHeader.QuerySelector("[data-action-name='refresh-prices']")).IsNotNull();
        await Assert.That(penHeader.QuerySelector("[data-action-name='archive']")).IsNull();
        await Assert.That(penDoc.GetElementById("--action-form-dialog")).IsNull();
    }

    [Test]
    public async Task EditPage_RendersPlacedResourceAndRecordActionsWithEditOrigin()
    {
        // Arrange
        var state = new ProductState([new(5, "Desk Lamp", 75m)]);
        await using var sut = await StellarAdminTestHost.CreateAsync(
            state,
            resource =>
            {
                resource.UseKey(product => product.Id);
                resource.AllowEdit(edit => edit.Fields(fields => fields.Add(product => product.Name)));
                resource.Actions(actions =>
                {
                    actions.AddAction<NoOpResourceHandler>(
                        "sync-catalog",
                        action => action.Placement = ResourceActionPlacement.Edit
                    );
                    actions.AddRecordAction<NoOpRecordHandler>(
                        "deactivate",
                        action =>
                        {
                            action.Label = "Deactivate";
                            action.Destructive = true;
                            action.Placement = RecordActionPlacement.Edit;
                            action.Confirm();
                        }
                    );
                    actions.AddRecordAction<NoOpRecordHandler>(
                        "index-only-record",
                        action => action.Placement = RecordActionPlacement.Index
                    );
                });
            }
        );
        using var client = sut.CreateClient();

        // Act
        var html = await client.GetStringAsync("/stellaradmin/products/edit/5");
        var document = await new HtmlParser().ParseDocumentAsync(html);
        var headerActions = document.QuerySelector("[data-slot='page-header-actions']")!;

        // Assert
        var syncForm = headerActions.QuerySelector("form[data-action-name='sync-catalog']");
        await Assert.That(syncForm).IsNotNull();
        await Assert.That(syncForm!.GetAttribute("action")).Contains("origin=edit");

        var deactivateForm = headerActions.QuerySelector("form[data-action-name='deactivate']");
        await Assert.That(deactivateForm).IsNotNull();
        await Assert.That(deactivateForm!.GetAttribute("action")).Contains("key=5");
        await Assert.That(deactivateForm.GetAttribute("action")).Contains("origin=edit");
        await Assert.That(deactivateForm.GetAttribute("data-resource-action")).IsEqualTo("confirm");
        await Assert.That(document.GetElementById("--action-confirmation-dialog")).IsNotNull();

        await Assert
            .That(headerActions.QuerySelector("[data-action-name='index-only-record']"))
            .IsNull();
    }

    [Test]
    public async Task ActionAuthorization_HidesUnauthorizedActionsAndCachesPerRequestAcrossRows()
    {
        // Arrange
        var state = new ProductState(
            [new(1, "Alpha", 10m), new(2, "Beta", 20m), new(3, "Gamma", 30m)]
        );
        var counter = new PolicyEvaluationCounter();
        await using var sut = await StellarAdminTestHost.CreateAsync(
            state,
            resource =>
            {
                resource.UseKey(product => product.Id);
                resource.Actions(actions =>
                {
                    actions.AddRecordAction<NoOpRecordHandler>(
                        "allowed-action",
                        action =>
                        {
                            action.Display = ResourceActionDisplay.Inline;
                            action.RequireAuthorization("AllowedPolicy");
                        }
                    );
                    actions.AddRecordAction<NoOpRecordHandler>(
                        "denied-action",
                        action =>
                        {
                            action.Display = ResourceActionDisplay.Inline;
                            action.RequireAuthorization("DeniedPolicy");
                        }
                    );
                });
            },
            configureServices: services =>
            {
                services.AddSingleton(counter);
                services.AddSingleton<IAuthorizationHandler, CountingAuthorizationHandler>();
                TestAuthenticationHandler.Register(services);
                services
                    .AddAuthorizationBuilder()
                    .AddPolicy(
                        "AllowedPolicy",
                        policy => policy.AddRequirements(new CountingRequirement("Allowed", true))
                    )
                    .AddPolicy(
                        "DeniedPolicy",
                        policy => policy.AddRequirements(new CountingRequirement("Denied", false))
                    );
            }
        );
        using var client = sut.CreateClient();
        TestAuthenticationHandler.SignIn(client, "alice");

        // Act
        using var response = await client.GetAsync("/stellaradmin/products");
        var html = await response.Content.ReadAsStringAsync();
        var document = await new HtmlParser().ParseDocumentAsync(html);

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert
            .That(document.QuerySelectorAll("tbody form[data-action-name='allowed-action']").Length)
            .IsEqualTo(3);
        await Assert
            .That(document.QuerySelectorAll("tbody form[data-action-name='denied-action']").Length)
            .IsEqualTo(0);
        await Assert.That(counter.GetCount("Allowed")).IsEqualTo(1);
        await Assert.That(counter.GetCount("Denied")).IsEqualTo(1);
    }

    private sealed class ReasonInput
    {
        public string Reason { get; set; } = string.Empty;
    }

    private sealed class NoOpResourceHandler : IResourceActionHandler
    {
        public Task<ResourceActionResult> ExecuteAsync(
            ResourceActionContext context,
            CancellationToken cancellationToken = default
        ) => Task.FromResult(ResourceActionResult.Success());
    }

    private sealed class NoOpResourceInputHandler : IResourceActionHandler<ReasonInput>
    {
        public Task<ResourceActionResult> ExecuteAsync(
            ResourceActionContext<ReasonInput> context,
            CancellationToken cancellationToken = default
        ) => Task.FromResult(ResourceActionResult.Success());
    }

    private sealed class NoOpRecordHandler : IRecordActionHandler<Product>
    {
        public Task<ResourceActionResult> ExecuteAsync(
            RecordActionContext context,
            CancellationToken cancellationToken = default
        ) => Task.FromResult(ResourceActionResult.Success());
    }

    private sealed class NoOpRecordInputHandler : IRecordActionHandler<Product, ReasonInput>
    {
        public Task<ResourceActionResult> ExecuteAsync(
            RecordActionContext<ReasonInput> context,
            CancellationToken cancellationToken = default
        ) => Task.FromResult(ResourceActionResult.Success());
    }

    private sealed class PolicyEvaluationCounter
    {
        private readonly Dictionary<string, int> _counts = new(StringComparer.Ordinal);

        public int GetCount(string name) => _counts.GetValueOrDefault(name);

        public void Increment(string name) => _counts[name] = _counts.GetValueOrDefault(name) + 1;
    }

    private sealed record CountingRequirement(string Name, bool Succeed)
        : IAuthorizationRequirement;

    private sealed class CountingAuthorizationHandler(PolicyEvaluationCounter counter)
        : AuthorizationHandler<CountingRequirement>
    {
        protected override Task HandleRequirementAsync(
            AuthorizationHandlerContext context,
            CountingRequirement requirement
        )
        {
            counter.Increment(requirement.Name);
            if (requirement.Succeed)
            {
                context.Succeed(requirement);
            }

            return Task.CompletedTask;
        }
    }
}
