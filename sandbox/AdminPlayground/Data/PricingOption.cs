using System.ComponentModel.DataAnnotations;

namespace AdminPlayground.Data;

public sealed class PricingOption
{
    [Required]
    public decimal Amount { get; set; }

    [Required]
    public string Currency { get; set; } = "";

    public string? Name { get; set; }

    [Required]
    public int Pieces { get; set; }

    [Required]
    public int Weight { get; set; }
}
