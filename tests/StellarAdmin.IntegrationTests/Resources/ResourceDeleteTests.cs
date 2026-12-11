using System.Net;
using Microsoft.Extensions.DependencyInjection;
using StellarAdmin.IntegrationTests.Fixtures;
using StellarAdmin.IntegrationTests.Infrastructure;
using StellarAdmin.Resources;
using StellarAdmin.Testing;
using static StellarAdmin.Testing.FormTestHelpers;

namespace StellarAdmin.IntegrationTests.Resources;

public class ResourceDeleteTests
{
    [Test]
    public async Task EditPageWithDeletion_HasNoDeleteControl()
    {
        // Arrange
        var state = new ProductState([new(7, "Notebook", 8.50m)]);
        await using var sut = await StellarAdminTestHost.CreateAsync(
            state,
            resource =>
            {
                resource.UseKey(product => product.Id);
                resource.AllowEdit(edit =>
                    edit.Fields(fields => fields.Add(product => product.Name))
                );
                resource.AllowDelete();
            }
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/edit/7");

        // Assert
        await Assert
            .That(document.QuerySelector("button[commandfor='delete-confirm-dialog']"))
            .IsNull();
        await Assert.That(document.QuerySelector("dialog[id='delete-confirm-dialog']")).IsNull();
    }

    [Test]
    public async Task CreatePageWithDeletion_HasNoDeleteControl()
    {
        // Arrange
        await using var sut = await StellarAdminTestHost.CreateAsync(resource =>
            resource.UseKey(product => product.Id).AllowDelete()
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        await Assert
            .That(document.QuerySelector("button[commandfor='delete-confirm-dialog']"))
            .IsNull();
        await Assert.That(document.QuerySelector("dialog[id='delete-confirm-dialog']")).IsNull();
    }

    [Test]
    public async Task ConfirmedEditPageDeletion_RemovesResourceAndRedirectsToIndex()
    {
        // Arrange
        var state = new ProductState([new(7, "Notebook", 8.50m)]);
        await using var sut = await StellarAdminTestHost.CreateAsync(
            state,
            resource =>
            {
                resource.UseKey(product => product.Id);
                resource.AllowEdit(edit =>
                    edit.Fields(fields => fields.Add(product => product.Name))
                );
                resource.AllowDelete();
            }
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products/edit/7");
        values["origin"] = "edit";

        // Act
        using var response = await client.PostAsync(
            "/stellaradmin/products/delete/7",
            new FormUrlEncodedContent(values)
        );

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
        await Assert
            .That(response.Headers.Location?.OriginalString)
            .IsEqualTo("/stellaradmin/products");
        await Assert.That(state.DeleteCalls).IsEqualTo(1);
        await Assert.That(state.Products).IsEmpty();
    }

    [Test]
    public async Task RejectedEditPageDeletion_RedirectsToEditWithErrors()
    {
        // Arrange
        var state = new ProductState([new(7, "Notebook", 8.50m)])
        {
            DeleteResult = ResourceOperationResult.ValidationFailed([
                new(null, "This product is still in use."),
                new(nameof(Product.Name), "<script>unsafe</script>"),
            ]),
        };
        await using var sut = await StellarAdminTestHost.CreateAsync(
            state,
            resource =>
            {
                resource.UseKey(product => product.Id);
                resource.AllowEdit(edit =>
                    edit.Fields(fields => fields.Add(product => product.Name))
                );
                resource.AllowDelete();
            }
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products/edit/7");
        values["origin"] = "edit";

        // Act
        using var response = await client.PostAsync(
            "/stellaradmin/products/delete/7",
            new FormUrlEncodedContent(values)
        );
        var document = await client.GetDocumentAsync(response.Headers.Location!.OriginalString);

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
        await Assert
            .That(response.Headers.Location?.OriginalString)
            .IsEqualTo("/stellaradmin/products/edit/7");
        var summary = document.RequiredElement(".validation-summary-errors");
        await Assert.That(summary.TextContent).Contains("This product is still in use.");
        await Assert.That(summary.TextContent).Contains("<script>unsafe</script>");
        await Assert.That(summary.QuerySelector("script")).IsNull();
        await Assert.That(state.Products.Count).IsEqualTo(1);
        await Assert.That(state.DeleteCalls).IsEqualTo(1);
    }

    [Test]
    public async Task PersistenceRejection_RedisplaysIndexWithErrorsAndRetainsResource()
    {
        // Arrange
        var state = new ProductState([new(7, "Notebook", 8.50m)])
        {
            DeleteResult = ResourceOperationResult.ValidationFailed([
                new(null, "This product is still in use."),
                new(nameof(Product.Name), "<script>unsafe</script>"),
            ]),
        };
        await using var sut = await StellarAdminTestHost.CreateAsync(
            state,
            resource => resource.UseKey(product => product.Id).AllowDelete()
        );
        using var client = sut.CreateClient();
        using var content = new FormUrlEncodedContent(
            await PrepareForm(client, "/stellaradmin/products")
        );

        // Act
        using var response = await client.PostAsync("/stellaradmin/products/delete/7", content);

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var document = await response.ReadDocumentAsync();
        var summary = document.RequiredElement(".validation-summary-errors");
        await Assert.That(summary.TextContent).Contains("This product is still in use.");
        await Assert.That(summary.TextContent).Contains("<script>unsafe</script>");
        await Assert.That(summary.QuerySelector("script")).IsNull();
        await Assert
            .That(document.QuerySelector("form[action='/stellaradmin/products/delete/7']"))
            .IsNotNull();
        await Assert.That(state.Products.Count).IsEqualTo(1);
        await Assert.That(state.DeleteCalls).IsEqualTo(1);
    }

    [Test]
    [Arguments(
        0,
        "Delete Product",
        "Are you sure you want to delete this Product?",
        "Delete Product",
        "Cancel",
        "Delete Product"
    )]
    [Arguments(
        1,
        "Remove Stock item",
        "Remove this Stock item permanently?",
        "Remove",
        "Keep",
        "Remove item"
    )]
    [Arguments(
        2,
        "Remove inventory",
        "This cannot be undone.",
        "Confirm removal",
        "Go back",
        "Remove inventory item"
    )]
    public async Task ConfiguredDeletion_RendersConfirmationAndLabelOverrides(
        int configuration,
        string title,
        string message,
        string confirm,
        string cancel,
        string button
    )
    {
        // Arrange
        var state = new ProductState([new(7, "Notebook", 8.50m)]);
        await using var sut = await StellarAdminTestHost.CreateAsync(
            state,
            resource =>
            {
                resource.UseKey(product => product.Id);
                resource.AllowDelete();
                if (configuration > 0)
                {
                    resource.SingularLabel = "Stock item";
                }
                if (configuration == 2)
                {
                    resource.Index(index =>
                    {
                        index.DeleteLabel = "Remove inventory item";
                        index.AddTable("table");
                    });
                    resource.AllowDelete(delete =>
                    {
                        delete.Title = "Remove inventory";
                        delete.Message = "This cannot be undone.";
                        delete.ConfirmLabel = "Confirm removal";
                        delete.CancelLabel = "Go back";
                    });
                }
            },
            admin =>
            {
                if (configuration > 0)
                {
                    admin.ConfigureResourceLabels(labels =>
                    {
                        labels.Delete(delete =>
                        {
                            delete.Title = resource => $"Remove {resource.SingularLabel}";
                            delete.Message = resource =>
                                $"Remove this {resource.SingularLabel} permanently?";
                            delete.ConfirmLabel = resource => "Remove";
                            delete.CancelLabel = resource => "Keep";
                        });
                        labels.Index(index =>
                        {
                            index.DeleteLabel = resource => "Remove item";
                        });
                    });
                }
            }
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products");

        // Assert
        var form = document.RequiredElement("form[data-resource-delete]");
        await Assert.That(form.GetAttribute("action")).IsEqualTo("/stellaradmin/products/delete/7");
        await Assert.That(form.GetAttribute("method")).IsEqualTo("post");
        await Assert
            .That(form.QuerySelector("input[name='__RequestVerificationToken']"))
            .IsNotNull();
        await Assert
            .That(form.QuerySelector("button")!.GetAttribute("aria-label"))
            .IsEqualTo(button);
        await Assert
            .That(form.RequiredElement("ui-tooltip-content").TextContent.Trim())
            .IsEqualTo(button);
        await Assert
            .That(document.RequiredElement("ui-alert-dialog-title").TextContent.Trim())
            .IsEqualTo(title);
        await Assert
            .That(document.RequiredElement("ui-alert-dialog-description").TextContent.Trim())
            .IsEqualTo(message);
        await Assert
            .That(
                document
                    .RequiredElement("ui-alert-dialog-close[value='confirm'] button")
                    .TextContent.Trim()
            )
            .IsEqualTo(confirm);
        await Assert
            .That(
                document
                    .RequiredElement("ui-alert-dialog-close:not([value]) button")
                    .TextContent.Trim()
            )
            .IsEqualTo(cancel);
        await Assert.That(state.DeleteCalls).IsEqualTo(0);
        await Assert.That(state.Products.Count).IsEqualTo(1);
    }

    [Test]
    [Arguments(false, "Deleting Product")]
    [Arguments(true, "Removing Product")]
    public async Task IndexDeleteDialog_WaitsForTheDeleteAndAnnouncesIt(
        bool configured,
        string announcement
    )
    {
        // Arrange
        var state = new ProductState([new(7, "Notebook", 8.50m)]);
        await using var sut = await StellarAdminTestHost.CreateAsync(
            state,
            resource => resource.UseKey(product => product.Id).AllowDelete(),
            admin =>
            {
                if (configured)
                {
                    admin.ConfigureResourceLabels(labels =>
                        labels.Delete(delete =>
                            delete.PendingAnnouncement = resource =>
                                $"Removing {resource.SingularLabel}"
                        )
                    );
                }
            }
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products");

        // Assert
        await Assert
            .That(document.RequiredElement("ui-alert-dialog").GetAttribute("pending-announcement"))
            .IsEqualTo(announcement);
        await Assert
            .That(
                document
                    .RequiredElement("ui-alert-dialog-close[value='confirm']")
                    .HasAttribute("action")
            )
            .IsTrue();
        await Assert
            .That(document.RequiredElement("form[data-resource-delete]").GetAttribute("hx-confirm"))
            .IsEqualTo("Are you sure you want to delete this Product?");
    }

    [Test]
    public async Task ConfirmedDeletion_UsesRouteKeyAndRedirectsToIndex()
    {
        // Arrange
        var state = new ProductState([new(7, "Notebook", 8.50m), new(8, "Lamp", 24m)]);
        await using var sut = await StellarAdminTestHost.CreateAsync(
            state,
            resource => resource.UseKey(product => product.Id).AllowDelete()
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products");
        values["id"] = "8";
        values["Entity.Id"] = "8";
        using var content = new FormUrlEncodedContent(values);

        // Act
        using var response = await client.PostAsync(
            "/stellaradmin/products/delete/7?id=8",
            content
        );

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
        await Assert
            .That(response.Headers.Location?.OriginalString)
            .IsEqualTo("/stellaradmin/products");
        await Assert.That(state.DeleteCalls).IsEqualTo(1);
        await Assert.That(state.Products.Count).IsEqualTo(1);
        await Assert.That(state.Products[0].Id).IsEqualTo(8);
        var index = await client.GetDocumentAsync("/stellaradmin/products");
        await Assert
            .That(index.QuerySelector("form[action='/stellaradmin/products/delete/7']"))
            .IsNull();
    }

    [Test]
    [Arguments("999")]
    [Arguments("invalid")]
    [Arguments("7")]
    public async Task MissingResource_ReturnsNotFound(string id)
    {
        // Arrange
        var state = new ProductState([new(7, "Notebook", 8.50m)]);
        await using var sut = await StellarAdminTestHost.CreateAsync(
            state,
            resource => resource.UseKey(product => product.Id).AllowDelete()
        );
        using var client = sut.CreateClient();
        using var content = new FormUrlEncodedContent(
            await PrepareForm(client, "/stellaradmin/products")
        );
        state.Products.Clear();

        // Act
        using var response = await client.PostAsync($"/stellaradmin/products/delete/{id}", content);

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.NotFound);
        await Assert.That(state.DeleteCalls).IsEqualTo(1);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task UnsafeRequest_DoesNotDelete(bool get)
    {
        // Arrange
        var state = new ProductState([new(7, "Notebook", 8.50m)]);
        await using var sut = await StellarAdminTestHost.CreateAsync(
            state,
            resource => resource.UseKey(product => product.Id).AllowDelete()
        );
        using var client = sut.CreateClient();
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>());

        // Act
        using var response = get
            ? await client.GetAsync("/stellaradmin/products/delete/7")
            : await client.PostAsync("/stellaradmin/products/delete/7", content);

        // Assert
        await Assert
            .That(response.StatusCode)
            .IsEqualTo(get ? HttpStatusCode.MethodNotAllowed : HttpStatusCode.BadRequest);
        await Assert.That(state.DeleteCalls).IsEqualTo(0);
        await Assert.That(state.Products.Count).IsEqualTo(1);
    }

    [Test]
    public async Task WithoutKey_HidesDeletionAndRejectsSubmission()
    {
        // Arrange
        var state = new ProductState([new(7, "Notebook", 8.50m)]);
        await using var sut = await StellarAdminTestHost.CreateAsync(
            state,
            resource => resource.AllowDelete()
        );
        using var client = sut.CreateClient();
        using var content = new FormUrlEncodedContent(await PrepareForm(client));

        // Act
        var index = await client.GetDocumentAsync("/stellaradmin/products");
        using var response = await client.PostAsync("/stellaradmin/products/delete/7", content);

        // Assert
        await Assert.That(index.QuerySelector("form[data-resource-delete]")).IsNull();
        await Assert.That(index.QuerySelector("[data-slot='alert-dialog']")).IsNull();
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.NotFound);
        await Assert.That(state.DeleteCalls).IsEqualTo(0);
    }

    [Test]
    public async Task CustomDeleteHandler_RunsInsteadOfDataSource()
    {
        // Arrange
        var state = new ProductState([new(7, "Notebook", 8.50m)]);
        var log = new CustomDeleteLog();
        await using var sut = await StellarAdminTestHost.CreateAsync(
            state,
            configure: resource =>
                resource
                    .UseKey(product => product.Id)
                    .AllowDelete<RecordingDeleteHandler>(delete =>
                        delete.Title = "Archive notebook"
                    ),
            configureServices: services => services.AddSingleton(log)
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client);

        // Act
        var index = await client.GetDocumentAsync("/stellaradmin/products");
        using var response = await client.PostAsync(
            "/stellaradmin/products/delete/7",
            new FormUrlEncodedContent(values)
        );

        // Assert
        await Assert.That(index.Body!.TextContent).Contains("Archive notebook");
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
        await Assert.That(log.DeletedIds).IsEquivalentTo(["7"]);
        await Assert.That(state.DeleteCalls).IsEqualTo(0);
        await Assert.That(state.Products.Count).IsEqualTo(1);
    }

    [Test]
    public async Task CustomDeleteHandler_WorksWithReadOnlyDataSource()
    {
        // Arrange
        var log = new CustomDeleteLog();
        await using var sut = await StellarAdminTestHost.CreateAsync(
            configure: resource =>
            {
                resource.UseDataSource<ReadOnlyProductDataSource>();
                resource.UseKey(product => product.Id);
                resource.AllowDelete<RecordingDeleteHandler>();
            },
            configureServices: services => services.AddSingleton(log)
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products");

        // Act
        using var response = await client.PostAsync(
            "/stellaradmin/products/delete/42",
            new FormUrlEncodedContent(values)
        );

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
        await Assert.That(log.DeletedIds).IsEquivalentTo(["42"]);
    }

    private sealed class CustomDeleteLog
    {
        public List<string> DeletedIds { get; } = [];
    }

    private sealed class RecordingDeleteHandler(CustomDeleteLog log)
        : IResourceDeleteHandler<Product>
    {
        public Task<ResourceOperationResult> DeleteAsync(
            string id,
            CancellationToken cancellationToken
        )
        {
            log.DeletedIds.Add(id);
            return Task.FromResult(ResourceOperationResult.Success());
        }
    }

    private sealed class ReadOnlyProductDataSource : IResourceDataSource<Product>
    {
        public Task<ResourceListResult<Product>> ListAsync(
            ResourceListRequest request,
            CancellationToken cancellationToken
        ) =>
            Task.FromResult(
                new ResourceListResult<Product>([new(42, "Read-only item", 10m)], 1)
            );
    }
}
