using StellarAdmin.Areas.StellarAdmin;
using StellarAdmin.Resources.Editors;
using TUnit.Assertions.Enums;

namespace StellarAdmin.Tests.Areas.StellarAdmin;

public class ChoiceGroupingTests
{
    [Test]
    public async Task Create_DisabledGroupAndItem_PreservesMetadata()
    {
        // Arrange
        var closedAsia = new ChoiceGroup("Asia") { Disabled = true };
        ChoiceItem[] choices =
        [
            new("lisbon", "Lisbon")
            {
                Description = "Portugal",
                Disabled = true,
                Media = new ItemMedia.Code("LIS"),
            },
            new("tokyo", "Tokyo")
            {
                Description = "Japan",
                Group = closedAsia,
                Media = new ItemMedia.Icon("plane"),
            },
        ];

        // Act
        var sections = ChoiceGrouping.Create(choices);

        // Assert
        await Assert.That(sections.Count).IsEqualTo(2);
        await Assert.That(sections[0].Group).IsNull();
        await Assert.That(sections[0].Choices[0].Disabled).IsTrue();
        await Assert.That(sections[0].Choices[0].Description).IsEqualTo("Portugal");
        await Assert.That(sections[0].Choices[0].Media).IsEqualTo(new ItemMedia.Code("LIS"));
        await Assert.That(sections[1].Group).IsEqualTo(closedAsia);
        await Assert.That(sections[1].Group!.Disabled).IsTrue();
        await Assert.That(sections[1].Choices[0].Description).IsEqualTo("Japan");
        await Assert.That(sections[1].Choices[0].Media).IsEqualTo(new ItemMedia.Icon("plane"));
    }

    [Test]
    public async Task Create_EmptyChoices_ReturnsEmptySections()
    {
        // Arrange
        ChoiceItem[] choices = [];

        // Act
        var sections = ChoiceGrouping.Create(choices);

        // Assert
        await Assert.That(sections).IsEmpty();
    }

    [Test]
    public async Task Create_GroupedChoices_GathersEachGroupAtItsFirstChoice()
    {
        // Arrange
        ChoiceItem[] choices =
        [
            new("lisbon", "Lisbon") { Group = new("Europe") },
            new("any", "Anywhere"),
            new("tokyo", "Tokyo") { Group = new("Asia") },
            new("rome", "Rome") { Group = new("Europe") },
        ];

        // Act
        var sections = ChoiceGrouping.Create(choices);

        // Assert
        await Assert.That(sections.Count).IsEqualTo(3);
        await Assert.That(sections[0].Group).IsEqualTo(new ChoiceGroup("Europe"));
        await Assert
            .That(sections[0].Choices.Select(choice => choice.Value))
            .IsEquivalentTo(["lisbon", "rome"], CollectionOrdering.Matching);
        await Assert.That(sections[1].Group).IsNull();
        await Assert
            .That(sections[1].Choices.Select(choice => choice.Value))
            .IsEquivalentTo(["any"], CollectionOrdering.Matching);
        await Assert.That(sections[2].Group).IsEqualTo(new ChoiceGroup("Asia"));
        await Assert
            .That(sections[2].Choices.Select(choice => choice.Value))
            .IsEquivalentTo(["tokyo"], CollectionOrdering.Matching);
    }
}
