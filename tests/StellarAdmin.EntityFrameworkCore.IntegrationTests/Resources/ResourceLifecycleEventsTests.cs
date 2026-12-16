using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StellarAdmin.EntityFrameworkCore.IntegrationTests.Fixtures;
using StellarAdmin.EntityFrameworkCore.IntegrationTests.Infrastructure;
using StellarAdmin.Testing;
using static StellarAdmin.Testing.FormTestHelpers;

namespace StellarAdmin.EntityFrameworkCore.IntegrationTests.Resources;

public class ResourceLifecycleEventsTests
{
    [Test]
    public async Task ResourceEvents_RunAcrossCreateEditAndDeleteForms()
    {
        // Arrange
        var log = new List<string>();
        await using var sut = await EfCoreTestHost.CreateAsync(resource =>
        {
            resource.Events(events =>
            {
                events.OnCreating = (context, _) =>
                {
                    log.Add("creating");
                    context.Entity.Price = 77;
                    return Task.CompletedTask;
                };
                events.OnCreated = (context, _) =>
                {
                    log.Add($"created:{context.Entity.Name}");
                    return Task.CompletedTask;
                };
                events.OnUpdating = (context, _) =>
                {
                    log.Add("updating");
                    context.Entity.Name = context.Entity.Name.Trim();
                    return Task.CompletedTask;
                };
                events.OnUpdated = (context, _) =>
                {
                    log.Add($"updated:{context.Entity.Name}");
                    return Task.CompletedTask;
                };
                events.OnDeleting = (context, _) =>
                {
                    log.Add($"deleting:{context.Entity.Name}");
                    return Task.CompletedTask;
                };
                events.OnDeleted = (context, _) =>
                {
                    log.Add($"deleted:{context.Entity.Name}");
                    return Task.CompletedTask;
                };
            });
            resource.AllowCreate(create => create.Fields(fields => fields.Add(p => p.Name)));
            resource.AllowEdit(edit => edit.Fields(fields => fields.Add(p => p.Name)));
            resource.AllowDelete();
        });
        using var client = sut.CreateClient();

        // Act - create
        var createValues = await PrepareForm(client, "/stellaradmin/products/create");
        createValues["Entity.Name"] = "Widget";
        using var createResponse = await client.PostAsync(
            "/stellaradmin/products/create",
            new FormUrlEncodedContent(createValues)
        );

        // Act - edit
        var editValues = await PrepareForm(client, "/stellaradmin/products/edit/1");
        editValues["Entity.Name"] = "  Updated  ";
        using var editResponse = await client.PostAsync(
            "/stellaradmin/products/edit/1",
            new FormUrlEncodedContent(editValues)
        );

        // Act - delete
        using var nameScope = sut.Services.CreateScope();
        var secondName = (
            await nameScope
                .ServiceProvider.GetRequiredService<CatalogDbContext>()
                .Set<Product>()
                .SingleAsync(product => product.Number == 2)
        ).Name;
        var deleteValues = await PrepareForm(client, "/stellaradmin/products/edit/2");
        using var deleteResponse = await client.PostAsync(
            "/stellaradmin/products/delete/2",
            new FormUrlEncodedContent(
                new Dictionary<string, string>
                {
                    ["__RequestVerificationToken"] = deleteValues["__RequestVerificationToken"],
                }
            )
        );

        // Assert
        await Assert.That(createResponse.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
        await Assert.That(editResponse.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
        await Assert.That(deleteResponse.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
        await Assert
            .That(log)
            .IsEquivalentTo(
                [
                    "creating",
                    "created:Widget",
                    "updating",
                    "updated:Updated",
                    $"deleting:{secondName}",
                    $"deleted:{secondName}",
                ]
            );
    }

    [Test]
    public async Task ResourceOnUpdating_FailOnEntityField_PrefixesErrorForWrappedFormModel()
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync(resource =>
        {
            resource.Events(events =>
                events.OnUpdating = (context, _) =>
                {
                    context.Fail(product => product.Price, "Price drop too large.");
                    return Task.CompletedTask;
                }
            );
            resource.AllowEdit<WrappedProductModel>(
                model => model.Product,
                edit =>
                    edit.Fields(fields =>
                    {
                        fields.Add(model => model.Product.Name);
                        fields.Add(model => model.Product.Price);
                        fields.Add(model => model.Reason);
                    })
            );
        });
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products/edit/1");
        values["Entity.Product.Price"] = "1";
        values["Entity.Reason"] = "Sale";

        // Act
        using var response = await client.PostAsync(
            "/stellaradmin/products/edit/1",
            new FormUrlEncodedContent(values)
        );
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var fieldError = document.QuerySelector("[data-valmsg-for='Entity.Product.Price']");
        await Assert.That(fieldError?.TextContent).Contains("Price drop too large.");
    }

    [Test]
    public async Task CombinedFormAndResourceEvents_RunInOrderAndShortCircuitOnFormFail()
    {
        // Arrange
        var log = new List<string>();
        var failInForm = false;
        await using var sut = await EfCoreTestHost.CreateAsync(resource =>
        {
            resource.Events(events =>
            {
                events.OnUpdating = (_, _) =>
                {
                    log.Add("resource:updating");
                    return Task.CompletedTask;
                };
                events.OnUpdated = (_, _) =>
                {
                    log.Add("resource:updated");
                    return Task.CompletedTask;
                };
            });
            resource.AllowEdit(edit =>
            {
                edit.Fields(fields => fields.Add(p => p.Name));
                edit.Events(events =>
                {
                    events.OnUpdating = (context, _) =>
                    {
                        log.Add("form:updating");
                        if (failInForm)
                        {
                            context.Fail("Form rejected.");
                        }

                        return Task.CompletedTask;
                    };
                    events.OnUpdated = (_, _) =>
                    {
                        log.Add("form:updated");
                        return Task.CompletedTask;
                    };
                });
            });
        });
        using var client = sut.CreateClient();

        // Act - both succeed
        var values = await PrepareForm(client, "/stellaradmin/products/edit/1");
        values["Entity.Name"] = "Renamed";
        using var okResponse = await client.PostAsync(
            "/stellaradmin/products/edit/1",
            new FormUrlEncodedContent(values)
        );

        await Assert.That(okResponse.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
        await Assert
            .That(log)
            .IsEquivalentTo(
                ["form:updating", "resource:updating", "resource:updated", "form:updated"]
            );

        // Act - form fails and short-circuits resource OnUpdating
        log.Clear();
        failInForm = true;
        var failValues = await PrepareForm(client, "/stellaradmin/products/edit/1");
        failValues["Entity.Name"] = "Rejected";
        using var failResponse = await client.PostAsync(
            "/stellaradmin/products/edit/1",
            new FormUrlEncodedContent(failValues)
        );

        // Assert
        await Assert.That(failResponse.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(log).IsEquivalentTo(["form:updating"]);
    }

    private sealed class WrappedProductModel
    {
        public Product Product { get; set; } = new();

        public string Reason { get; set; } = string.Empty;
    }
}
