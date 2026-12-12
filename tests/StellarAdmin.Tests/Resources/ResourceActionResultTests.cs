using StellarAdmin.Resources;

namespace StellarAdmin.Tests.Resources;

public class ResourceActionResultTests
{
    [Test]
    public async Task Forbidden_ReturnsForbiddenResult()
    {
        // Arrange

        // Act
        var result = ResourceActionResult.Forbidden();

        // Assert
        await Assert.That(result.IsForbidden).IsTrue();
        await Assert.That(result.IsSuccess).IsFalse();
        await Assert.That(result.IsNotFound).IsFalse();
        await Assert.That(result.Errors).IsEmpty();
    }

    [Test]
    public async Task NotFound_ReturnsNotFoundResult()
    {
        // Arrange

        // Act
        var result = ResourceActionResult.NotFound();

        // Assert
        await Assert.That(result.IsNotFound).IsTrue();
        await Assert.That(result.IsSuccess).IsFalse();
        await Assert.That(result.IsForbidden).IsFalse();
        await Assert.That(result.Errors).IsEmpty();
    }

    [Test]
    public async Task Redirect_WithUrlAndMessage_ReturnsSuccessWithRedirectUrlAndMessage()
    {
        // Arrange

        // Act
        var result = ResourceActionResult.Redirect("/admin/orders/42", "Order duplicated.");

        // Assert
        await Assert.That(result.IsSuccess).IsTrue();
        await Assert.That(result.RedirectUrl).IsEqualTo("/admin/orders/42");
        await Assert.That(result.Message).IsEqualTo("Order duplicated.");
        await Assert.That(result.IsRedirectToIndex).IsFalse();
    }

    [Test]
    [Arguments("")]
    [Arguments("   ")]
    public async Task Redirect_WithBlankUrl_ThrowsArgumentException(string url)
    {
        // Arrange

        // Act
        Action act = () => ResourceActionResult.Redirect(url);

        // Assert
        await Assert.That(act).Throws<ArgumentException>();
    }

    [Test]
    public async Task Redirect_WithNullUrl_ThrowsArgumentNullException()
    {
        // Arrange

        // Act
        Action act = () => ResourceActionResult.Redirect(null!);

        // Assert
        await Assert.That(act).Throws<ArgumentNullException>();
    }

    [Test]
    public async Task RedirectToIndex_WithMessage_ReturnsSuccessWithIndexRedirect()
    {
        // Arrange

        // Act
        var result = ResourceActionResult.RedirectToIndex("Rule archived.");

        // Assert
        await Assert.That(result.IsSuccess).IsTrue();
        await Assert.That(result.IsRedirectToIndex).IsTrue();
        await Assert.That(result.Message).IsEqualTo("Rule archived.");
        await Assert.That(result.RedirectUrl).IsNull();
    }

    [Test]
    public async Task Success_WithMessage_ReturnsSuccessResultWithMessage()
    {
        // Arrange

        // Act
        var result = ResourceActionResult.Success("Cache cleared.");

        // Assert
        await Assert.That(result.IsSuccess).IsTrue();
        await Assert.That(result.Message).IsEqualTo("Cache cleared.");
        await Assert.That(result.RedirectUrl).IsNull();
        await Assert.That(result.IsRedirectToIndex).IsFalse();
        await Assert.That(result.Errors).IsEmpty();
    }

    [Test]
    public async Task ValidationFailed_WithEmptyCollection_ThrowsArgumentException()
    {
        // Arrange

        // Act
        Action act = () => ResourceActionResult.ValidationFailed([]);

        // Assert
        await Assert.That(act).Throws<ArgumentException>();
    }

    [Test]
    public async Task ValidationFailed_WithFieldAndMessage_ReturnsFailedResultWithError()
    {
        // Arrange

        // Act
        var result = ResourceActionResult.ValidationFailed("Notes", "A reason is required.");

        // Assert
        await Assert.That(result.IsSuccess).IsFalse();
        await Assert.That(result.IsNotFound).IsFalse();
        await Assert.That(result.IsForbidden).IsFalse();
        await Assert.That(result.Errors).HasSingleItem();
        await Assert.That(result.Errors[0].FieldName).IsEqualTo("Notes");
        await Assert.That(result.Errors[0].Message).IsEqualTo("A reason is required.");
    }

    [Test]
    public async Task ValidationFailed_WithNullCollection_ThrowsArgumentNullException()
    {
        // Arrange

        // Act
        Action act = () => ResourceActionResult.ValidationFailed(null!);

        // Assert
        await Assert.That(act).Throws<ArgumentNullException>();
    }

    [Test]
    public async Task ValidationFailed_WithNullErrorItem_ThrowsArgumentNullException()
    {
        // Arrange
        ResourceValidationError[] errors = [null!];

        // Act
        Action act = () => ResourceActionResult.ValidationFailed(errors);

        // Assert
        await Assert.That(act).Throws<ArgumentNullException>();
    }

    [Test]
    [Arguments("")]
    [Arguments("   ")]
    public async Task ValidationFailed_WithBlankMessage_ThrowsArgumentException(string message)
    {
        // Arrange

        // Act
        Action act = () => ResourceActionResult.ValidationFailed("Notes", message);

        // Assert
        await Assert.That(act).Throws<ArgumentException>();
    }
}
