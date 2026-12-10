using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.Extensions.DependencyInjection;
using StellarAdmin.Areas.StellarAdmin;

namespace StellarAdmin.Tests.Areas.StellarAdmin;

public class ConvertedFieldMetadataTests
{
    [Test]
    public async Task Create_ProjectsCollectionMetadataWhilePreservingPropertyMetadata()
    {
        // Arrange
        var (provider, detailsProvider) = CreateProviders();
        var propertyInfo = typeof(ConvertedSample).GetProperty(nameof(ConvertedSample.Domain))!;
        var propertyMetadata = provider.GetMetadataForProperty(
            typeof(ConvertedSample),
            nameof(ConvertedSample.Domain)
        );

        // Act
        var sut = ConvertedFieldMetadata.Create(
            provider,
            detailsProvider,
            typeof(string[]),
            propertyMetadata,
            propertyInfo,
            displayName: "Allowed domains"
        );

        // Assert
        await Assert.That(sut).IsTypeOf<ConvertedFieldMetadata>();
        await Assert.That(sut.ModelType).IsEqualTo(typeof(string[]));
        await Assert.That(sut.IsCollectionType).IsTrue();
        await Assert.That(sut.ElementMetadata).IsNotNull();
        await Assert.That(sut.ElementMetadata!.ModelType).IsEqualTo(typeof(string));
        await Assert.That(sut.PropertyName).IsEqualTo(nameof(ConvertedSample.Domain));
        await Assert.That(sut.ContainerType).IsEqualTo(typeof(ConvertedSample));
        await Assert.That(sut.GetDisplayName()).IsEqualTo("Allowed domains");
        await Assert.That(sut.Description).IsEqualTo("Space-separated domain codes");
        await Assert.That(sut.IsRequired).IsTrue();
        await Assert.That(sut.ValidatorMetadata.OfType<MaxLengthAttribute>()).IsEmpty();
    }

    [Test]
    public async Task Create_ProjectsEnumMetadataAndPreservesReadOnly()
    {
        // Arrange
        var (provider, detailsProvider) = CreateProviders();
        var propertyInfo = typeof(ConvertedSample).GetProperty(nameof(ConvertedSample.StatusCode))!;
        var propertyMetadata = provider.GetMetadataForProperty(
            typeof(ConvertedSample),
            nameof(ConvertedSample.StatusCode)
        );

        // Act
        var sut = ConvertedFieldMetadata.Create(
            provider,
            detailsProvider,
            typeof(SampleStatus),
            propertyMetadata,
            propertyInfo
        );

        // Assert
        await Assert.That(sut.ModelType).IsEqualTo(typeof(SampleStatus));
        await Assert.That(sut.IsEnum).IsTrue();
        await Assert.That(sut.EnumNamesAndValues).IsNotNull();
        await Assert.That(sut.EnumNamesAndValues!.Keys).Contains(nameof(SampleStatus.Active));
        await Assert.That(sut.IsReadOnly).IsTrue();
    }

    [Test]
    public async Task Create_LeavesFrameworkPropertyMetadataUnchanged()
    {
        // Arrange
        var (provider, detailsProvider) = CreateProviders();
        var propertyInfo = typeof(ConvertedSample).GetProperty(nameof(ConvertedSample.Domain))!;
        var propertyMetadata = provider.GetMetadataForProperty(
            typeof(ConvertedSample),
            nameof(ConvertedSample.Domain)
        );

        // Act
        _ = ConvertedFieldMetadata.Create(
            provider,
            detailsProvider,
            typeof(string[]),
            propertyMetadata,
            propertyInfo,
            displayName: "Allowed domains"
        );

        // Assert
        var framework = provider.GetMetadataForProperty(
            typeof(ConvertedSample),
            nameof(ConvertedSample.Domain)
        );
        await Assert.That(framework.ModelType).IsEqualTo(typeof(string));
        await Assert.That(framework.ElementMetadata).IsNull();
        await Assert.That(framework.GetDisplayName()).IsEqualTo("Domain codes");
    }

    private static (IModelMetadataProvider, ICompositeMetadataDetailsProvider) CreateProviders()
    {
        var provider = new ServiceCollection()
            .AddLogging()
            .AddMvcCore()
            .AddDataAnnotations()
            .Services.BuildServiceProvider();

        return (
            provider.GetRequiredService<IModelMetadataProvider>(),
            provider.GetRequiredService<ICompositeMetadataDetailsProvider>()
        );
    }

    private enum SampleStatus
    {
        Draft,
        Active,
    }

    private sealed class ConvertedSample
    {
        [Required]
        [MaxLength(200)]
        [Display(Name = "Domain codes", Description = "Space-separated domain codes")]
        public string Domain { get; set; } = "";

        [Editable(false)]
        public string StatusCode { get; set; } = "";
    }
}
