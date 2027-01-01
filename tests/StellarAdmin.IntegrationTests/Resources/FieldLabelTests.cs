using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using StellarAdmin.IntegrationTests.Fixtures;
using StellarAdmin.IntegrationTests.Infrastructure;
using StellarAdmin.Resources;
using StellarAdmin.Resources.Builders;
using StellarAdmin.Resources.Editors;
using StellarAdmin.Testing;
using static StellarAdmin.Testing.FormTestHelpers;

namespace StellarAdmin.IntegrationTests.Resources;

public class FieldLabelTests
{
    [Test]
    [Arguments("LeadPassenger", "Lead traveller")]
    [Arguments("DepartureDate", "Departure Date")]
    [Arguments("PassengerCount", "Passenger Count")]
    [Arguments("ReferenceCode", "Reference Code")]
    [Arguments("SupplierId", "Supplier")]
    [Arguments("Billing_Street", "Billing street")]
    [Arguments("Shipping_Street", "Shipping street")]
    public async Task CreateForm_LabelsFieldsByTitleDisplayNameResourceOrSplitName(
        string id,
        string label
    )
    {
        // Arrange
        await using var sut = await CreateHost();
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        await Assert
            .That(document.RequiredElement($"label[for='Entity_{id}']").TextContent.Trim())
            .IsEqualTo(label);
    }

    [Test]
    public async Task InvalidSubmission_NamesEachFieldInItsMessagesAsItsLabel()
    {
        // Arrange
        await using var sut = await CreateHost();
        using var client = sut.CreateClient();
        var values = await PrepareForm(client);
        values["Entity.LeadPassenger"] = "";
        values["Entity.DepartureDate"] = "soon";
        values["Entity.PassengerCount"] = "12";
        values["Entity.ReferenceCode"] = "";
        values["Entity.SupplierId"] = "first";
        values["Entity.Billing.Street"] = "";
        values["Entity.Shipping.Street"] = "";
        using var content = new FormUrlEncodedContent(values);

        // Act
        using var response = await client.PostAsync("/stellaradmin/products/create", content);
        var document = await response.ReadDocumentAsync();

        // Assert
        string Error(string field) =>
            document.RequiredElement($"[data-valmsg-for='Entity.{field}']").TextContent.Trim();
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert
            .That(Error("LeadPassenger"))
            .IsEqualTo("The Lead traveller field is required.");
        await Assert
            .That(Error("DepartureDate"))
            .IsEqualTo("The value 'soon' is not valid for Departure Date.");
        await Assert
            .That(Error("PassengerCount"))
            .IsEqualTo("The field Passenger Count must be between 1 and 9.");
        await Assert
            .That(Error("ReferenceCode"))
            .IsEqualTo("The Reference Code field is required.");
        await Assert
            .That(Error("SupplierId"))
            .IsEqualTo("The value 'first' is not valid for Supplier.");
        await Assert
            .That(Error("Billing.Street"))
            .IsEqualTo("The Billing street field is required.");
        await Assert
            .That(Error("Shipping.Street"))
            .IsEqualTo("The Shipping street field is required.");
    }

