using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.DependencyInjection;
using StellarAdmin.Resources.Editors;
using StellarAdmin.UI;
using TUnit.Assertions.Enums;

namespace StellarAdmin.Tests.Resources.Editors;

public class SelectEditorTests
{
    private static readonly IModelMetadataProvider MetadataProvider = CreateMetadataProvider();

    [Test]
    public async Task EnableSearch_NullConfigure_ThrowsArgumentNullException()
    {
        // Arrange
        var sut = new SelectEditor();

        // Act
        Action act = () => sut.EnableSearch(null!);

        // Assert
        await Assert.That(act).Throws<ArgumentNullException>();
    }

    [Test]
    public async Task EnableSearch_WithConfigure_ConfiguresAndPreservesExistingOptions()
    {
        // Arrange
        var sut = new SelectEditor();

        // Act
        sut.EnableSearch(search =>
        {
            search.Filter = SelectFilter.StartsWith;
            search.Placeholder = "Find a city...";
        });
        sut.EnableSearch(search => search.EmptyText = "No cities.");

        // Assert
        await Assert.That(sut.Search).IsNotNull();
        await Assert.That(sut.Search!.Filter).IsEqualTo(SelectFilter.StartsWith);
        await Assert.That(sut.Search.Placeholder).IsEqualTo("Find a city...");
        await Assert.That(sut.Search.EmptyText).IsEqualTo("No cities.");
    }

    [Test]
    public async Task EnableSearch_WithoutArguments_CreatesDefaultSearchOptions()
    {
        // Arrange
        var sut = new SelectEditor();

        // Act
        sut.EnableSearch();

        // Assert
        await Assert.That(sut.Search).IsNotNull();
        await Assert.That(sut.Search!.Filter).IsEqualTo(SelectFilter.Contains);
        await Assert.That(sut.Search.Placeholder).IsNull();
        await Assert.That(sut.Search.EmptyText).IsNull();
    }

    [Test]
    [Arguments(nameof(SampleModel.OptionalCabin), EmptyChoice.Auto, true)]
    [Arguments(nameof(SampleModel.RequiredCabin), EmptyChoice.Auto, false)]
    [Arguments(nameof(SampleModel.RequiredNullableCabin), EmptyChoice.Auto, false)]
    [Arguments(nameof(SampleModel.Cabins), EmptyChoice.Auto, true)]
    [Arguments(nameof(SampleModel.RequiredCabin), EmptyChoice.Include, true)]
    [Arguments(nameof(SampleModel.OptionalCabin), EmptyChoice.Omit, false)]
    [Arguments(nameof(SampleModel.Cabins), EmptyChoice.Omit, false)]
    public async Task IsClearable_ByPropertyAndEmptyChoice_ReturnsExpectedResult(
        string propertyName,
        EmptyChoice emptyChoice,
        bool expected
    )
    {
        // Arrange
        var sut = new SelectEditor { EmptyChoice = emptyChoice };
        var metadata = MetadataProvider.GetMetadataForProperty(typeof(SampleModel), propertyName);

        // Act
        var clearable = sut.IsClearable(metadata);

        // Assert
        await Assert.That(clearable).IsEqualTo(expected);
    }

    [Test]
    public async Task ResolveChoices_OptionalSingle_NeverPrependsEmptyChoice()
    {
        // Arrange
        var sut = new SelectEditor();
        var metadata = MetadataProvider.GetMetadataForProperty(
            typeof(SampleModel),
            nameof(SampleModel.OptionalCabin)
        );

        // Act
        var choices = sut.ResolveChoices(null, metadata, null);

        // Assert
        await Assert
            .That(choices.Select(choice => choice.Value))
            .IsEquivalentTo(["Economy", "Business"], CollectionOrdering.Matching);
    }

    private static IModelMetadataProvider CreateMetadataProvider()
    {
        var services = new ServiceCollection();
        services.AddMvcCore().AddDataAnnotations();

        return services.BuildServiceProvider().GetRequiredService<IModelMetadataProvider>();
    }

    private enum SampleCabin
    {
        Economy,
        Business,
    }

    private sealed class SampleModel
    {
        public List<SampleCabin> Cabins { get; set; } = [];

        public SampleCabin? OptionalCabin { get; set; }

        public SampleCabin RequiredCabin { get; set; }

        [Required]
        public SampleCabin? RequiredNullableCabin { get; set; }
    }
}
