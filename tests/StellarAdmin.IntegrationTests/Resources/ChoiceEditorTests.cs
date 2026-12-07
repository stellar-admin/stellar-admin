using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.DependencyInjection;
using StellarAdmin.IntegrationTests.Fixtures;
using StellarAdmin.IntegrationTests.Infrastructure;
using StellarAdmin.Resources;
using StellarAdmin.Resources.Builders;
using StellarAdmin.Resources.Editors;
using StellarAdmin.Testing;
using StellarAdmin.UI;
using TUnit.Assertions.Enums;
using static StellarAdmin.Testing.FormTestHelpers;

namespace StellarAdmin.IntegrationTests.Resources;

public class ChoiceEditorTests
{
    private static readonly ChoiceItem[] MediaChoices =
    [
        new("aisle", "Aisle") { Media = new ItemMedia.Icon("armchair") },
        new("window", "Window Seat") { Media = new ItemMedia.Avatar(null) },
        new("middle", "Middle") { Media = new ItemMedia.Image("/seats/middle.jpg") },
        new("exit", "Exit row") { Media = new ItemMedia.Code("EXIT") },
    ];

    private static readonly ChoiceItem[] SeatChoices =
    [
        new("aisle", "Aisle"),
        new("window", "Window"),
    ];

    [Test]
    public async Task EnumDataTypeTemplate_RendersSelectWithMemberChoices()
    {
        // Arrange
        await using var sut = await CreateChoiceFieldsHost(fields =>
        {
            fields.Add(model => model.Cabin);
            fields.Add(model => model.OptionalCabin);
        });
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        var cabin = document.RequiredElement("select[name='Entity.Cabin']");
        await Assert
            .That(OptionValues(cabin))
            .IsEquivalentTo(["Economy", "PremiumEconomy", "Business"]);
        await Assert
            .That(cabin.QuerySelector("option[value='PremiumEconomy']")!.TextContent)
            .IsEqualTo("Premium economy");
        await Assert
            .That(cabin.QuerySelector("option[selected]")!.GetAttribute("value"))
            .IsEqualTo("Business");
        var optionalCabin = document.RequiredElement("select[name='Entity.OptionalCabin']");
        await Assert
            .That(OptionValues(optionalCabin))
            .IsEquivalentTo(["", "Economy", "PremiumEconomy", "Business"]);
        await Assert
            .That(optionalCabin.QuerySelector("option[value='']")!.TextContent)
            .IsEqualTo("Not set");
    }

