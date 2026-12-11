using StellarAdmin.Resources.Editors;

namespace AdminPlayground.Resources.PricingRules;

public sealed class PricingOptionsEditor : FieldEditor
{
    public string AddButtonText { get; set; } = "Add option";

    public override string TemplateName => "PricingOptionsEditor";
}
