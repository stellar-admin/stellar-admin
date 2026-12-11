namespace AdminPlayground.Data;

public sealed class PricingRule
{
    public bool Active { get; set; } = true;

    public string Carriers { get; set; } = "";

    public DateTime DateChanged { get; set; }

    public Guid Id { get; set; }

    public bool IsArchive { get; set; }

    public bool IsDeleted { get; set; }

    public string Markets { get; set; } = "";

    public string Name { get; set; } = "";

    public string Notes { get; set; } = "";

    public string Options { get; set; } = "[]";

    public Guid RuleId { get; set; }

    public string UserName { get; set; } = "";
}
