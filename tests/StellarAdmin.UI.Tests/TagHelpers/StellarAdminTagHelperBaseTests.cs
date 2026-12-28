using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI.Tests.TagHelpers;

public class StellarAdminTagHelperBaseTests
{
    [Test]
    public async Task TryGetNamedSlot_WhenNoSlotsAdded_ReturnsFalse()
    {
        // Arrange
        var tagHelper = new TestTagHelper();

        // Act
        var found = tagHelper.TryGetNamedSlot("header", out var content);

        // Assert
        await Assert.That(found).IsFalse();
        await Assert.That(content).IsNull();
    }

    [Test]
    public async Task TryAddNamedSlot_StoresSlotAndRejectsDuplicate()
    {
        // Arrange
        var tagHelper = new TestTagHelper();
        var first = new DefaultTagHelperContent().SetContent("first");
        var second = new DefaultTagHelperContent().SetContent("second");

        // Act
        var addedFirst = tagHelper.TryAddNamedSlot("header", first);
        var addedDuplicate = tagHelper.TryAddNamedSlot("header", second);
        var found = tagHelper.TryGetNamedSlot("header", out var content);

        // Assert
        await Assert.That(addedFirst).IsTrue();
        await Assert.That(addedDuplicate).IsFalse();
        await Assert.That(found).IsTrue();
        await Assert.That(ReferenceEquals(content, first)).IsTrue();
    }

    [Test]
    [Arguments(null, "")]
    [Arguments("", "")]
    [Arguments("   ", "")]
    [Arguments("sa-card", "sa-card")]
    public async Task JoinCssClasses_SingleArgument_SkipsWhitespace(
        string? first,
        string expected
    )
    {
        // Arrange / Act
        var result = StellarAdminTagHelperBase.JoinCssClasses(first);

        // Assert
        await Assert.That(result).IsEqualTo(expected);
    }

    [Test]
    [Arguments(null, null, "")]
    [Arguments("sa-alert", "", "sa-alert")]
    [Arguments("sa-alert", "   ", "sa-alert")]
    [Arguments("", "custom", "custom")]
    [Arguments("sa-alert", "custom", "sa-alert custom")]
    public async Task JoinCssClasses_TwoArguments_JoinsNonWhitespace(
        string? first,
        string? second,
        string expected
    )
    {
        // Arrange / Act
        var result = StellarAdminTagHelperBase.JoinCssClasses(first, second);

        // Assert
        await Assert.That(result).IsEqualTo(expected);
    }

    [Test]
    [Arguments(null, null, null, "")]
    [Arguments("a", null, null, "a")]
    [Arguments(null, "b", null, "b")]
    [Arguments(null, null, "c", "c")]
    [Arguments("a", "b", "", "a b")]
    [Arguments("a", "   ", "c", "a c")]
    [Arguments("", "b", "c", "b c")]
    [Arguments("a", "b", "c", "a b c")]
    public async Task JoinCssClasses_ThreeArguments_JoinsNonWhitespace(
        string? first,
        string? second,
        string? third,
        string expected
    )
    {
        // Arrange / Act
        var result = StellarAdminTagHelperBase.JoinCssClasses(first, second, third);

        // Assert
        await Assert.That(result).IsEqualTo(expected);
    }

    [Test]
    public async Task JoinCssClasses_ParamsOverload_HandlesEmptySingleAndMultiple()
    {
        // Arrange
        var onlyClass = "sa-only";

        // Act
        var empty = StellarAdminTagHelperBase.JoinCssClasses(Array.Empty<string?>());
        var allWhitespace = StellarAdminTagHelperBase.JoinCssClasses([null, "", "  ", "\t"]);
        var single = StellarAdminTagHelperBase.JoinCssClasses([null, onlyClass, "  ", ""]);
        var multiple = StellarAdminTagHelperBase.JoinCssClasses(["a", null, "b", "  ", "c", "d"]);

        // Assert
        await Assert.That(empty).IsEqualTo(string.Empty);
        await Assert.That(allWhitespace).IsEqualTo(string.Empty);
        await Assert.That(ReferenceEquals(single, onlyClass)).IsTrue();
        await Assert.That(multiple).IsEqualTo("a b c d");
    }

    private sealed class TestTagHelper : StellarAdminTagHelperBase { }
}
