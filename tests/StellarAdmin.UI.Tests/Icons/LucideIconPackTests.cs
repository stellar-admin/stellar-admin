using StellarAdmin.UI.Icons;

namespace StellarAdmin.UI.Tests.Icons;

public class LucideIconPackTests
{
    [Test]
    [Arguments("wifi", "wireless")]
    [Arguments("waves-ladder", "pool")]
    public async Task GetIcons_ReturnsUpstreamKeywords(string name, string keyword)
    {
        // Arrange
        var sut = new LucideIconPack();

        // Act
        var icons = sut.GetIcons();

        // Assert
        await Assert.That(icons[name].Keywords).Contains(keyword);
    }

    [Test]
    public async Task GetIcons_SharesSingleSvgAttributesInstanceAcrossIcons()
    {
        // Arrange
        var sut = new LucideIconPack();

        // Act
        var icons = sut.GetIcons();

        // Assert
        await Assert.That(ReferenceEquals(icons["check"].Attributes, icons["wifi"].Attributes)).IsTrue();
    }

    [Test]
    public async Task GetIcons_ParsesShapesLazilyFromPreRenderedMarkup()
    {
        // Arrange
        var sut = new LucideIconPack();
        var icon = sut.GetIcons()["check"];

        // Act
        var shapes = icon.Shapes;

        // Assert
        await Assert.That(shapes.Count).IsGreaterThan(0);
        await Assert.That(shapes[0].Name).IsEqualTo("path");
        await Assert.That(shapes[0].Attributes.ContainsKey("d")).IsTrue();
        await Assert.That(((ICollection<SvgShape>)shapes).IsReadOnly).IsTrue();
    }
}
