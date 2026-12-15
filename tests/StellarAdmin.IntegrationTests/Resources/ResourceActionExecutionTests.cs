using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Text.Json;
using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using StellarAdmin.IntegrationTests.Fixtures;
using StellarAdmin.IntegrationTests.Infrastructure;
using StellarAdmin.Resources;
using StellarAdmin.Resources.Editors;
using StellarAdmin.Testing;
using static StellarAdmin.Testing.FormTestHelpers;

namespace StellarAdmin.IntegrationTests.Resources;

public class ResourceActionExecutionTests
{
    [Test]
    public async Task ResourceAction_ImmediatePost_ExecutesHandlerAndPreservesIndexQuery()
    {
        // Arrange
        var tracker = new ActionTracker();
        await using var sut = await StellarAdminTestHost.CreateAsync(
            resource =>
                resource.Actions(actions => actions.AddAction<ClearCacheHandler>("clear-cache")),
            configureServices: services => services.AddSingleton(tracker)
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client);

        // Act
        using var response = await client.PostAsync(
            "/stellaradmin/products/action/clear-cache?page=2&search=pen",
            new FormUrlEncodedContent(values)
        );

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
        await Assert
            .That(response.Headers.Location?.OriginalString)
            .IsEqualTo("/stellaradmin/products?page=2&search=pen");
        await Assert.That(tracker.Calls).IsEqualTo(1);
    }

    [Test]
    public async Task ResourceAction_ImmediatePostWithOriginCreate_RedirectsToCreate()
    {
        // Arrange
        var tracker = new ActionTracker();
        await using var sut = await StellarAdminTestHost.CreateAsync(
            resource =>
                resource.Actions(actions => actions.AddAction<ClearCacheHandler>("clear-cache")),
            configureServices: services => services.AddSingleton(tracker)
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client);
        values["origin"] = "create";

        // Act
        using var response = await client.PostAsync(
            "/stellaradmin/products/action/clear-cache",
            new FormUrlEncodedContent(values)
        );

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
        await Assert
            .That(response.Headers.Location?.OriginalString)
            .IsEqualTo("/stellaradmin/products/create");
        await Assert.That(tracker.Calls).IsEqualTo(1);
    }

