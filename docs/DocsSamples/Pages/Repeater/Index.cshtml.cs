using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DocsSamples.Pages.Repeater;

public class Index : PageModel
{
    public IndexModel Model { get; set; } = new IndexModel();

    public void OnGet()
    {
        AddValidationErrors(ModelState, "Model.Validation");
    }

    public static void AddValidationErrors(ModelStateDictionary modelState, string prefix)
    {
        modelState.AddModelError($"{prefix}.Options[1].Amount", "Amount is required.");
        modelState.AddModelError(
            $"{prefix}.Options",
            "Include at least one tier under 25 kg for standard passengers."
        );
    }

    public class IndexModel
    {
        public PricingModel Intro { get; set; } = new PricingModel();

        public ItineraryModel Cards { get; set; } = new ItineraryModel();

        public ContactsModel Stacked { get; set; } = new ContactsModel();

        public PricingModel Validation { get; set; } = CreateValidationModel();

        public PricingModel Empty { get; set; } = new PricingModel { Options = [] };

        public PricingModel ReadOnly { get; set; } = new PricingModel();

        public PricingModel Disabled { get; set; } = new PricingModel();

        private static PricingModel CreateValidationModel() =>
            new()
            {
                Options =
                [
                    new()
                    {
                        Pieces = 1,
                        WeightKg = 23,
                        Amount = 55.00m,
                        Currency = "AUD",
                        Name = "Standard checked bag",
                    },
                    new()
                    {
                        Pieces = 2,
                        WeightKg = 32,
                        Amount = null,
                        Currency = "AUD",
                        Name = "Heavy sports equipment",
                    },
                ],
            };
    }

    public class PricingModel
    {
        [Display(
            Name = "Pricing options",
            Description = "Baggage tiers stored as a repeating list. Drag handles to reorder or press Alt+Up / Alt+Down."
        )]
        [MaxLength(6)]
        public List<PricingOptionItem> Options { get; set; } =
        [
            new()
            {
                Pieces = 1,
                WeightKg = 23,
                Amount = 55.00m,
                Currency = "AUD",
                Name = "Standard checked bag",
            },
            new()
            {
                Pieces = 2,
                WeightKg = 32,
                Amount = 120.00m,
                Currency = "AUD",
                Name = "Heavy sports equipment",
            },
        ];
    }

    public class PricingOptionItem
    {
        [Range(1, 10)]
        public int Pieces { get; set; } = 1;

        [Display(Name = "Weight (kg)")]
        [Range(1, 50)]
        public int WeightKg { get; set; } = 23;

        [Required]
        [Range(0, 10000)]
        public decimal? Amount { get; set; }

        [Required]
        public string Currency { get; set; } = "AUD";

        public string? Name { get; set; }
    }

    public class ItineraryModel
    {
        [Display(
            Name = "Flight legs",
            Description = "Multi-segment itinerary with separate cards for each leg."
        )]
        [Length(1, 4)]
        public List<FlightLegItem> Legs { get; set; } =
        [
            new()
            {
                Origin = "SYD",
                Destination = "SIN",
                FlightNumber = "QF1",
                Cabin = "Business",
                Notes = "Aisle seat preferred",
            },
            new()
            {
                Origin = "SIN",
                Destination = "LHR",
                FlightNumber = "QF1",
                Cabin = "Business",
                Notes = "",
            },
        ];
    }

    public class FlightLegItem
    {
        [Required]
        public string Origin { get; set; } = "";

        [Required]
        public string Destination { get; set; } = "";

        [Display(Name = "Flight")]
        [Required]
        public string FlightNumber { get; set; } = "";

        [Required]
        public string Cabin { get; set; } = "Economy";

        public string? Notes { get; set; }
    }

    public class ContactsModel
    {
        [Display(
            Name = "Emergency contacts",
            Description = "Stacked rows inside a single container with horizontal dividers."
        )]
        public List<ContactItem> Contacts { get; set; } =
        [
            new()
            {
                FullName = "Alex Rivera",
                Relationship = "Partner",
                Phone = "+61 412 345 678",
            },
            new()
            {
                FullName = "Sam Patel",
                Relationship = "Sibling",
                Phone = "+61 498 765 432",
            },
        ];
    }

    public class ContactItem
    {
        [Display(Name = "Full name")]
        [Required]
        public string FullName { get; set; } = "";

        public string? Relationship { get; set; }

        [Required]
        public string Phone { get; set; } = "";
    }
}