    [Test]
    public async Task DisplayField_WithoutTitle_IsLabelledBySplitName()
    {
        // Arrange
        await using var sut = await CreateHost(fields =>
            fields.AddDisplayField(model => model.DepartureDate)
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        await Assert
            .That(document.RequiredElement("[data-slot='display-field-label']").TextContent.Trim())
            .IsEqualTo("Departure Date");
    }

    [Test]
    public async Task HideLabel_OnCreateAndEditForms_VisuallyHidesLabelAndPreservesValidationName()
    {
        // Arrange
        await using var sut = await StellarAdminTestHost.CreateAsync(
            new ProductState([new(1, "Widget", 9.99m)]),
            resource =>
            {
                resource.UseKey(product => product.Id);
                resource.AllowCreate(create =>
                    create.Fields(fields =>
                    {
                        var name = fields.Add(product => product.Name).HideLabel();
                        name.Title = "Product title";
                        fields.Add(product => product.Price).HideLabel();
                        fields.AddDisplayField(product => product.Id).HideLabel();
                    })
                );
                resource.AllowEdit(edit =>
                    edit.Fields(fields =>
                    {
                        fields.Add(product => product.Name).UseTextareaEditor().HideLabel();
                        fields
                            .Add(product => product.Price)
                            .UseTextInputEditor(text => text.Prefix = "$")
                            .HideLabel();
                    })
                );
            }
        );
        using var client = sut.CreateClient();

        // Act
        var createDoc = await client.GetDocumentAsync("/stellaradmin/products/create");
        var editDoc = await client.GetDocumentAsync("/stellaradmin/products/edit/1");
        var values = await PrepareForm(client);
        values["Entity.Name"] = "";
        values["Entity.Price"] = "9.99";
        using var content = new FormUrlEncodedContent(values);
        using var invalidResponse = await client.PostAsync(
            "/stellaradmin/products/create",
            content
        );
        var invalidDoc = await invalidResponse.ReadDocumentAsync();

        // Assert
        var createNameLabel = createDoc.RequiredElement("label[for='Entity_Name']");
        var createPriceLabel = createDoc.RequiredElement("label[for='Entity_Price']");
        var createDisplayField = createDoc.RequiredElement("[data-slot='display-field']");
        var editNameLabel = editDoc.RequiredElement("label[for='Entity_Name']");
        var editPriceLabel = editDoc.RequiredElement("label[for='Entity_Price']");

        await Assert.That(createNameLabel.ClassList.Contains("sr-only")).IsTrue();
        await Assert.That(createNameLabel.TextContent.Trim()).IsEqualTo("Product title");
        await Assert.That(createPriceLabel.ClassList.Contains("sr-only")).IsTrue();
        await Assert
            .That(createDisplayField.ClassList.Contains("sa-display-field-label-hidden"))
            .IsTrue();
        await Assert
            .That(
                createDisplayField
                    .QuerySelector("[data-slot='display-field-label']")!
                    .TextContent.Trim()
            )
            .IsEqualTo("Id");
        await Assert.That(editNameLabel.ClassList.Contains("sr-only")).IsTrue();
        await Assert.That(editPriceLabel.ClassList.Contains("sr-only")).IsTrue();
        await Assert
            .That(invalidDoc.RequiredElement("[data-valmsg-for='Entity.Name']").TextContent.Trim())
            .IsEqualTo("The Product title field is required.");
    }

    [Test]
    public async Task HideLabel_OnViewPage_VisuallyHidesDisplayFieldLabel()
    {
        // Arrange
        await using var sut = await StellarAdminTestHost.CreateAsync(
            new ProductState([new(1, "Widget", 9.99m)]),
            resource =>
            {
                resource.UseKey(product => product.Id);
                resource.AllowView(view =>
                    view.Fields(fields =>
                    {
                        fields.AddSection(
                            "Overview",
                            section =>
                            {
                                section.Add(product => product.Name).HideLabel();
                                section.Add(product => product.Price);
                            }
                        );
                    })
                );
            }
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/view/1");

        // Assert
        var displayFields = document.QuerySelectorAll("[data-slot='display-field']");
        await Assert.That(displayFields.Length).IsEqualTo(2);
        await Assert
            .That(displayFields[0].ClassList.Contains("sa-display-field-label-hidden"))
            .IsTrue();
        await Assert
            .That(
                displayFields[0]
                    .QuerySelector("[data-slot='display-field-label']")!
                    .TextContent.Trim()
            )
            .IsEqualTo("Product name");
        await Assert
            .That(displayFields[1].ClassList.Contains("sa-display-field-label-hidden"))
            .IsFalse();
    }

    [Test]
    public async Task HideLabel_OnCheckboxAndToggleEditors_KeepsLabelVisible()
    {
        // Arrange
        await using var sut = await StellarAdminTestHost.CreateAsync(
            resource =>
                resource.AllowCreate<FlagModel, FlagHandler>(create =>
                    create.Fields(fields =>
                    {
                        fields.Add(model => model.IsEnabled).UseCheckboxEditor().HideLabel();
                        fields.Add(model => model.IsFeatured).UseToggleEditor().HideLabel();
                    })
                ),
            configureServices: services => services.AddSingleton<FlagHandler>()
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        var checkboxLabel = document.RequiredElement("label[for='Entity_IsEnabled']");
        var toggleLabel = document.RequiredElement("label[for='Entity_IsFeatured']");
        await Assert.That(checkboxLabel.ClassList.Contains("sr-only")).IsFalse();
        await Assert.That(toggleLabel.ClassList.Contains("sr-only")).IsFalse();
    }

    private static Task<WebApplication> CreateHost(
        Action<ResourceFieldsBuilder<FieldLabelsModel>>? configureFields = null
    ) =>
        StellarAdminTestHost.CreateAsync(
            resource =>
                resource.AllowCreate<FieldLabelsModel, FieldLabelsHandler>(create =>
                    create.Fields(
                        configureFields
                            ?? (
                                fields =>
                                {
                                    fields.Add(model => model.LeadPassenger).Title =
                                        "Lead traveller";
                                    fields.Add(model => model.DepartureDate);
                                    fields.Add(model => model.PassengerCount);
                                    fields.Add(model => model.ReferenceCode);
                                    fields
                                        .Add(model => model.SupplierId)
                                        .UseNativeSelectEditor(select =>
                                            select.UseResource<Supplier>()
                                        );
                                    fields.Add(model => model.Billing.Street).Title =
                                        "Billing street";
                                    fields.Add(model => model.Shipping.Street).Title =
                                        "Shipping street";
                                }
                            )
                    )
                ),
            admin =>
                admin.AddResource<Supplier>(supplier =>
                {
                    supplier.UseDataSource<SupplierDataSource>();
                    supplier.UseKey(item => item.Id);
                }),
            services => services.AddSingleton<SupplierStore>().AddSingleton<SupplierDataSource>()
        );

    private sealed class FlagModel
    {
        public bool IsEnabled { get; set; }

        public bool IsFeatured { get; set; }
    }

    private sealed class FlagHandler : IResourceCreateHandler<FlagModel>
    {
        public Task<ResourceOperationResult> CreateAsync(
            FlagModel model,
            CancellationToken cancellationToken
        ) => Task.FromResult(ResourceOperationResult.Success());
    }
}