    [Test]
    public async Task ResourceAction_PostWithoutAntiforgeryToken_ReturnsBadRequest()
    {
        // Arrange
        var tracker = new ActionTracker();
        await using var sut = await StellarAdminTestHost.CreateAsync(
            resource =>
                resource.Actions(actions => actions.AddAction<ClearCacheHandler>("clear-cache")),
            configureServices: services => services.AddSingleton(tracker)
        );
        using var client = sut.CreateClient();

        // Act
        using var response = await client.PostAsync(
            "/stellaradmin/products/action/clear-cache",
            new FormUrlEncodedContent([])
        );

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.BadRequest);
        await Assert.That(tracker.Calls).IsEqualTo(0);
    }

    [Test]
    public async Task RecordAction_PostFromViewOrigin_ExecutesWithKeyAndRedirectsToView()
    {
        // Arrange
        var state = new ProductState([new(7, "Notebook", 8.50m)]);
        var tracker = new ActionTracker();
        await using var sut = await StellarAdminTestHost.CreateAsync(
            state,
            resource =>
            {
                resource.UseKey(product => product.Id);
                resource.Actions(actions =>
                    actions.AddRecordAction<ToggleProductHandler>("toggle")
                );
            },
            configureServices: services => services.AddSingleton(tracker)
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client);
        values["origin"] = "view";

        // Act
        using var response = await client.PostAsync(
            "/stellaradmin/products/action/toggle?key=7",
            new FormUrlEncodedContent(values)
        );

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
        await Assert
            .That(response.Headers.Location?.OriginalString)
            .IsEqualTo("/stellaradmin/products/view/7");
        await Assert.That(tracker.Calls).IsEqualTo(1);
        await Assert.That(tracker.LastKey).IsEqualTo("7");
    }

    [Test]
    [Arguments("/stellaradmin/products/action/unknown")]
    [Arguments("/stellaradmin/products/action/toggle")]
    public async Task RecordAction_UnknownActionOrMissingKey_ReturnsNotFound(string url)
    {
        // Arrange
        var state = new ProductState([new(7, "Notebook", 8.50m)]);
        var tracker = new ActionTracker();
        await using var sut = await StellarAdminTestHost.CreateAsync(
            state,
            resource =>
            {
                resource.UseKey(product => product.Id);
                resource.Actions(actions =>
                    actions.AddRecordAction<ToggleProductHandler>("toggle")
                );
            },
            configureServices: services => services.AddSingleton(tracker)
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client);

        // Act
        using var response = await client.PostAsync(url, new FormUrlEncodedContent(values));

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.NotFound);
        await Assert.That(tracker.Calls).IsEqualTo(0);
    }

    [Test]
    public async Task DirectAction_GetRequest_ReturnsNotFound()
    {
        // Arrange
        var tracker = new ActionTracker();
        await using var sut = await StellarAdminTestHost.CreateAsync(
            resource =>
                resource.Actions(actions => actions.AddAction<ClearCacheHandler>("clear-cache")),
            configureServices: services => services.AddSingleton(tracker)
        );
        using var client = sut.CreateClient();

        // Act
        using var response = await client.GetAsync("/stellaradmin/products/action/clear-cache");

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task ActionResult_Redirect_RedirectsToTargetUrlAndQueuesToast()
    {
        // Arrange
        var tracker = new ActionTracker
        {
            NextResult = ResourceActionResult.Redirect(
                "/stellaradmin/products/edit/99",
                "Duplicated."
            ),
        };
        await using var sut = await StellarAdminTestHost.CreateAsync(
            resource =>
                resource.Actions(actions =>
                    actions.AddAction<ClearCacheHandler>("duplicate-default")
                ),
            configureServices: services => services.AddSingleton(tracker)
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client);
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "/stellaradmin/products/action/duplicate-default"
        )
        {
            Content = new FormUrlEncodedContent(values),
        };
        request.Headers.Add("HX-Request", "true");
        request.Headers.Add("Sec-Fetch-Mode", "cors");

        // Act
        using var response = await client.SendAsync(request);
        var redirectUrl = response.Headers.GetValues("HX-Redirect").Single();
        var nextDocument = await client.GetDocumentAsync("/stellaradmin/products");

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(redirectUrl).IsEqualTo("/stellaradmin/products/edit/99");
        await Assert.That(response.Headers.Contains("SA-Toasts")).IsFalse();
        await Assert.That(nextDocument.Body!.InnerHtml).Contains("Duplicated.");
    }

    [Test]
    public async Task ActionResult_RedirectToIndex_RedirectsToIndexFromEditOrigin()
    {
        // Arrange
        var state = new ProductState([new(7, "Notebook", 8.50m)]);
        var tracker = new ActionTracker
        {
            NextResult = ResourceActionResult.RedirectToIndex("Product archived."),
        };
        await using var sut = await StellarAdminTestHost.CreateAsync(
            state,
            resource =>
            {
                resource.UseKey(product => product.Id);
                resource.Actions(actions =>
                    actions.AddRecordAction<ToggleProductHandler>("archive")
                );
            },
            configureServices: services => services.AddSingleton(tracker)
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client);
        values["origin"] = "edit";

        // Act
        using var response = await client.PostAsync(
            "/stellaradmin/products/action/archive?key=7",
            new FormUrlEncodedContent(values)
        );

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
        await Assert
            .That(response.Headers.Location?.OriginalString)
            .IsEqualTo("/stellaradmin/products");
    }

    [Test]
    public async Task ActionResult_NotFound_Returns404()
    {
        // Arrange
        var state = new ProductState([new(7, "Notebook", 8.50m)]);
        var tracker = new ActionTracker { NextResult = ResourceActionResult.NotFound() };
        await using var sut = await StellarAdminTestHost.CreateAsync(
            state,
            resource =>
            {
                resource.UseKey(product => product.Id);
                resource.Actions(actions =>
                    actions.AddRecordAction<ToggleProductHandler>("toggle")
                );
            },
            configureServices: services => services.AddSingleton(tracker)
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client);

        // Act
        using var response = await client.PostAsync(
            "/stellaradmin/products/action/toggle?key=7",
            new FormUrlEncodedContent(values)
        );

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task ActionResult_Forbidden_Returns403()
    {
        // Arrange
        var state = new ProductState([new(7, "Notebook", 8.50m)]);
        var tracker = new ActionTracker { NextResult = ResourceActionResult.Forbidden() };
        await using var sut = await StellarAdminTestHost.CreateAsync(
            state,
            resource =>
            {
                resource.UseKey(product => product.Id);
                resource.Actions(actions =>
                    actions.AddRecordAction<ToggleProductHandler>("toggle")
                );
            },
            configureServices: services =>
            {
                TestAuthenticationHandler.Register(services);
                services.AddSingleton(tracker);
            }
        );
        using var client = sut.CreateClient();
        TestAuthenticationHandler.SignIn(client, "ada", "Staff");
        var values = await PrepareForm(client);

        // Act
        using var response = await client.PostAsync(
            "/stellaradmin/products/action/toggle?key=7",
            new FormUrlEncodedContent(values)
        );

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Forbidden);
    }

    [Test]
    public async Task DirectAction_ValidationFailedOnHtmxPost_Returns422WithErrors()
    {
        // Arrange
        var tracker = new ActionTracker
        {
            NextResult = ResourceActionResult.ValidationFailed(null, "Cannot clear cache now."),
        };
        await using var sut = await StellarAdminTestHost.CreateAsync(
            resource =>
                resource.Actions(actions => actions.AddAction<ClearCacheHandler>("clear-cache")),
            configureServices: services => services.AddSingleton(tracker)
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client);
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "/stellaradmin/products/action/clear-cache"
        )
        {
            Content = new FormUrlEncodedContent(values),
        };
        request.Headers.Add("HX-Request", "true");

        // Act
        using var response = await client.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.UnprocessableEntity);
        using var json = JsonDocument.Parse(body);
        var errors = json
            .RootElement.GetProperty("errors")
            .EnumerateArray()
            .Select(element => element.GetString())
            .ToArray();
        await Assert.That(errors).IsEquivalentTo(["Cannot clear cache now."]);
    }

    [Test]
    public async Task DirectAction_HandlerThrowsOnHtmxPost_Returns422WithGenericError()
    {
        // Arrange
        var tracker = new ActionTracker { ThrowException = true };
        await using var sut = await StellarAdminTestHost.CreateAsync(
            resource =>
                resource.Actions(actions => actions.AddAction<ClearCacheHandler>("clear-cache")),
            configureServices: services => services.AddSingleton(tracker)
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client);
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "/stellaradmin/products/action/clear-cache"
        )
        {
            Content = new FormUrlEncodedContent(values),
        };
        request.Headers.Add("HX-Request", "true");

        // Act
        using var response = await client.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.UnprocessableEntity);
        await Assert.That(body).Contains("This action couldn't be completed. Try again.");
    }

    [Test]
    public async Task FormRecordAction_GetRequest_RendersModalFormWithInitializedValues()
    {
        // Arrange
        var state = new ProductState([new(7, "Notebook", 8.50m)]);
        var tracker = new ActionTracker();
        await using var sut = await StellarAdminTestHost.CreateAsync(
            state,
            resource =>
            {
                resource.UseKey(product => product.Id);
                resource.Actions(actions =>
                    actions.AddRecordAction<ArchiveInput, ArchiveProductHandler>(
                        "archive",
                        action =>
                        {
                            action.Label = "Archive";
                            action.Destructive = true;
                            action.Form(form =>
                            {
                                form.Title = "Archive product";
                                form.Description = "Tell us why you are archiving this product.";
                                form.SubmitLabel = "Archive now";
                                form.CancelLabel = "Keep";
                                form.Fields(fields => fields.Add(input => input.Reason));
                            });
                        }
                    )
                );
            },
            configureServices: services => services.AddSingleton(tracker)
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync(
            "/stellaradmin/products/action/archive?key=7&origin=view"
        );

        // Assert
        await Assert
            .That(document.QuerySelector("ui-dialog-title")?.TextContent.Trim())
            .IsEqualTo("Archive product");
        await Assert
            .That(document.QuerySelector("ui-dialog-description")?.TextContent.Trim())
            .IsEqualTo("Tell us why you are archiving this product.");
        await Assert
            .That(document.QuerySelector("input[name='Entity.Reason']")?.GetAttribute("value"))
            .IsEqualTo("Default for 7");
        await Assert
            .That(document.QuerySelector("[data-action-form='submit']")?.TextContent.Trim())
            .IsEqualTo("Archive now");
        await Assert
            .That(document.QuerySelector("form")?.GetAttribute("action"))
            .IsEqualTo("/stellaradmin/products/action/archive?key=7&origin=view");
    }

    [Test]
    public async Task FormRecordAction_ValidHtmxPost_BindsInputExecutesHandlerAndReturnsHxRedirect()
    {
        // Arrange
        var state = new ProductState([new(7, "Notebook", 8.50m)]);
        var tracker = new ActionTracker();
        await using var sut = await StellarAdminTestHost.CreateAsync(
            state,
            resource =>
            {
                resource.UseKey(product => product.Id);
                resource.Actions(actions =>
                    actions.AddRecordAction<ArchiveInput, ArchiveProductHandler>(
                        "archive",
                        action =>
                            action.Form(form =>
                                form.Fields(fields => fields.Add(input => input.Reason))
                            )
                    )
                );
            },
            configureServices: services => services.AddSingleton(tracker)
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(
            client,
            "/stellaradmin/products/action/archive?key=7&origin=edit"
        );
        values["Entity.Reason"] = "Discontinued by supplier";
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "/stellaradmin/products/action/archive?key=7&origin=edit"
        )
        {
            Content = new FormUrlEncodedContent(values),
        };
        request.Headers.Add("HX-Request", "true");
        request.Headers.Add("Sec-Fetch-Mode", "cors");

        // Act
        using var response = await client.SendAsync(request);
        var redirectUrl = response.Headers.GetValues("HX-Redirect").Single();
        var nextDocument = await client.GetDocumentAsync(redirectUrl);

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(redirectUrl).IsEqualTo("/stellaradmin/products");
        await Assert.That(response.Headers.Contains("SA-Toasts")).IsFalse();
        await Assert.That(nextDocument.Body!.InnerHtml).Contains("Archived 7.");
        await Assert.That(tracker.Calls).IsEqualTo(1);
        await Assert.That(tracker.LastKey).IsEqualTo("7");
        await Assert.That(tracker.LastReason).IsEqualTo("Discontinued by supplier");
    }

    [Test]
    public async Task FormRecordAction_InvalidInput_RerendersFormWithFieldErrorsWithoutCallingHandler()
    {
        // Arrange
        var state = new ProductState([new(7, "Notebook", 8.50m)]);
        var tracker = new ActionTracker();
        await using var sut = await StellarAdminTestHost.CreateAsync(
            state,
            resource =>
            {
                resource.UseKey(product => product.Id);
                resource.Actions(actions =>
                    actions.AddRecordAction<ArchiveInput, ArchiveProductHandler>(
                        "archive",
                        action =>
                            action.Form(form =>
                                form.Fields(fields => fields.Add(input => input.Reason))
                            )
                    )
                );
            },
            configureServices: services => services.AddSingleton(tracker)
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products/action/archive?key=7");
        values["Entity.Reason"] = "";
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "/stellaradmin/products/action/archive?key=7"
        )
        {
            Content = new FormUrlEncodedContent(values),
        };
        request.Headers.Add("HX-Request", "true");

        // Act
        using var response = await client.SendAsync(request);
        var html = await response.Content.ReadAsStringAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(response.Headers.Contains("HX-Redirect")).IsFalse();
        await Assert.That(tracker.Calls).IsEqualTo(0);
        await Assert.That(html).Contains("Reason is required.");
    }

    [Test]
    public async Task FormAction_ResourceValidatorFails_RunsWithActionOperationAndSkipsHandler()
    {
        // Arrange
        var tracker = new ActionTracker();
        var validator = new ArchiveInputValidator();
        await using var sut = await StellarAdminTestHost.CreateAsync(
            resource =>
                resource.Actions(actions =>
                    actions.AddAction<ArchiveInput, BulkArchiveHandler>(
                        "bulk-archive",
                        action =>
                            action.Form(form =>
                                form.Fields(fields => fields.Add(input => input.Reason))
                            )
                    )
                ),
            configureServices: services =>
            {
                services.AddSingleton(tracker);
                services.AddSingleton<IResourceValidator<ArchiveInput>>(validator);
            }
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products/action/bulk-archive");
        values["Entity.Reason"] = "forbidden-word";
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "/stellaradmin/products/action/bulk-archive"
        )
        {
            Content = new FormUrlEncodedContent(values),
        };
        request.Headers.Add("HX-Request", "true");

        // Act
        using var response = await client.SendAsync(request);
        var html = await response.Content.ReadAsStringAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(response.Headers.Contains("HX-Redirect")).IsFalse();
        await Assert.That(validator.LastOperation).IsEqualTo(ResourceValidationOperation.Action);
        await Assert.That(tracker.Calls).IsEqualTo(0);
        await Assert.That(html).Contains("Reason cannot contain forbidden words.");
    }

    [Test]
    public async Task FormRecordAction_HandlerReturnsValidationFailed_RerendersFormWithError()
    {
        // Arrange
        var state = new ProductState([new(7, "Notebook", 8.50m)]);
        var tracker = new ActionTracker
        {
            NextResult = ResourceActionResult.ValidationFailed(
                nameof(ArchiveInput.Reason),
                "Provide a more detailed reason."
            ),
        };
        await using var sut = await StellarAdminTestHost.CreateAsync(
            state,
            resource =>
            {
                resource.UseKey(product => product.Id);
                resource.Actions(actions =>
                    actions.AddRecordAction<ArchiveInput, ArchiveProductHandler>(
                        "archive",
                        action =>
                            action.Form(form =>
                                form.Fields(fields => fields.Add(input => input.Reason))
                            )
                    )
                );
            },
            configureServices: services => services.AddSingleton(tracker)
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products/action/archive?key=7");
        values["Entity.Reason"] = "ok";
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "/stellaradmin/products/action/archive?key=7"
        )
        {
            Content = new FormUrlEncodedContent(values),
        };
        request.Headers.Add("HX-Request", "true");

        // Act
        using var response = await client.SendAsync(request);
        var html = await response.Content.ReadAsStringAsync();
        var document = await new HtmlParser().ParseDocumentAsync(html);

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(response.Headers.Contains("HX-Redirect")).IsFalse();
        await Assert.That(tracker.Calls).IsEqualTo(1);
        await Assert.That(document.Body?.TextContent).Contains("Provide a more detailed reason.");
    }

    [Test]
    [Arguments("5", HttpStatusCode.NotFound, 0)]
    [Arguments("999", HttpStatusCode.NotFound, 0)]
    [Arguments("10", HttpStatusCode.Redirect, 1)]
    public async Task RecordAction_WithVisibleWhen_BlocksHiddenOrMissingRecords(
        string key,
        HttpStatusCode expectedStatus,
        int expectedCalls
    )
    {
        // Arrange
        var state = new ProductState([
            new(5, "Cheap Pencil", 2.00m),
            new(10, "Expensive Pen", 25.00m),
        ]);
        var tracker = new ActionTracker();
        await using var sut = await StellarAdminTestHost.CreateAsync(
            state,
            resource =>
            {
                resource.UseKey(product => product.Id);
                resource.Actions(actions =>
                    actions.AddRecordAction<ToggleProductHandler>(
                        "discount",
                        action => action.VisibleWhen(product => product.Price > 10m)
                    )
                );
            },
            configureServices: services => services.AddSingleton(tracker)
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client);

        // Act
        using var response = await client.PostAsync(
            $"/stellaradmin/products/action/discount?key={key}",
            new FormUrlEncodedContent(values)
        );

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(expectedStatus);
        await Assert.That(tracker.Calls).IsEqualTo(expectedCalls);
    }

    [Test]
    public async Task FormRecordAction_WithVisibleWhen_BlocksGetForHiddenRecord()
    {
        // Arrange
        var state = new ProductState([new(5, "Cheap Pencil", 2.00m)]);
        var tracker = new ActionTracker();
        await using var sut = await StellarAdminTestHost.CreateAsync(
            state,
            resource =>
            {
                resource.UseKey(product => product.Id);
                resource.Actions(actions =>
                    actions.AddRecordAction<ArchiveInput, ArchiveProductHandler>(
                        "archive",
                        action =>
                        {
                            action.VisibleWhen(product => product.Price > 10m);
                            action.Form(form =>
                                form.Fields(fields => fields.Add(input => input.Reason))
                            );
                        }
                    )
                );
            },
            configureServices: services => services.AddSingleton(tracker)
        );
        using var client = sut.CreateClient();

        // Act
        using var response = await client.GetAsync("/stellaradmin/products/action/archive?key=5");

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.NotFound);
    }

    [Test]
    [Arguments(null, HttpStatusCode.Unauthorized, 0)]
    [Arguments("Staff", HttpStatusCode.Forbidden, 0)]
    [Arguments("Pricing", HttpStatusCode.Redirect, 1)]
    public async Task Action_WithRequireAuthorization_EnforcesPolicyOnPost(
        string? role,
        HttpStatusCode expectedStatus,
        int expectedCalls
    )
    {
        // Arrange
        var tracker = new ActionTracker();
        await using var sut = await StellarAdminTestHost.CreateAsync(
            resource =>
                resource.Actions(actions =>
                    actions.AddAction<ClearCacheHandler>(
                        "clear-cache",
                        action =>
                            action.RequireAuthorization(policy => policy.RequireRole("Pricing"))
                    )
                ),
            configureServices: services =>
            {
                TestAuthenticationHandler.Register(services);
                services.AddSingleton(tracker);
            }
        );
        using var client = sut.CreateClient();
        if (role is not null)
        {
            TestAuthenticationHandler.SignIn(client, "ada", role);
        }

        var values = await PrepareForm(client);

        // Act
        using var response = await client.PostAsync(
            "/stellaradmin/products/action/clear-cache",
            new FormUrlEncodedContent(values)
        );

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(expectedStatus);
        await Assert.That(tracker.Calls).IsEqualTo(expectedCalls);
    }

    [Test]
    [Arguments(null, HttpStatusCode.Unauthorized)]
    [Arguments("Staff", HttpStatusCode.Forbidden)]
    [Arguments("Pricing", HttpStatusCode.OK)]
    public async Task FormAction_WithRequireAuthorization_EnforcesPolicyOnGet(
        string? role,
        HttpStatusCode expectedStatus
    )
    {
        // Arrange
        var tracker = new ActionTracker();
        await using var sut = await StellarAdminTestHost.CreateAsync(
            resource =>
                resource.Actions(actions =>
                    actions.AddAction<ArchiveInput, BulkArchiveHandler>(
                        "bulk-archive",
                        action =>
                        {
                            action.RequireAuthorization(policy => policy.RequireRole("Pricing"));
                            action.Form(form =>
                                form.Fields(fields => fields.Add(input => input.Reason))
                            );
                        }
                    )
                ),
            configureServices: services =>
            {
                TestAuthenticationHandler.Register(services);
                services.AddSingleton(tracker);
            }
        );
        using var client = sut.CreateClient();
        if (role is not null)
        {
            TestAuthenticationHandler.SignIn(client, "ada", role);
        }

        // Act
        using var response = await client.GetAsync("/stellaradmin/products/action/bulk-archive");

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(expectedStatus);
    }

    [Test]
    public async Task FormAction_WithLookupField_SearchesItemsAndEnforcesActionAuthorization()
    {
        // Arrange
        var tracker = new ActionTracker();
        await using var sut = await StellarAdminTestHost.CreateAsync(
            resource =>
                resource.Actions(actions =>
                    actions.AddAction<ArchiveInput, BulkArchiveHandler>(
                        "bulk-archive",
                        action =>
                        {
                            action.RequireAuthorization(policy => policy.RequireRole("Pricing"));
                            action.Form(form =>
                                form.Fields(fields =>
                                    fields
                                        .Add(input => input.Reason)
                                        .UseLookupSelectEditor(lookup =>
                                            lookup.UseSource<ReasonLookupSource>()
                                        )
                                )
                            );
                        }
                    )
                ),
            configureServices: services =>
            {
                TestAuthenticationHandler.Register(services);
                services.AddSingleton(tracker);
            }
        );
        using var authorizedClient = sut.CreateClient();
        TestAuthenticationHandler.SignIn(authorizedClient, "ada", "Pricing");
        using var unauthorizedClient = sut.CreateClient();
        TestAuthenticationHandler.SignIn(unauthorizedClient, "bob", "Staff");

        // Act
        using var modalResponse = await authorizedClient.GetAsync(
            "/stellaradmin/products/action/bulk-archive"
        );
        var modalHtml = await modalResponse.Content.ReadAsStringAsync();
        using var lookupResponse = await authorizedClient.GetAsync(
            "/stellaradmin/products/lookupselect?form=action:bulk-archive&field=Reason&term=dup"
        );
        var lookupHtml = await lookupResponse.Content.ReadAsStringAsync();
        using var unauthorizedLookup = await unauthorizedClient.GetAsync(
            "/stellaradmin/products/lookupselect?form=action:bulk-archive&field=Reason&term=dup"
        );

        // Assert
        await Assert.That(modalResponse.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(modalHtml).Contains("action%3Abulk-archive");
        await Assert.That(lookupResponse.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(lookupHtml).Contains("Duplicate record");
        await Assert.That(unauthorizedLookup.StatusCode).IsEqualTo(HttpStatusCode.NotFound);
    }

    private sealed class ReasonLookupSource : LookupSource<string, string>
    {
        private static readonly string[] Reasons = ["Duplicate record", "Out of stock"];

        public override string GetTitle(string item) => item;

        public override string GetValue(string item) => item;

        public override Task<IReadOnlyCollection<string>> FindAsync(
            IReadOnlyCollection<string> values,
            CancellationToken cancellationToken
        ) =>
            Task.FromResult<IReadOnlyCollection<string>>(
                Reasons.Where(reason => values.Contains(reason)).ToArray()
            );

        public override Task<LookupPage<string>> SearchAsync(
            LookupQuery query,
            CancellationToken cancellationToken
        )
        {
            var matches = Reasons
                .Where(reason =>
                    string.IsNullOrEmpty(query.Term)
                    || reason.Contains(query.Term, StringComparison.OrdinalIgnoreCase)
                )
                .ToArray();

            return Task.FromResult(new LookupPage<string>(matches, HasMore: false));
        }
    }

    private sealed class ActionTracker
    {
        public int Calls { get; set; }

        public string? LastKey { get; set; }

        public string? LastReason { get; set; }

        public ResourceActionResult? NextResult { get; set; }

        public bool ThrowException { get; set; }
    }

    private sealed class ArchiveInput
    {
        [Required(ErrorMessage = "Reason is required.")]
        public string Reason { get; set; } = "";
    }

    private sealed class ArchiveInputValidator : IResourceValidator<ArchiveInput>
    {
        public ResourceValidationOperation? LastOperation { get; private set; }

        public Task ValidateAsync(
            ResourceValidationContext<ArchiveInput> context,
            CancellationToken cancellationToken = default
        )
        {
            LastOperation = context.Operation;
            if (context.Resource.Reason.Contains("forbidden", StringComparison.OrdinalIgnoreCase))
            {
                context.Fail(nameof(ArchiveInput.Reason), "Reason cannot contain forbidden words.");
            }

            return Task.CompletedTask;
        }
    }

    private sealed class ArchiveProductHandler(ActionTracker tracker)
        : IRecordActionHandler<Product, ArchiveInput>,
            IRecordActionFormInitializer<Product, ArchiveInput>
    {
        public Task InitializeAsync(
            RecordActionContext<ArchiveInput> context,
            CancellationToken cancellationToken = default
        )
        {
            context.Input.Reason = $"Default for {context.Key}";
            return Task.CompletedTask;
        }

        public Task<ResourceActionResult> ExecuteAsync(
            RecordActionContext<ArchiveInput> context,
            CancellationToken cancellationToken = default
        )
        {
            tracker.Calls++;
            tracker.LastKey = context.Key;
            tracker.LastReason = context.Input.Reason;
            return Task.FromResult(
                tracker.NextResult
                    ?? ResourceActionResult.RedirectToIndex($"Archived {context.Key}.")
            );
        }
    }

    private sealed class BulkArchiveHandler(ActionTracker tracker)
        : IResourceActionHandler<ArchiveInput>
    {
        public Task<ResourceActionResult> ExecuteAsync(
            ResourceActionContext<ArchiveInput> context,
            CancellationToken cancellationToken = default
        )
        {
            tracker.Calls++;
            tracker.LastReason = context.Input.Reason;
            return Task.FromResult(
                tracker.NextResult ?? ResourceActionResult.Success("Bulk archived.")
            );
        }
    }

    private sealed class ClearCacheHandler(ActionTracker tracker) : IResourceActionHandler
    {
        public Task<ResourceActionResult> ExecuteAsync(
            ResourceActionContext context,
            CancellationToken cancellationToken = default
        )
        {
            if (tracker.ThrowException)
            {
                throw new InvalidOperationException("Boom");
            }

            tracker.Calls++;
            return Task.FromResult(
                tracker.NextResult ?? ResourceActionResult.Success("Cache cleared.")
            );
        }
    }

    private sealed class ToggleProductHandler(ActionTracker tracker) : IRecordActionHandler<Product>
    {
        public Task<ResourceActionResult> ExecuteAsync(
            RecordActionContext context,
            CancellationToken cancellationToken = default
        )
        {
            tracker.Calls++;
            tracker.LastKey = context.Key;
            return Task.FromResult(
                tracker.NextResult ?? ResourceActionResult.Success($"Toggled {context.Key}.")
            );
        }
    }
}
