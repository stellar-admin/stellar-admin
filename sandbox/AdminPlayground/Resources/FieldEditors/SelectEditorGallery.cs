using System.ComponentModel.DataAnnotations;

namespace AdminPlayground.Resources.FieldEditors;

// Each property is one SelectEditor scenario, and its display name describes the scenario.
public sealed class SelectEditorGallery
    : FieldEditorGalleryRecord,
        IFieldEditorGalleryRecord<SelectEditorGallery>
{
    // Inferred choices

    [Display(Name = "enum · non-nullable (not clearable)")]
    public GalleryCabin Cabin { get; set; }

    [Display(Name = "enum? · optional (clearable, falls back to Not set)")]
    public GalleryCabin? OptionalCabin { get; set; }

    [Required]
    [Display(Name = "enum? · [Required]")]
    public GalleryCabin? RequiredCabin { get; set; }

    [Display(Name = "bool?")]
    public bool? Insured { get; set; }

    [Display(Name = "enum · [Display(GroupName)]")]
    public GalleryFare Fare { get; set; }

    // Placeholder, clearing and search

    [Display(Name = "enum? · Placeholder")]
    public GalleryCabin? PlaceholderCabin { get; set; }

    [Display(Name = "enum? · EmptyChoiceText fallback")]
    public GalleryCabin? EmptyChoiceTextCabin { get; set; }

    [Display(Name = "enum? · EmptyChoice.Omit")]
    public GalleryCabin? UnclearableCabin { get; set; }

    [Display(Name = "enum · EmptyChoice.Include")]
    public GalleryCabin AlwaysClearableCabin { get; set; }

    [Display(Name = "string? · EnableSearch() · groups, disabled group and disabled item")]
    public string? SearchableAirport { get; set; }

    [Display(Name = "string? · EnableSearch(StartsWith) · custom placeholder and empty text")]
    public string? PrefixSearchAirport { get; set; }

    // Rich items (media and descriptions)

    [Display(Name = "string? · ItemMedia.Icon + descriptions + EnableSearch()")]
    public string? Transport { get; set; }

    [Display(Name = "string? · ItemMedia.Avatar (photos and initials) + descriptions")]
    public string? Guide { get; set; }

    [Display(Name = "string? · ItemMedia.Image + descriptions")]
    public string? City { get; set; }

    [Display(Name = "string? · ItemMedia.Code + descriptions")]
    public string? AirportCode { get; set; }

    [Display(Name = "string? · descriptions without media")]
    public string? DescribedSeat { get; set; }

    // Multiple selection

    [Display(Name = "List<enum> · multiple")]
    public List<GalleryCabin> Cabins { get; set; } = [];

    [Display(Name = "string[] · multiple · EnableSearch() · ShowSelectAll · MaxLabels = 2")]
    public string[] Amenities { get; set; } = [];

    [Display(Name = "string[] · multiple · EmptyChoice.Omit · ShowSelectAll")]
    public string[] OmittedClearAmenities { get; set; } = [];

    [Display(Name = "string[] · multiple · ItemMedia.Icon + descriptions")]
    public string[] MultiTransports { get; set; } = [];

    // Dependent choices

    [Display(Name = "Region (parent SelectEditor)")]
    public string? Region { get; set; }

    [Display(Name = "City (depends on Region · single SelectEditor)")]
    public string? RegionCity { get; set; }

    [Display(Name = "Highlights (depends on Region · multiple SelectEditor)")]
    public string[] RegionHighlights { get; set; } = [];

    // Presentation, states and class names

    [Display(Name = "enum? · Presentation = Sheet")]
    public GalleryCabin? SheetCabin { get; set; }

    [Display(Name = "enum? · Presentation = Auto")]
    public GalleryCabin? AutoCabin { get; set; }

    [Display(Name = "enum · this display name is replaced by the field Title")]
    public GalleryCabin TitledCabin { get; set; }

    [Display(Name = "enum · field Description")]
    public GalleryCabin FieldDescribedCabin { get; set; }

    [Editable(false)]
    [Display(Name = "enum · [Editable(false)]")]
    public GalleryCabin ReadOnlyCabin { get; set; }

    [Display(Name = "enum · Disabled()")]
    public GalleryCabin DisabledCabin { get; set; }

    [Display(Name = "enum? · ClassNames (Control, Trigger, Popover, Item)")]
    public GalleryCabin? StyledCabin { get; set; }

    public static SelectEditorGallery CreateSample() =>
        new()
        {
            Cabin = GalleryCabin.PremiumEconomy,
            OptionalCabin = GalleryCabin.Business,
            RequiredCabin = GalleryCabin.Economy,
            Insured = true,
            Fare = GalleryFare.Flex,
            PlaceholderCabin = null,
            EmptyChoiceTextCabin = null,
            UnclearableCabin = GalleryCabin.Business,
            AlwaysClearableCabin = GalleryCabin.First,
            SearchableAirport = "LIS",
            PrefixSearchAirport = "MAD",
            Transport = "train",
            Guide = "ana",
            City = "lisbon",
            AirportCode = "LIS",
            DescribedSeat = "window",
            Cabins = [GalleryCabin.Economy, GalleryCabin.Business],
            Amenities = ["wifi", "lounge", "priority"],
            OmittedClearAmenities = ["baggage", "seat"],
            MultiTransports = ["flight", "ferry"],
            Region = "europe",
            RegionCity = "lisbon",
            RegionHighlights = ["trams", "tiles"],
            SheetCabin = GalleryCabin.Economy,
            AutoCabin = GalleryCabin.PremiumEconomy,
            TitledCabin = GalleryCabin.Business,
            FieldDescribedCabin = GalleryCabin.Economy,
            ReadOnlyCabin = GalleryCabin.First,
            DisabledCabin = GalleryCabin.First,
            StyledCabin = GalleryCabin.PremiumEconomy,
        };
}
