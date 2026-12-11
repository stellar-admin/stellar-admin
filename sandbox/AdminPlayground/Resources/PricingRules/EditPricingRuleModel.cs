namespace AdminPlayground.Resources.PricingRules;

public sealed class EditPricingRuleModel
{
    public bool Active { get; set; }

    public string Carriers { get; set; } = "";

    public Guid Id { get; set; }

    public string Markets { get; set; } = "";

    public string Name { get; set; } = "";

    public string Notes { get; set; } = "";

    public string Options { get; set; } = "[]";

    public Guid RuleId { get; set; }
}
