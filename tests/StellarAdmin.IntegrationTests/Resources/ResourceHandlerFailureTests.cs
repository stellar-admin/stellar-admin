using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using StellarAdmin.IntegrationTests.Fixtures;
using StellarAdmin.IntegrationTests.Infrastructure;
using StellarAdmin.Resources;
using StellarAdmin.Testing;
using static StellarAdmin.Testing.FormTestHelpers;

namespace StellarAdmin.IntegrationTests.Resources;

public class ResourceHandlerFailureTests
{
    [Test]
    public async Task Delete_HandlerThrows_RedisplaysIndexWithErrorAndLogsException()
    {
        // Arrange
        var state = new ProductState([new(7, "Notebook", 8.50m)])
        {
            WriteException = new InvalidOperationException("Storage is offline."),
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
        await Assert.That(summary.GetAttribute("data-slot")).IsEqualTo("alert");
        await Assert.That(summary.GetAttribute("data-variant")).IsEqualTo("destructive");
        await Assert.That(summary.GetAttribute("role")).IsEqualTo("alert");
        await Assert
            .That(summary.TextContent)
            .Contains("This record couldn't be deleted. Try again.");
        await Assert.That(summary.TextContent).DoesNotContain("Storage is offline.");
        await Assert.That(state.Products.Count).IsEqualTo(1);
        var logs = sut.Services.GetRequiredService<RecordingLoggerProvider>().Logs;
        await Assert
            .That(
                logs.Any(log =>
                    log.Level == LogLevel.Error && log.Message.Contains("The delete of a Product")
                )
            )
            .IsTrue();
    }

    [Test]
    public async Task DeleteFromEdit_HandlerThrows_RedirectsWithDestructiveAlertAndErrorToast()
    {
        // Arrange
        var state = new ProductState([new(7, "Notebook", 8.50m)])
        {
            WriteException = new InvalidOperationException("Storage is offline."),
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
        var summary = document.RequiredElement(".validation-summary-errors");
        await Assert.That(summary.GetAttribute("data-slot")).IsEqualTo("alert");
        await Assert.That(summary.GetAttribute("data-variant")).IsEqualTo("destructive");
        await Assert
            .That(summary.TextContent)
            .Contains("This record couldn't be deleted. Try again.");
        var toasts = ReadPageToasts(document);
        await Assert.That(toasts.Length).IsEqualTo(1);
        await Assert.That(toasts[0].Type).IsEqualTo("error");
        await Assert.That(toasts[0].Title).IsEqualTo("This record couldn't be deleted. Try again.");
    }

    [Test]
    public async Task Create_HandlerThrows_RedisplaysFormWithError()
    {
        // Arrange
        var state = new ProductState([])
        {
            WriteException = new InvalidOperationException("Storage is offline."),
        };
        await using var sut = await StellarAdminTestHost.CreateAsync(
            state,
            resource =>
                resource.AllowCreate(create =>
                    create.Fields(fields => fields.Add(product => product.Name))
                )
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products/create");
        values["Entity.Name"] = "Notebook";
        using var content = new FormUrlEncodedContent(values);

        // Act
        using var response = await client.PostAsync("/stellaradmin/products/create", content);

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var document = await response.ReadDocumentAsync();
        var summary = document.RequiredElement(".validation-summary-errors");
        await Assert.That(summary.GetAttribute("data-slot")).IsEqualTo("alert");
        await Assert.That(summary.GetAttribute("data-variant")).IsEqualTo("destructive");
        await Assert.That(summary.GetAttribute("role")).IsEqualTo("alert");
        await Assert.That(summary.GetAttribute("tabindex")).IsEqualTo("-1");
        await Assert.That(summary.QuerySelector("svg")).IsNotNull();
        await Assert
            .That(summary.TextContent)
            .Contains("This record couldn't be saved. Try again.");
        await Assert
            .That(document.RequiredElement("input[name='Entity.Name']").GetAttribute("value"))
            .IsEqualTo("Notebook");
        var toasts = ReadPageToasts(document);
        await Assert.That(toasts.Length).IsEqualTo(1);
        await Assert.That(toasts[0].Type).IsEqualTo("error");
        await Assert.That(toasts[0].Title).IsEqualTo("This record couldn't be saved. Try again.");
    }

    [Test]
    public async Task Create_MultipleSummaryErrors_QueuesSummaryErrorToast()
    {
        // Arrange
        var state = new ProductState([])
        {
            CreateResult = ResourceOperationResult.ValidationFailed([
                new(null, "The SKU is already assigned."),
                new(null, "The category is archived."),
            ]),
        };
        await using var sut = await StellarAdminTestHost.CreateAsync(
            state,
            resource =>
                resource.AllowCreate(create =>
                    create.Fields(fields => fields.Add(product => product.Name))
                )
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products/create");
        values["Entity.Name"] = "Notebook";
        using var content = new FormUrlEncodedContent(values);

        // Act
        using var response = await client.PostAsync("/stellaradmin/products/create", content);

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var document = await response.ReadDocumentAsync();
        var items = document.QuerySelectorAll(".validation-summary-errors li");
        await Assert.That(items.Length).IsEqualTo(2);
        var toasts = ReadPageToasts(document);
        await Assert.That(toasts.Length).IsEqualTo(1);
        await Assert.That(toasts[0].Type).IsEqualTo("error");
        await Assert.That(toasts[0].Title).IsEqualTo("This record couldn't be saved.");
        await Assert
            .That(toasts[0].Description)
            .IsEqualTo("Review the errors at the top of the page.");
    }

    [Test]
    public async Task Create_FieldValidationFailureOnly_DoesNotQueueToast()
    {
        // Arrange
        var state = new ProductState([])
        {
            CreateResult = ResourceOperationResult.ValidationFailed(
                nameof(Product.Name),
                "This name is already used."
            ),
        };
        await using var sut = await StellarAdminTestHost.CreateAsync(
            state,
            resource =>
                resource.AllowCreate(create =>
                    create.Fields(fields => fields.Add(product => product.Name))
                )
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products/create");
        values["Entity.Name"] = "Notebook";
        using var content = new FormUrlEncodedContent(values);

        // Act
        using var response = await client.PostAsync("/stellaradmin/products/create", content);

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var document = await response.ReadDocumentAsync();
        await Assert.That(document.QuerySelector(".validation-summary-errors")).IsNull();
        await Assert.That(ReadPageToasts(document).Length).IsEqualTo(0);
    }

    [Test]
    public async Task Edit_HandlerThrows_RedisplaysFormWithError()
    {
        // Arrange
        var state = new ProductState([new(7, "Notebook", 8.50m)])
        {
            WriteException = new InvalidOperationException("Storage is offline."),
        };
        await using var sut = await StellarAdminTestHost.CreateAsync(
            state,
            resource =>
            {
                resource.UseKey(product => product.Id);
                resource.AllowEdit(edit =>
                    edit.Fields(fields => fields.Add(product => product.Name))
                );
            }
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products/edit/7");
        values["Entity.Name"] = "Fountain pen";
        using var content = new FormUrlEncodedContent(values);

        // Act
        using var response = await client.PostAsync("/stellaradmin/products/edit/7", content);

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var document = await response.ReadDocumentAsync();
        var summary = document.RequiredElement(".validation-summary-errors");
        await Assert.That(summary.GetAttribute("data-slot")).IsEqualTo("alert");
        await Assert.That(summary.GetAttribute("data-variant")).IsEqualTo("destructive");
        await Assert
            .That(summary.TextContent)
            .Contains("This record couldn't be saved. Try again.");
        await Assert
            .That(document.RequiredElement("input[name='Entity.Name']").GetAttribute("value"))
            .IsEqualTo("Fountain pen");
        await Assert.That(state.Products[0].Name).IsEqualTo("Notebook");
        var toasts = ReadPageToasts(document);
        await Assert.That(toasts.Length).IsEqualTo(1);
        await Assert.That(toasts[0].Type).IsEqualTo("error");
        await Assert.That(toasts[0].Title).IsEqualTo("This record couldn't be saved. Try again.");
    }

    [Test]
    public async Task EditRow_HandlerThrows_RendersRowMessage()
    {
        // Arrange
        var state = new ProductState([new(7, "Notebook", 8.50m)])
        {
            WriteException = new InvalidOperationException("Storage is offline."),
        };
        await using var sut = await StellarAdminTestHost.CreateAsync(
            state,
            resource =>
            {
                resource.UseKey(product => product.Id);
                resource.AllowEdit(edit =>
                {
                    edit.Fields(fields => fields.Add(product => product.Name));
                });
                resource.Index(index =>
                    index.AddTable("table", table => table.EnableInlineEditing())
                );
                resource.AllowDelete();
            }
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products");
        values["rows[7].Name"] = "Fountain pen";
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "/stellaradmin/products/editrow/7"
        )
        {
            Content = new FormUrlEncodedContent(values),
        };
        request.Headers.Add("Sec-Fetch-Mode", "cors");

        // Act
        using var response = await client.SendAsync(request);

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(response.Headers.Contains("SA-Toasts")).IsFalse();
        var rows = (await response.ReadRowsAsync()).QuerySelectorAll("tbody > tr");
        await Assert.That(rows[0].HasAttribute("data-editing")).IsTrue();
        await Assert
            .That(rows[1].RequiredElement("[role='alert']").TextContent.Trim())
            .IsEqualTo("This record couldn't be saved. Try again.");
    }

    private static PageToast[] ReadPageToasts(AngleSharp.Dom.IDocument document)
    {
        var script = document.QuerySelector(
            "ui-toast-region.sa-toast-viewport > script[type='application/json']"
        );
        if (script is null)
        {
            return [];
        }

        return JsonSerializer.Deserialize<PageToast[]>(
                script.TextContent,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true }
            ) ?? [];
    }

    private sealed record PageToast(string Title, string? Description, string Type);
}