    [Test]
    public async Task FlagsEnumDataTypeTemplate_RendersTextInput()
    {
        // Arrange
        await using var sut = await CreateChoiceFieldsHost(fields =>
            fields.Add(model => model.Extras)
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        var input = document.RequiredElement("input[name='Entity.Extras']");
        await Assert.That(input.GetAttribute("type")).IsEqualTo("text");
    }

    [Test]
    public async Task NullableBooleanDataTypeTemplate_RendersYesNoSelect()
    {
        // Arrange
        await using var sut = await CreateChoiceFieldsHost(fields =>
            fields.Add(model => model.Insured)
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        var select = document.RequiredElement("select[name='Entity.Insured']");
        await Assert.That(OptionValues(select)).IsEquivalentTo(["", "true", "false"]);
        await Assert
            .That(select.QuerySelectorAll("option").Select(option => option.TextContent))
            .IsEquivalentTo(["Not set", "Yes", "No"]);
    }

    [Test]
    public async Task NativeSelectEditor_EmptyChoiceText_ReplacesNotSet()
    {
        // Arrange
        await using var sut = await CreateChoiceFieldsHost(fields =>
            fields
                .Add(model => model.OptionalCabin)
                .UseNativeSelectEditor(select => select.EmptyChoiceText = "Any cabin")
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        await Assert
            .That(
                document
                    .RequiredElement("select[name='Entity.OptionalCabin'] option[value='']")
                    .TextContent
            )
            .IsEqualTo("Any cabin");
    }

    [Test]
    [Arguments(RadioGroupAppearance.Default)]
    [Arguments(RadioGroupAppearance.Cards)]
    public async Task RadioGroupEditor_EnumProperty_RendersChoicesWithDescriptions(
        RadioGroupAppearance appearance
    )
    {
        // Arrange
        await using var sut = await CreateChoiceFieldsHost(fields =>
            fields
                .Add(model => model.Cabin)
                .UseRadioGroupEditor(radio => radio.Appearance = appearance)
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        var radios = document.QuerySelectorAll("input[type='radio'][name='Entity.Cabin']");
        await Assert
            .That(radios.Select(radio => radio.GetAttribute("value")))
            .IsEquivalentTo(["Economy", "PremiumEconomy", "Business"]);
        await Assert
            .That(document.RequiredElement("#Entity_Cabin_Business").HasAttribute("checked"))
            .IsTrue();
        var premium = document
            .RequiredElement("label[for='Entity_Cabin_PremiumEconomy']")
            .Closest(appearance == RadioGroupAppearance.Cards ? "label" : "[data-slot='field']")!;
        await Assert
            .That(premium.RequiredElement("[data-slot='field-description']").TextContent.Trim())
            .IsEqualTo("Extra legroom.");
        // Cards wrap the whole choice, radio included, in its label
        await Assert
            .That(document.RequiredElement("#Entity_Cabin_Economy").Closest("label") is not null)
            .IsEqualTo(appearance == RadioGroupAppearance.Cards);
    }

    [Test]
    public async Task RadioGroupEditor_NullNullableEnum_ChecksEmptyChoice()
    {
        // Arrange
        await using var sut = await CreateChoiceFieldsHost(fields =>
            fields.Add(model => model.OptionalCabin).UseRadioGroupEditor()
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        var radios = document.QuerySelectorAll("input[type='radio'][name='Entity.OptionalCabin']");
        await Assert
            .That(
                radios
                    .Where(radio => radio.HasAttribute("checked"))
                    .Select(radio => radio.GetAttribute("value"))
            )
            .IsEquivalentTo([""]);
        await Assert
            .That(document.RequiredElement("label[for='Entity_OptionalCabin_']").TextContent.Trim())
            .IsEqualTo("Not set");
    }

    [Test]
    public async Task CheckboxGroupEditor_EnumCollection_RendersMemberChoices()
    {
        // Arrange
        await using var sut = await CreateChoiceFieldsHost(fields =>
            fields.Add(model => model.Cabins).UseCheckboxGroupEditor()
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        var checkboxes = document.QuerySelectorAll("input[type='checkbox'][name='Entity.Cabins']");
        await Assert
            .That(checkboxes.Select(checkbox => checkbox.GetAttribute("value")))
            .IsEquivalentTo(["Economy", "PremiumEconomy", "Business"]);
        await Assert
            .That(
                checkboxes
                    .Where(checkbox => checkbox.HasAttribute("checked"))
                    .Select(checkbox => checkbox.GetAttribute("value"))
            )
            .IsEquivalentTo(["Economy", "Business"]);
        await Assert
            .That(
                document
                    .QuerySelectorAll(
                        "[data-slot='checkbox-group'] [data-slot='field-description']"
                    )
                    .Select(description => description.TextContent.Trim())
            )
            .IsEquivalentTo(["Extra legroom."]);
    }

    [Test]
    public async Task CheckboxGroupEditor_CardsAppearance_RendersChoiceCards()
    {
        // Arrange
        await using var sut = await CreateChoiceFieldsHost(fields =>
            fields
                .Add(model => model.Cabins)
                .UseCheckboxGroupEditor(editor => editor.Appearance = CheckboxGroupAppearance.Cards)
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        var cards = document.QuerySelectorAll(
            "[data-slot='checkbox-group'] > label[data-slot='field-label'] > [data-slot='field']"
        );
        await Assert.That(cards.Length).IsEqualTo(3);
    }

    [Test]
    public async Task CheckboxGroupEditor_Columns_WritesColumnsAcrossByDefault()
    {
        // Arrange
        await using var sut = await CreateChoiceFieldsHost(fields =>
            fields.Add(model => model.Cabins).UseCheckboxGroupEditor(editor => editor.Columns(2))
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        var group = document.RequiredElement("[data-slot='checkbox-group']");
        await Assert.That(group.GetAttribute("data-columns")).IsEqualTo("multiple");
        await Assert.That(group.HasAttribute("data-flow")).IsFalse();
        await Assert.That(group.GetAttribute("style")).IsEqualTo("--sa-cols-md:2;--sa-cols-lg:2");
    }

    [Test]
    public async Task CheckboxGroupEditor_ColumnsDown_WritesColumnsAndRows()
    {
        // Arrange
        await using var sut = await CreateChoiceFieldsHost(fields =>
            fields
                .Add(model => model.Cabins)
                .UseCheckboxGroupEditor(editor =>
                {
                    editor.Columns(columns => columns.Small(2).Large(3));
                    editor.Flow = CheckboxGroupFlow.Down;
                })
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        var group = document.RequiredElement("[data-slot='checkbox-group']");
        await Assert.That(group.GetAttribute("data-flow")).IsEqualTo("down");
        await Assert
            .That(group.GetAttribute("style"))
            .IsEqualTo(
                "--sa-cols-sm:2;--sa-cols-md:2;--sa-cols-lg:3;--sa-rows:3;--sa-rows-sm:2;--sa-rows-md:2"
            );
    }

    [Test]
    public async Task CheckboxGroupEditor_WithoutColumns_LeavesOutColumnAttributes()
    {
        // Arrange
        await using var sut = await CreateChoiceFieldsHost(fields =>
            fields.Add(model => model.Cabins).UseCheckboxGroupEditor()
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        var group = document.RequiredElement("[data-slot='checkbox-group']");
        await Assert.That(group.HasAttribute("data-columns")).IsFalse();
        await Assert.That(group.HasAttribute("style")).IsFalse();
    }

    [Test]
    public async Task RadioGroupEditor_Columns_WritesColumnsAcrossByDefault()
    {
        // Arrange
        await using var sut = await CreateChoiceFieldsHost(fields =>
            fields.Add(model => model.Cabin).UseRadioGroupEditor(editor => editor.Columns(2))
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        var group = document.RequiredElement("[data-slot='radio-group']");
        await Assert.That(group.GetAttribute("data-columns")).IsEqualTo("multiple");
        await Assert.That(group.GetAttribute("data-flow")).IsEqualTo("across");
        await Assert.That(group.GetAttribute("style")).IsEqualTo("--sa-cols-md:2;--sa-cols-lg:2");
    }

    [Test]
    public async Task RadioGroupEditor_ColumnsDown_WritesColumnsAndRows()
    {
        // Arrange
        await using var sut = await CreateChoiceFieldsHost(fields =>
            fields
                .Add(model => model.Cabin)
                .UseRadioGroupEditor(editor =>
                {
                    editor.Columns(columns => columns.Small(2).Large(3));
                    editor.Flow = RadioGroupFlow.Down;
                })
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        var group = document.RequiredElement("[data-slot='radio-group']");
        await Assert.That(group.GetAttribute("data-flow")).IsEqualTo("down");
        await Assert
            .That(group.GetAttribute("style"))
            .IsEqualTo(
                "--sa-cols-sm:2;--sa-cols-md:2;--sa-cols-lg:3;--sa-rows:3;--sa-rows-sm:2;--sa-rows-md:2"
            );
    }

    [Test]
    public async Task RadioGroupEditor_WithoutColumns_WritesSingleColumn()
    {
        // Arrange
        await using var sut = await CreateChoiceFieldsHost(fields =>
            fields.Add(model => model.Cabin).UseRadioGroupEditor()
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        var group = document.RequiredElement("[data-slot='radio-group']");
        await Assert.That(group.GetAttribute("data-columns")).IsEqualTo("single");
        await Assert.That(group.HasAttribute("style")).IsFalse();
    }

    [Test]
    public async Task SegmentedControlEditor_RendersSegmentedControlWithChoices()
    {
        // Arrange
        await using var sut = await CreateChoiceFieldsHost(fields =>
        {
            fields.Add(model => model.Cabin).UseSegmentedControlEditor();
            fields
                .Add(model => model.Seat)
                .UseSegmentedControlEditor(toggle =>
                {
                    toggle.ClassNames.Control = "seat-buttons";
                    toggle.UseItems([
                        new SelectListItem("Aisle", "aisle"),
                        new SelectListItem("Window", "window"),
                    ]);
                });
        });
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        var cabinControl = document.RequiredElement("ui-segmented-control[name='Entity.Cabin']");
        var cabins = cabinControl.QuerySelectorAll("ui-segmented-control-item");
        await Assert
            .That(cabins.Select(item => item.GetAttribute("value")))
            .IsEquivalentTo(["Economy", "PremiumEconomy", "Business"]);
        await Assert.That(cabinControl.GetAttribute("default-value")).IsEqualTo("Business");
        await Assert
            .That(cabins.Single(item => item.HasAttribute("data-checked")).GetAttribute("value"))
            .IsEqualTo("Business");
        var seats = document.RequiredElement("ui-segmented-control[name='Entity.Seat']");
        await Assert.That(seats.ClassList.Contains("seat-buttons")).IsTrue();
        await Assert.That(seats.HasAttribute("required")).IsTrue();
        await Assert.That(seats.QuerySelectorAll("ui-segmented-control-item").Length).IsEqualTo(2);
    }

    [Test]
    public async Task ToggleGroupEditor_CollectionProperty_RendersMultipleChips()
    {
        // Arrange
        await using var sut = await CreateChoiceFieldsHost(fields =>
            fields.Add(model => model.Cabins).UseToggleGroupEditor()
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        var group = document.RequiredElement("[data-slot='toggle-group']");
        await Assert.That(group.ClassList.Contains("sa-toggle-chips")).IsTrue();
        var checkboxes = group.QuerySelectorAll("input[type='checkbox'][name='Entity.Cabins']");
        await Assert
            .That(checkboxes.Select(checkbox => checkbox.GetAttribute("value")))
            .IsEquivalentTo(["Economy", "PremiumEconomy", "Business"]);
        await Assert
            .That(
                checkboxes
                    .Where(checkbox => checkbox.HasAttribute("checked"))
                    .Select(checkbox => checkbox.GetAttribute("value"))
            )
            .IsEquivalentTo(["Economy", "Business"]);
        await Assert.That(group.QuerySelectorAll(".sa-toggle-chip-check").Length).IsEqualTo(3);
        await Assert
            .That(group.QuerySelector("input[type='hidden']")?.GetAttribute("name"))
            .IsEqualTo("__sa_checkbox_group.Entity.Cabins");
    }

    [Test]
    public async Task ToggleGroupEditor_JoinedAppearance_RendersSingleJoinedGroup()
    {
        // Arrange
        await using var sut = await CreateChoiceFieldsHost(fields =>
            fields
                .Add(model => model.Cabin)
                .UseToggleGroupEditor(editor => editor.Appearance = ToggleGroupAppearance.Joined)
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        var group = document.RequiredElement("[data-slot='toggle-group']");
        await Assert.That(group.GetAttribute("data-spacing")).IsEqualTo("0");
        await Assert.That(group.ClassList.Contains("sa-toggle-group-wrap")).IsFalse();
        var radios = group.QuerySelectorAll("input[type='radio'][name='Entity.Cabin']");
        await Assert.That(radios.Length).IsEqualTo(3);
        await Assert
            .That(radios.Single(radio => radio.HasAttribute("checked")).GetAttribute("value"))
            .IsEqualTo("Business");
        await Assert.That(group.QuerySelectorAll("input[type='hidden']").Length).IsEqualTo(0);
    }

    [Test]
    public async Task ToggleGroupEditor_NullNullableBoolean_SelectsEmptyChoice()
    {
        // Arrange
        await using var sut = await CreateChoiceFieldsHost(fields =>
            fields
                .Add(model => model.Insured)
                .UseToggleGroupEditor(editor => editor.Appearance = ToggleGroupAppearance.Buttons)
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        var group = document.RequiredElement("[data-slot='toggle-group']");
        await Assert.That(group.ClassList.Contains("sa-toggle-group-wrap")).IsTrue();
        await Assert.That(group.ClassList.Contains("sa-toggle-chips")).IsFalse();
        var radios = group.QuerySelectorAll("input[type='radio'][name='Entity.Insured']");
        await Assert
            .That(radios.Select(radio => radio.GetAttribute("value")))
            .IsEquivalentTo(["", "true", "false"]);
        await Assert
            .That(radios.Single(radio => radio.HasAttribute("checked")).GetAttribute("value"))
            .IsEqualTo("");
    }

    [Test]
    public async Task ToggleGroupEditor_RejectedSubmissionWithNoChips_KeepsEmptySelection()
    {
        // Arrange
        await using var sut = await CreateChoiceFieldsHost(fields =>
        {
            fields.Add(model => model.Cabins).UseToggleGroupEditor();
            fields.Add(model => model.Seat);
        });
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products/create");
        // Turning every chip off posts only the marker the group renders
        values["__sa_checkbox_group.Entity.Cabins"] = "true";
        values["Entity.Seat"] = "";
        using var content = new FormUrlEncodedContent(values);

        // Act
        using var response = await client.PostAsync("/stellaradmin/products/create", content);
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert
            .That(document.QuerySelectorAll("input[name='Entity.Cabins'][checked]").Length)
            .IsEqualTo(0);
    }

    [Test]
    public async Task NativeSelectEditor_GroupedChoices_RendersOptionGroups()
    {
        // Arrange
        await using var sut = await CreateChoiceFieldsHost(fields =>
            fields
                .Add(model => model.Seat)
                .UseNativeSelectEditor(select =>
                    select.UseItems([
                        new ChoiceItem("1a", "1A") { Group = new("Front") },
                        new ChoiceItem("any", "Any seat"),
                        new ChoiceItem("30c", "30C") { Group = new("Back") { Disabled = true } },
                        new ChoiceItem("2b", "2B") { Group = new("Front") },
                    ])
                )
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        var select = document.RequiredElement("select[name='Entity.Seat']");
        await Assert
            .That(OptionValues(select))
            .IsEquivalentTo(["", "1a", "2b", "any", "30c"], CollectionOrdering.Matching);
        await Assert
            .That(select.QuerySelectorAll("optgroup").Select(group => group.GetAttribute("label")))
            .IsEquivalentTo(["Front", "Back"], CollectionOrdering.Matching);
        await Assert
            .That(select.QuerySelectorAll("optgroup[label='Front'] option").Length)
            .IsEqualTo(2);
        await Assert
            .That(select.RequiredElement("optgroup[label='Back']").HasAttribute("disabled"))
            .IsTrue();
    }

    [Test]
    public async Task NativeSelectEditor_EnumGroupNames_RendersOptionGroups()
    {
        // Arrange
        await using var sut = await CreateChoiceFieldsHost(fields =>
            fields.Add(model => model.Meal)
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        var select = document.RequiredElement("select[name='Entity.Meal']");
        await Assert
            .That(
                select
                    .QuerySelectorAll("optgroup[label='Hot'] option")
                    .Select(option => option.GetAttribute("value"))
            )
            .IsEquivalentTo(["Pasta", "Curry"], CollectionOrdering.Matching);
        await Assert
            .That(select.QuerySelectorAll("optgroup[label='Cold'] option").Length)
            .IsEqualTo(1);
    }

    [Test]
    public async Task RadioGroupEditor_SuppliedDescriptions_RendersDescriptions()
    {
        // Arrange
        await using var sut = await CreateChoiceFieldsHost(fields =>
            fields
                .Add(model => model.Seat)
                .UseRadioGroupEditor(radio =>
                    radio.UseItems([
                        new ChoiceItem("aisle", "Aisle") { Description = "Easy to stretch." },
                        new ChoiceItem("window", "Window"),
                    ])
                )
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        await Assert
            .That(
                document
                    .QuerySelectorAll("[data-slot='field-description']")
                    .Select(description => description.TextContent.Trim())
            )
            .Contains("Easy to stretch.");
        await Assert
            .That(document.QuerySelectorAll("input[type=radio][name='Entity.Seat']").Length)
            .IsEqualTo(2);
    }

    [Test]
    public async Task NativeSelectEditor_RequiredUnsetValue_AddsEmptyChoice()
    {
        // Arrange
        await using var sut = await CreateChoiceFieldsHost(fields =>
            fields
                .Add(model => model.Seat)
                .UseNativeSelectEditor(select => select.UseItems(SeatChoices))
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        var select = document.RequiredElement("select[name='Entity.Seat']");
        await Assert
            .That(OptionValues(select))
            .IsEquivalentTo(["", "aisle", "window"], CollectionOrdering.Matching);
        await Assert
            .That(select.RequiredElement("option[value='']").TextContent)
            .IsEqualTo("Not set");
    }

    [Test]
    public async Task NativeSelectEditor_RequiredValueSet_LeavesOutEmptyChoice()
    {
        // Arrange
        await using var sut = await CreateChoiceFieldsHost(fields =>
        {
            fields
                .Add(model => model.Seat)
                .UseNativeSelectEditor(select => select.UseItems(SeatChoices));
            fields.Add(model => model.RequiredCabin);
        });
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products/create");
        values["Entity.Seat"] = "aisle";
        values["Entity.RequiredCabin"] = "";
        using var content = new FormUrlEncodedContent(values);

        // Act
        using var response = await client.PostAsync("/stellaradmin/products/create", content);
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert
            .That(OptionValues(document.RequiredElement("select[name='Entity.Seat']")))
            .IsEquivalentTo(["aisle", "window"], CollectionOrdering.Matching);
        await Assert
            .That(
                document
                    .RequiredElement("select[name='Entity.RequiredCabin'] option[selected]")
                    .GetAttribute("value")
            )
            .IsEqualTo("");
    }

    [Test]
    public async Task RadioGroupEditor_RequiredNullableEnum_LeavesOutEmptyChoice()
    {
        // Arrange
        await using var sut = await CreateChoiceFieldsHost(fields =>
            fields.Add(model => model.RequiredCabin).UseRadioGroupEditor()
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        var radios = document.QuerySelectorAll("input[type=radio][name='Entity.RequiredCabin']");
        await Assert.That(radios.Length).IsEqualTo(3);
        await Assert.That(radios.Any(radio => radio.HasAttribute("checked"))).IsFalse();
    }

    [Test]
    public async Task RadioGroupEditor_OptionalSuppliedChoices_ChecksAddedEmptyChoice()
    {
        // Arrange
        await using var sut = await CreateChoiceFieldsHost(fields =>
            fields
                .Add(model => model.Preference)
                .UseRadioGroupEditor(radio =>
                {
                    radio.UseItems(SeatChoices);
                    radio.EmptyChoiceText = "No preference";
                })
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        var empty = document.RequiredElement(
            "input[type=radio][name='Entity.Preference'][value='']"
        );
        await Assert.That(empty.HasAttribute("checked")).IsTrue();
        await Assert
            .That(document.RequiredElement($"label[for='{empty.Id}']").TextContent.Trim())
            .IsEqualTo("No preference");
    }

    [Test]
    public async Task NativeSelectEditor_SuppliedEmptyChoice_IsNotDuplicated()
    {
        // Arrange
        await using var sut = await CreateChoiceFieldsHost(fields =>
            fields
                .Add(model => model.Preference)
                .UseNativeSelectEditor(select =>
                    select.UseItems([new ChoiceItem("", "Any seat"), .. SeatChoices])
                )
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        var select = document.RequiredElement("select[name='Entity.Preference']");
        await Assert
            .That(OptionValues(select))
            .IsEquivalentTo(["", "aisle", "window"], CollectionOrdering.Matching);
        await Assert
            .That(select.RequiredElement("option[value='']").TextContent)
            .IsEqualTo("Any seat");
    }

    [Test]
    public async Task ChoiceEditor_EmptyChoiceSetting_OverridesAuto()
    {
        // Arrange
        await using var sut = await CreateChoiceFieldsHost(fields =>
        {
            fields
                .Add(model => model.RequiredCabin)
                .UseRadioGroupEditor(radio => radio.EmptyChoice = EmptyChoice.Include);
            fields
                .Add(model => model.OptionalCabin)
                .UseNativeSelectEditor(select => select.EmptyChoice = EmptyChoice.Omit);
            fields
                .Add(model => model.Cabins)
                .UseCheckboxGroupEditor(group => group.EmptyChoice = EmptyChoice.Include);
        });
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        await Assert
            .That(document.QuerySelector("input[name='Entity.RequiredCabin'][value='']"))
            .IsNotNull();
        await Assert
            .That(document.QuerySelector("select[name='Entity.OptionalCabin'] option[value='']"))
            .IsNull();
        await Assert.That(document.QuerySelector("input[name='Entity.Cabins'][value='']")).IsNull();
    }

    [Test]
    public async Task SegmentedControlEditor_NullNullableEnum_SelectsEmptyChoice()
    {
        // Arrange
        await using var sut = await CreateChoiceFieldsHost(fields =>
            fields.Add(model => model.OptionalCabin).UseSegmentedControlEditor()
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        var control = document.RequiredElement("ui-segmented-control[name='Entity.OptionalCabin']");
        await Assert.That(control.GetAttribute("default-value")).IsEqualTo("");
        await Assert
            .That(
                control
                    .RequiredElement("ui-segmented-control-item[data-checked]")
                    .GetAttribute("value")
            )
            .IsEqualTo("");
    }

    [Test]
    public async Task ChoiceEditor_RejectedSubmission_RetainsPostedChoice()
    {
        // Arrange
        await using var sut = await CreateChoiceFieldsHost(fields =>
        {
            fields.Add(model => model.OptionalCabin).UseRadioGroupEditor();
            fields.Add(model => model.Insured);
            fields.Add(model => model.Seat);
        });
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products/create");
        values["Entity.OptionalCabin"] = "PremiumEconomy";
        values["Entity.Insured"] = "false";
        values["Entity.Seat"] = "";
        using var content = new FormUrlEncodedContent(values);

        // Act
        using var response = await client.PostAsync("/stellaradmin/products/create", content);
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert
            .That(
                document
                    .RequiredElement("#Entity_OptionalCabin_PremiumEconomy")
                    .HasAttribute("checked")
            )
            .IsTrue();
        await Assert
            .That(
                document
                    .RequiredElement("select[name='Entity.Insured'] option[selected]")
                    .GetAttribute("value")
            )
            .IsEqualTo("false");
    }

    [Test]
    public async Task ChoiceEditor_WithoutItemsOnStringProperty_LogsProblem()
    {
        // Arrange
        await using var sut = await CreateChoiceFieldsHost(fields =>
            fields.Add(model => model.Seat).UseNativeSelectEditor()
        );
        using var client = sut.CreateClient();

        // Act
        using var response = await client.GetAsync("/stellaradmin/products/create");

        // Assert
        var logs = sut.Services.GetRequiredService<RecordingLoggerProvider>();
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert
            .That(
                logs.ConfigurationProblems.Any(log =>
                    log.Message.Contains(
                        "instead of NativeSelectEditor because NativeSelectEditor has no items"
                    )
                )
            )
            .IsTrue();
    }

    [Test]
    public async Task RadioGroupEditor_ChoiceMedia_RendersEachKindBeforeTheText()
    {
        // Arrange
        await using var sut = await CreateChoiceFieldsHost(fields =>
            fields
                .Add(model => model.Seat)
                .UseRadioGroupEditor(radio => radio.UseItems(MediaChoices))
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        var media = document.QuerySelectorAll("label[data-slot='field-label'] > .sa-choice-media");
        await Assert
            .That(media.Select(element => element.GetAttribute("data-media")))
            .IsEquivalentTo(["icon", "avatar", "image", "code"]);
        await Assert
            .That(media.All(element => element.GetAttribute("data-placement") == "inline"))
            .IsTrue();
        await Assert.That(media[0].LocalName).IsEqualTo("svg");
        await Assert
            .That(media[1].QuerySelector("[aria-hidden='true']")?.TextContent)
            .IsEqualTo("WS");
        await Assert.That(media[1].QuerySelector(".sr-only")?.TextContent).IsEqualTo("Window Seat");
        await Assert.That(media[2].GetAttribute("src")).IsEqualTo("/seats/middle.jpg");
        await Assert.That(media[2].GetAttribute("alt")).IsEqualTo("");
        await Assert.That(media[3].TextContent).IsEqualTo("EXIT");
        await Assert.That(media[3].ParentElement!.TextContent.Trim().EndsWith("Exit row")).IsTrue();
    }

    [Test]
    public async Task RadioGroupEditor_CardsWithMediaClassNames_LeadsEachCard()
    {
        // Arrange
        await using var sut = await CreateChoiceFieldsHost(fields =>
            fields
                .Add(model => model.Seat)
                .UseRadioGroupEditor(radio =>
                {
                    radio.Appearance = RadioGroupAppearance.Cards;
                    radio.ClassNames.Media = "size-10";
                    radio.UseItems(MediaChoices);
                })
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        var leading = document
            .QuerySelectorAll("label > [data-slot='field']")
            .Select(field => field.FirstElementChild!)
            .Where(element => element.ClassList.Contains("sa-choice-media"))
            .ToArray();
        await Assert.That(leading.Length).IsEqualTo(4);
        await Assert
            .That(leading.All(element => element.GetAttribute("data-placement") == "card"))
            .IsTrue();
        await Assert.That(leading.All(element => element.ClassList.Contains("size-10"))).IsTrue();
    }

    [Test]
    public async Task CheckboxGroupEditor_CardsWithMedia_LeadsEachCard()
    {
        // Arrange
        await using var sut = await CreateChoiceFieldsHost(fields =>
            fields
                .Add(model => model.Cabins)
                .UseCheckboxGroupEditor(group =>
                {
                    group.Appearance = CheckboxGroupAppearance.Cards;
                    group.UseItems([
                        new ChoiceItem("Economy", "Economy") { Media = new ItemMedia.Code("Y") },
                        new ChoiceItem("Business", "Business") { Media = new ItemMedia.Code("J") },
                    ]);
                })
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        var fields = document.QuerySelectorAll(
            "[data-slot='checkbox-group'] label > [data-slot='field']"
        );
        await Assert
            .That(fields.Select(field => field.FirstElementChild!.TextContent))
            .IsEquivalentTo(["Y", "J"]);
        await Assert
            .That(fields.Select(field => field.Children[1].GetAttribute("data-slot")))
            .IsEquivalentTo(["field-content", "field-content"]);
        await Assert
            .That(
                document
                    .QuerySelectorAll(".sa-field-title")
                    .Select(title => title.TextContent.Trim())
            )
            .IsEquivalentTo(["Economy", "Business"]);
    }

    [Test]
    public async Task SegmentedControlEditor_ChoiceMedia_RendersMediaBeforeTheText()
    {
        // Arrange
        await using var sut = await CreateChoiceFieldsHost(fields =>
            fields
                .Add(model => model.Seat)
                .UseSegmentedControlEditor(toggle =>
                {
                    toggle.ClassNames.Media = "border";
                    toggle.UseItems(MediaChoices);
                })
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        var media = document.QuerySelectorAll(
            "[data-slot='segmented-control-item'] > .sa-choice-media"
        );
        await Assert.That(media.Length).IsEqualTo(4);
        await Assert.That(media.All(element => element.ClassList.Contains("border"))).IsTrue();
        await Assert.That(media[3].ParentElement!.TextContent.Trim().EndsWith("Exit row")).IsTrue();
    }

    [Test]
    [Arguments(ToggleGroupCheckPlacement.ReplaceMedia, "sa-toggle-chips-check-replace")]
    [Arguments(ToggleGroupCheckPlacement.End, "sa-toggle-chips-check-end")]
    public async Task ToggleGroupEditor_CheckPlacement_MarksTheChips(
        ToggleGroupCheckPlacement placement,
        string placementClass
    )
    {
        // Arrange
        await using var sut = await CreateChoiceFieldsHost(fields =>
            fields
                .Add(model => model.Seat)
                .UseToggleGroupEditor(group =>
                {
                    group.CheckPlacement = placement;
                    group.UseItems(MediaChoices);
                })
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        var group = document.RequiredElement("[data-slot='toggle-group']");
        await Assert.That(group.ClassList.Contains(placementClass)).IsTrue();
        await Assert
            .That(
                group.QuerySelectorAll("[data-slot='toggle-group-item'] > .sa-choice-media").Length
            )
            .IsEqualTo(4);
    }

    [Test]
    public async Task ToggleGroupEditor_CheckPlacementStart_LeavesOutPlacementClasses()
    {
        // Arrange
        await using var sut = await CreateChoiceFieldsHost(fields =>
            fields
                .Add(model => model.Seat)
                .UseToggleGroupEditor(group =>
                {
                    group.CheckPlacement = ToggleGroupCheckPlacement.Start;
                    group.UseItems(MediaChoices);
                })
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        var group = document.RequiredElement("[data-slot='toggle-group']");
        await Assert
            .That(group.ClassList.Any(css => css.StartsWith("sa-toggle-chips-check")))
            .IsFalse();
    }

    [Test]
    public async Task EnumMembersWithoutDisplayNames_ShowReadableNames()
    {
        // Arrange
        await using var sut = await CreateChoiceFieldsHost(fields =>
            fields.Add(model => model.Region)
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        var region = document.RequiredElement("select[name='Entity.Region']");
        await Assert
            .That(region.QuerySelectorAll("option").Select(option => option.TextContent.Trim()))
            .IsEquivalentTo(
                ["Europe", "North America", "Asia Pacific"],
                CollectionOrdering.Matching
            );
        await Assert
            .That(OptionValues(region))
            .IsEquivalentTo(["Europe", "NorthAmerica", "AsiaPacific"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task SelectEditor_EnumProperty_RendersCustomSelectWithDescriptionsAndGroups()
    {
        // Arrange
        await using var sut = await CreateChoiceFieldsHost(fields =>
        {
            fields.Add(model => model.Cabin).UseSelectEditor();
            fields.Add(model => model.Meal).UseSelectEditor();
        });
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        var cabin = document.RequiredElement("ui-select[name='Entity.Cabin']");
        await Assert.That(cabin.GetAttribute("default-value")).IsEqualTo("Business");
        await Assert.That(cabin.QuerySelector("ui-select-clear")).IsNull();
        await Assert
            .That(
                cabin
                    .RequiredElement("input[type='hidden'][name='__sa_select.Entity.Cabin']")
                    .GetAttribute("value")
            )
            .IsEqualTo("true");
        var items = cabin.QuerySelectorAll("ui-select-item");
        await Assert
            .That(items.Select(item => item.GetAttribute("value")!))
            .IsEquivalentTo(["Economy", "PremiumEconomy", "Business"], CollectionOrdering.Matching);
        await Assert.That(items[1].GetAttribute("label")).IsEqualTo("Premium economy");
        await Assert
            .That(items[1].RequiredElement("ui-select-item-text").TextContent.Trim())
            .IsEqualTo("Premium economy");
        await Assert
            .That(items[1].RequiredElement(".sa-select-item-description").TextContent.Trim())
            .IsEqualTo("Extra legroom.");
        var meal = document.RequiredElement("ui-select[name='Entity.Meal']");
        var groups = meal.QuerySelectorAll("ui-select-group");
        await Assert
            .That(
                groups.Select(group =>
                    group.RequiredElement("[data-slot='select-group-label']").TextContent.Trim()
                )
            )
            .IsEquivalentTo(["Hot", "Cold"], CollectionOrdering.Matching);
        await Assert
            .That(
                groups[0]
                    .QuerySelectorAll("ui-select-item")
                    .Select(item => item.GetAttribute("value")!)
            )
            .IsEquivalentTo(["Pasta", "Curry"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task SelectEditor_OptionalSingle_RendersClearButtonAndPlaceholderFallback()
    {
        // Arrange
        await using var sut = await CreateChoiceFieldsHost(fields =>
        {
            fields
                .Add(model => model.OptionalCabin)
                .UseSelectEditor(select => select.EmptyChoiceText = "Any cabin");
            fields
                .Add(model => model.Preference)
                .UseSelectEditor(select =>
                {
                    select.Placeholder = "Pick a seat";
                    select.EmptyChoice = EmptyChoice.Omit;
                    select.UseItems(SeatChoices);
                });
            fields
                .Add(model => model.RequiredCabin)
                .UseSelectEditor(select => select.EmptyChoice = EmptyChoice.Include);
        });
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        var optional = document.RequiredElement("ui-select[name='Entity.OptionalCabin']");
        await Assert.That(optional.QuerySelector("ui-select-clear")).IsNotNull();
        await Assert.That(optional.GetAttribute("placeholder")).IsEqualTo("Any cabin");
        await Assert.That(optional.QuerySelector("ui-select-item[value='']")).IsNull();
        var preference = document.RequiredElement("ui-select[name='Entity.Preference']");
        await Assert.That(preference.QuerySelector("ui-select-clear")).IsNull();
        await Assert.That(preference.GetAttribute("placeholder")).IsEqualTo("Pick a seat");
        var required = document.RequiredElement("ui-select[name='Entity.RequiredCabin']");
        await Assert.That(required.QuerySelector("ui-select-clear")).IsNotNull();
    }

    [Test]
    public async Task SelectEditor_SearchPresentationAndClassNames_RendersConfiguredParts()
    {
        // Arrange
        await using var sut = await CreateChoiceFieldsHost(fields =>
            fields
                .Add(model => model.Seat)
                .UseSelectEditor(select =>
                {
                    select.UseItems(SeatChoices);
                    select.EnableSearch(search =>
                    {
                        search.Filter = SelectFilter.StartsWith;
                        search.Placeholder = "Find a seat...";
                        search.EmptyText = "No matching seats.";
                    });
                    select.Presentation = SelectPresentation.Sheet;
                    select.ClassNames.Control = "custom-control";
                    select.ClassNames.Trigger = "custom-trigger";
                    select.ClassNames.Popover = "custom-popover";
                    select.ClassNames.Item = "custom-item";
                })
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        var select = document.RequiredElement("ui-select[name='Entity.Seat']");
        await Assert.That(select.GetAttribute("filter")).IsEqualTo("startsWith");
        await Assert.That(select.GetAttribute("presentation")).IsEqualTo("sheet");
        await Assert.That(select.ClassList.Contains("custom-control")).IsTrue();
        await Assert
            .That(
                select
                    .RequiredElement("[data-slot='select-trigger']")
                    .ClassList.Contains("custom-trigger")
            )
            .IsTrue();
        await Assert
            .That(select.RequiredElement("ui-select-content").ClassList.Contains("custom-popover"))
            .IsTrue();
        await Assert
            .That(
                select
                    .QuerySelectorAll("ui-select-item")
                    .All(i => i.ClassList.Contains("custom-item"))
            )
            .IsTrue();
        await Assert
            .That(select.RequiredElement("input.sa-select-input").GetAttribute("placeholder"))
            .IsEqualTo("Find a seat...");
        await Assert
            .That(select.RequiredElement("ui-select-empty").TextContent.Trim())
            .IsEqualTo("No matching seats.");
    }

    [Test]
    public async Task SelectEditor_ChoiceMedia_RendersAllMediaKindsAndSingleValueIcon()
    {
        // Arrange
        await using var sut = await CreateChoiceFieldsHost(fields =>
        {
            fields
                .Add(model => model.Seat)
                .UseSelectEditor(select =>
                {
                    select.ClassNames.Media = "media-extra";
                    select.UseItems(MediaChoices);
                });
            fields
                .Add(model => model.Cabins)
                .UseSelectEditor(select =>
                    select.UseItems([
                        new ChoiceItem("Economy", "Economy") { Media = new ItemMedia.Code("Y") },
                        new ChoiceItem("Business", "Business") { Media = new ItemMedia.Code("J") },
                    ])
                );
        });
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        var single = document.RequiredElement("ui-select[name='Entity.Seat']");
        await Assert.That(single.QuerySelector("ui-select-value-icon")).IsNotNull();
        var media = single.QuerySelectorAll("ui-select-item-icon > .sa-choice-media");
        await Assert.That(media.Length).IsEqualTo(4);
        await Assert
            .That(media.Select(element => element.GetAttribute("data-media")!))
            .IsEquivalentTo(["icon", "avatar", "image", "code"], CollectionOrdering.Matching);
        await Assert.That(media.All(element => element.ClassList.Contains("media-extra"))).IsTrue();
        var multi = document.RequiredElement("ui-select[name='Entity.Cabins']");
        await Assert.That(multi.QuerySelector("ui-select-value-icon")).IsNull();
        await Assert.That(multi.QuerySelectorAll("ui-select-item-icon").Length).IsEqualTo(2);
    }

    [Test]
    public async Task SelectEditor_CollectionProperty_RendersMultipleSelectAllAndMaxLabels()
    {
        // Arrange
        await using var sut = await CreateChoiceFieldsHost(fields =>
            fields
                .Add(model => model.Cabins)
                .UseSelectEditor(select =>
                {
                    select.ShowSelectAll = true;
                    select.SelectAllText = "Every cabin";
                    select.MaxLabels = 2;
                })
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        var select = document.RequiredElement("ui-select[name='Entity.Cabins']");
        await Assert.That(select.HasAttribute("multiple")).IsTrue();
        await Assert.That(select.GetAttribute("default-value")).IsEqualTo("Economy, Business");
        await Assert.That(select.QuerySelector("ui-select-clear")).IsNotNull();
        await Assert
            .That(
                select
                    .RequiredElement(
                        "input[type='hidden'][name='__sa_checkbox_group.Entity.Cabins']"
                    )
                    .GetAttribute("value")
            )
            .IsEqualTo("true");
        await Assert
            .That(select.RequiredElement("ui-select-value").GetAttribute("max-labels"))
            .IsEqualTo("2");
        await Assert
            .That(select.RequiredElement("ui-select-select-all").TextContent.Trim())
            .IsEqualTo("Every cabin");
    }

    [Test]
    public async Task SelectEditor_DisabledGroup_DisablesItemsInGroup()
    {
        // Arrange
        var closed = new ChoiceGroup("Closed") { Disabled = true };
        await using var sut = await CreateChoiceFieldsHost(fields =>
            fields
                .Add(model => model.Preference)
                .UseSelectEditor(select =>
                    select.UseItems([
                        new ChoiceItem("open", "Open") { Group = new("Active") },
                        new ChoiceItem("closed-a", "Closed A") { Group = closed },
                        new ChoiceItem("closed-b", "Closed B") { Group = closed },
                    ])
                )
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        var select = document.RequiredElement("ui-select[name='Entity.Preference']");
        await Assert
            .That(select.RequiredElement("ui-select-item[value='open']").HasAttribute("disabled"))
            .IsFalse();
        await Assert
            .That(
                select.RequiredElement("ui-select-item[value='closed-a']").HasAttribute("disabled")
            )
            .IsTrue();
        await Assert
            .That(
                select.RequiredElement("ui-select-item[value='closed-b']").HasAttribute("disabled")
            )
            .IsTrue();
    }

    [Test]
    public async Task SelectEditor_EditPostClearedSingle_ClearsStoredValueToNull()
    {
        // Arrange
        var saved = new ChoiceEditState
        {
            Model = new() { Cabin = Cabin.Business, OptionalCabin = Cabin.Economy },
        };
        await using var sut = await StellarAdminTestHost.CreateAsync(
            new ProductState([new(7, "Notebook", 8.50m)]),
            resource =>
            {
                resource.UseKey(product => product.Id);
                resource.AllowEdit<ChoiceFieldsModel, ChoiceEditHandler>(edit =>
                    edit.Fields(fields =>
                    {
                        fields.Add(model => model.Cabin).UseSelectEditor();
                        fields.Add(model => model.OptionalCabin).UseSelectEditor();
                    })
                );
            },
            configureServices: services => services.AddSingleton(saved)
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products/edit/7");
        values["Entity.Cabin"] = "PremiumEconomy";
        values.Remove("Entity.OptionalCabin");
        values["__sa_select.Entity.OptionalCabin"] = "true";

        // Act
        using var response = await client.PostAsync(
            "/stellaradmin/products/edit/7",
            new FormUrlEncodedContent(values)
        );

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
        await Assert.That(saved.Model.Cabin).IsEqualTo(Cabin.PremiumEconomy);
        await Assert.That(saved.Model.OptionalCabin).IsNull();
    }

    private sealed class ChoiceEditState
    {
        public ChoiceFieldsModel Model { get; set; } = new();
    }

    private sealed class ChoiceEditHandler(ChoiceEditState state)
        : IResourceEditHandler<ChoiceFieldsModel>
    {
        public Task<ChoiceFieldsModel?> FindAsync(string id, CancellationToken cancellationToken) =>
            Task.FromResult<ChoiceFieldsModel?>(
                new() { Cabin = state.Model.Cabin, OptionalCabin = state.Model.OptionalCabin }
            );

        public Task<ResourceOperationResult> UpdateAsync(
            string id,
            ChoiceFieldsModel model,
            CancellationToken cancellationToken
        )
        {
            state.Model = model;
            return Task.FromResult(ResourceOperationResult.Success());
        }
    }

    private static IEnumerable<string?> OptionValues(AngleSharp.Dom.IElement select) =>
        select.QuerySelectorAll("option").Select(option => option.GetAttribute("value"));

    private static Task<WebApplication> CreateChoiceFieldsHost(
        Action<ResourceFieldsBuilder<ChoiceFieldsModel>> configureFields
    ) =>
        StellarAdminTestHost.CreateAsync(resource =>
            resource.AllowCreate<ChoiceFieldsModel, ChoiceFieldsHandler>(create =>
            {
                create.UseFactory(() =>
                    new() { Cabin = Cabin.Business, Cabins = [Cabin.Economy, Cabin.Business] }
                );
                create.Fields(configureFields);
            })
        );
}
