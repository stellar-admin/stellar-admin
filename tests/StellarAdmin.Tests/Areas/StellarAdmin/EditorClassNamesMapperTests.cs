using StellarAdmin.Areas.StellarAdmin;
using StellarAdmin.Resources.Editors;

namespace StellarAdmin.Tests.Areas.StellarAdmin;

public class EditorClassNamesMapperTests
{
    [Test]
    public async Task ForSelect_WithAllPartsSet_MapsEveryClassName()
    {
        // Arrange
        var editor = new SelectEditor();
        editor.ClassNames.Content = "content-cls";
        editor.ClassNames.Control = "control-cls";
        editor.ClassNames.Description = "desc-cls";
        editor.ClassNames.Error = "error-cls";
        editor.ClassNames.Item = "item-cls";
        editor.ClassNames.Label = "label-cls";
        editor.ClassNames.Popover = "popover-cls";
        editor.ClassNames.Root = "root-cls";
        editor.ClassNames.Trigger = "trigger-cls";

        // Act
        var result = EditorClassNamesMapper.ForSelect(editor);

        // Assert
        await Assert.That(result.Content).IsEqualTo("content-cls");
        await Assert.That(result.Control).IsEqualTo("control-cls");
        await Assert.That(result.Description).IsEqualTo("desc-cls");
        await Assert.That(result.Error).IsEqualTo("error-cls");
        await Assert.That(result.Item).IsEqualTo("item-cls");
        await Assert.That(result.Label).IsEqualTo("label-cls");
        await Assert.That(result.Popover).IsEqualTo("popover-cls");
        await Assert.That(result.Root).IsEqualTo("root-cls");
        await Assert.That(result.Trigger).IsEqualTo("trigger-cls");
    }
}
