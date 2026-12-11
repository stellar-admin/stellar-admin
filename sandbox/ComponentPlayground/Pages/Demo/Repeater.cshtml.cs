using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ComponentPlayground.Pages.Demo;

public class Repeater : PageModel
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    [BindProperty]
    public List<ContactInput> Contacts { get; set; } = DefaultContacts();

    [BindProperty]
    public List<FlightLegInput> Legs { get; set; } = DefaultLegs();

    [BindProperty]
    public List<PricingOptionInput> Options { get; set; } = DefaultOptions();

    public string? PostedContactsJson { get; private set; }

    public string? PostedLegsJson { get; private set; }

    public string? PostedOptionsJson { get; private set; }

    public void OnGet() { }

    public void OnPostSaveContacts()
    {
        KeepOnlyModelStatePrefix(nameof(Contacts));
        if (ModelState.IsValid)
        {
            PostedContactsJson = JsonSerializer.Serialize(Contacts, JsonOptions);
        }
    }

    public void OnPostSaveLegs()
    {
        KeepOnlyModelStatePrefix(nameof(Legs));
        if (ModelState.IsValid)
        {
            PostedLegsJson = JsonSerializer.Serialize(Legs, JsonOptions);
        }
    }

    public void OnPostSaveOptions()
    {
        KeepOnlyModelStatePrefix(nameof(Options));
        if (ModelState.IsValid)
        {
            PostedOptionsJson = JsonSerializer.Serialize(Options, JsonOptions);
        }
    }

    private static List<ContactInput> DefaultContacts() =>
        [
            new ContactInput
            {
                Name = "Clara Silva",
                Email = "clara@example.com",
                Role = "Primary",
            },
            new ContactInput
            {
                Name = "Jonas Lind",
                Email = "jonas@example.com",
                Role = "Billing",
            },
        ];

    private static List<FlightLegInput> DefaultLegs() =>
        [
            new FlightLegInput
            {
                Origin = "SYD",
                Destination = "SIN",
                FlightNumber = "QF81",
                Cabin = "Economy",
                Notes = "Window seat preferred",
            },
            new FlightLegInput
            {
                Origin = "SIN",
                Destination = "LHR",
                FlightNumber = "QF1",
                Cabin = "Premium Economy",
                Notes = "Extra legroom",
            },
        ];

    private static List<PricingOptionInput> DefaultOptions() =>
        [
            new PricingOptionInput
            {
                Pieces = 1,
                WeightKg = 23,
                Amount = 55.00m,
                Currency = "AUD",
                Name = "Standard checked bag",
            },
            new PricingOptionInput
            {
                Pieces = 2,
                WeightKg = 32,
                Amount = 120.00m,
                Currency = "AUD",
                Name = "Heavy sports equipment",
            },
        ];

    private void KeepOnlyModelStatePrefix(string prefix)
    {
        var toRemove = ModelState
            .Keys.Where(key =>
                !key.Equals(prefix, StringComparison.Ordinal)
                && !key.StartsWith(prefix + "[", StringComparison.Ordinal)
                && !key.StartsWith(prefix + ".", StringComparison.Ordinal)
            )
            .ToList();

        foreach (var key in toRemove)
        {
            ModelState.Remove(key);
        }
    }

    public class ContactInput
    {
        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        public string? Email { get; set; }

        [Required(ErrorMessage = "Name is required.")]
        public string? Name { get; set; }

        public string Role { get; set; } = "Primary";
    }

    public class FlightLegInput
    {
        public string Cabin { get; set; } = "Economy";

        [Required(ErrorMessage = "Destination is required.")]
        [StringLength(3, MinimumLength = 3, ErrorMessage = "Use a 3-letter airport code.")]
        public string? Destination { get; set; }

        [Display(Name = "Flight #")]
        [Required(ErrorMessage = "Flight number is required.")]
        public string? FlightNumber { get; set; }

        public string? Notes { get; set; }

        [Required(ErrorMessage = "Origin is required.")]
        [StringLength(3, MinimumLength = 3, ErrorMessage = "Use a 3-letter airport code.")]
        public string? Origin { get; set; }
    }

    public class PricingOptionInput
    {
        [Required(ErrorMessage = "Amount is required.")]
        [Range(0.01, 10000, ErrorMessage = "Amount must be greater than 0.")]
        public decimal? Amount { get; set; }

        [Required]
        public string Currency { get; set; } = "AUD";

        public string? Name { get; set; }

        [Range(1, 10, ErrorMessage = "Pieces must be between 1 and 10.")]
        public int Pieces { get; set; } = 1;

        [Range(1, 50, ErrorMessage = "Weight must be between 1 and 50 kg.")]
        public int WeightKg { get; set; } = 23;
    }
}
