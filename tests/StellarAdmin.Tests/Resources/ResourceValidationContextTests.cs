using Microsoft.Extensions.DependencyInjection;
using StellarAdmin.Resources;

namespace StellarAdmin.Tests.Resources;

public class ResourceValidationContextTests
{
    [Test]
    public async Task Constructor_NullResource_ThrowsArgumentNullException()
    {
        // Arrange
        var services = new ServiceCollection().BuildServiceProvider();

        // Act
        var act = () =>
            new ResourceValidationContext<SampleResource>(
                null!,
                ResourceValidationOperation.Create,
                services
            );

        // Assert
        await Assert.That(act).Throws<ArgumentNullException>();
    }

    [Test]
    public async Task Constructor_NullServices_ThrowsArgumentNullException()
    {
        // Arrange
        var resource = new SampleResource();

        // Act
        var act = () =>
            new ResourceValidationContext<SampleResource>(
                resource,
                ResourceValidationOperation.Edit,
                null!
            );

        // Assert
        await Assert.That(act).Throws<ArgumentNullException>();
    }

    [Test]
    public async Task Constructor_ValidArguments_ExposesResourceOperationServicesAndEmptyErrors()
    {
        // Arrange
        var resource = new SampleResource { Name = "Widget" };
        var services = new ServiceCollection().BuildServiceProvider();

        // Act
        var context = new ResourceValidationContext<SampleResource>(
            resource,
            ResourceValidationOperation.Edit,
            services
        );

        // Assert
        await Assert.That(context.Resource).IsSameReferenceAs(resource);
        await Assert.That(context.Operation).IsEqualTo(ResourceValidationOperation.Edit);
        await Assert.That(context.Services).IsSameReferenceAs(services);
        await Assert.That(context.Errors).IsEmpty();
    }

    [Test]
    public async Task Fail_Message_RecordsFormLevelError()
    {
        // Arrange
        var context = CreateContext();

        // Act
        context.Fail("Form-level failure.");

        // Assert
        await Assert
            .That(context.Errors)
            .IsEquivalentTo([new ResourceValidationError(null, "Form-level failure.")]);
    }

    [Test]
    [Arguments(null)]
    [Arguments("")]
    [Arguments("   ")]
    public async Task Fail_BlankMessage_ThrowsArgumentException(string? message)
    {
        // Arrange
        var context = CreateContext();

        // Act
        var act = () => context.Fail(message!);

        // Assert
        await Assert.That(act).Throws<ArgumentException>();
    }

    [Test]
    public async Task Fail_FieldName_TrimsFieldNameAndRecordsError()
    {
        // Arrange
        var context = CreateContext();

        // Act
        context.Fail(" Address.City ", "City is required.");

        // Assert
        await Assert
            .That(context.Errors)
            .IsEquivalentTo([new ResourceValidationError("Address.City", "City is required.")]);
    }

    [Test]
    [Arguments(null)]
    [Arguments("")]
    [Arguments("   ")]
    public async Task Fail_NullOrWhitespaceFieldName_RecordsFormLevelError(string? fieldName)
    {
        // Arrange
        var context = CreateContext();

        // Act
        context.Fail(fieldName, "Whole form failure.");

        // Assert
        await Assert
            .That(context.Errors)
            .IsEquivalentTo([new ResourceValidationError(null, "Whole form failure.")]);
    }

    [Test]
    public async Task Fail_Expression_RecordsDirectAndNestedPropertyPaths()
    {
        // Arrange
        var context = CreateContext();

        // Act
        context.Fail(resource => resource.Name, "Name is taken.");
        context.Fail(resource => resource.Address.City, "City is unsupported.");

        // Assert
        await Assert
            .That(context.Errors)
            .IsEquivalentTo([
                new ResourceValidationError("Name", "Name is taken."),
                new ResourceValidationError("Address.City", "City is unsupported."),
            ]);
    }

    [Test]
    public async Task Fail_NullExpression_ThrowsArgumentNullException()
    {
        // Arrange
        var context = CreateContext();

        // Act
        var act = () =>
            context.Fail(
                (System.Linq.Expressions.Expression<Func<SampleResource, string>>)null!,
                "Invalid."
            );

        // Assert
        await Assert.That(act).Throws<ArgumentNullException>();
    }

    [Test]
    public async Task Fail_NonPropertyExpression_ThrowsArgumentException()
    {
        // Arrange
        var context = CreateContext();

        // Act
        var act = () => context.Fail(resource => resource.Name.ToUpperInvariant(), "Invalid.");

        // Assert
        await Assert.That(act).Throws<ArgumentException>();
    }

    private static ResourceValidationContext<SampleResource> CreateContext() =>
        new(
            new SampleResource(),
            ResourceValidationOperation.Create,
            new ServiceCollection().BuildServiceProvider()
        );

    private sealed class SampleAddress
    {
        public string City { get; set; } = "";
    }

    private sealed class SampleResource
    {
        public SampleAddress Address { get; set; } = new();

        public string Name { get; set; } = "";
    }
}
