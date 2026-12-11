using System.ComponentModel.DataAnnotations;
using StellarAdmin.Resources.Editors;

namespace StellarAdmin.IntegrationTests.Fixtures;

public sealed class ConvertedOptionsEditor : FieldEditor
{
    public override string TemplateName => nameof(ConvertedOptionsEditor);
}

public sealed class ConvertedOptionItem
{
    [Required]
    public string Currency { get; set; } = "";

    public string? Name { get; set; }

    [Range(1, 100)]
    public int Pieces { get; set; }
}
