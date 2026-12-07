using System.ComponentModel.DataAnnotations;
using StellarAdmin.Resources.Editors;

namespace AdminPlayground.Resources.FieldEditors;

// Prototype gallery for LookupSelectEditor, covering single, multi, paging, search, media,
// dependent fields, inline table editing, and all EnableCreate placements.
public sealed class LookupSelectGallery
    : FieldEditorGalleryRecord,
        IFieldEditorGalleryRecord<LookupSelectGallery>
{
    // Single-select basics

    [Display(Name = "string? · UseSource (clearable)")]
    public string? Airport { get; set; }

    [Required]
    [Display(Name = "string · [Required] · UseSource")]
    public string? RequiredAirport { get; set; }

    [Display(Name = "string? · GetCode with GetDescription")]
    public string? CodeAirport { get; set; }

    [Display(Name = "string? · GetAvatar with GetDescription")]
    public string? AvatarAirport { get; set; }

    [Display(Name = "string? · GetImage with GetDescription")]
    public string? ImageAirport { get; set; }

    [Display(Name = "string? · GetIcon · ClassNames.Media")]
    public string? IconAirport { get; set; }

    // Search, paging & settings

    [Display(Name = "string? · PageSize 5 (scroll or arrow down to load more)")]
    public string? PagedAirport { get; set; }

    [Display(Name = "string? · MinimumSearchLength 2")]
    public string? SearchedAirport { get; set; }

    [Display(Name = "string? · Placeholder · SearchPlaceholder · AllowClear false")]
    public string? CustomLabelledAirport { get; set; }

    [Display(Name = "string? · ShowMedia false")]
    public string? MediaHiddenAirport { get; set; }

    [Display(Name = "string? · Presentation Auto (sheet on small touch screens)")]
    public string? AutoPresentationAirport { get; set; }

    [Display(Name = "string? · Presentation Sheet")]
    public string? SheetPresentationAirport { get; set; }

    [Display(Name = "string? · a value the source does not have")]
    public string? UnknownAirport { get; set; }

    // EnableCreate placements (compare Popup vs Trigger vs Both)

    [Display(Name = "Single · EnableCreate(Popup) — footer + empty state")]
    public string? CreatePopupAirport { get; set; }

    [Display(Name = "Single · EnableCreate(Trigger) — button beside trigger")]
    public string? CreateTriggerAirport { get; set; }

    [Display(Name = "Single · EnableCreate(Both) — popup footer + beside trigger")]
    public string? CreateBothAirport { get; set; }

    [Display(Name = "Multi · EnableCreate(Popup) — footer + empty state")]
    public List<string> CreatePopupDestinations { get; set; } = [];

    [Display(Name = "Multi · EnableCreate(Trigger) — button beside trigger")]
    public List<string> CreateTriggerDestinations { get; set; } = [];

    [Display(Name = "Multi · EnableCreate(Both) — popup footer + beside trigger")]
    public List<string> CreateBothDestinations { get; set; } = [];

    // Multi-select

    [Display(Name = "List<string> · GetCode + GetDescription (pins selected at top)")]
    public List<string> Destinations { get; set; } = [];

    [Display(Name = "string[] · GetAvatar · MaxLabels 2 · PageSize 5")]
    public string[] Guides { get; set; } = [];

    [MinLength(1)]
    [Display(Name = "List<string> · [MinLength(1)]")]
    public List<string> RequiredDestinations { get; set; } = [];

    // Dependent lookup select

    [Display(Name = "Parent · Country (filters the airport select below)")]
    public string? Country { get; set; }

    [Display(Name = "Dependent · Airport in selected country")]
    public string? CountryAirport { get; set; }

    // Read-only & disabled

    [Editable(false)]
    [Display(Name = "string? · [Editable(false)] · GetCode")]
    public string? ReadOnlyAirport { get; set; }

    [Display(Name = "string? · Disabled()")]
    public string? DisabledAirport { get; set; }

    [Editable(false)]
    [Display(Name = "List<string> · [Editable(false)]")]
    public List<string> ReadOnlyDestinations { get; set; } = [];

    [Display(Name = "List<string> · Disabled()")]
    public List<string> DisabledDestinations { get; set; } = [];

    public static LookupSelectGallery CreateSample() =>
        new()
        {
            Airport = "LIS",
            RequiredAirport = "JFK",
            CodeAirport = "AMS",
            AvatarAirport = "HKG",
            ImageAirport = "LIS",
            IconAirport = "JNB",
            PagedAirport = "DXB",
            SearchedAirport = "SIN",
            CustomLabelledAirport = "MAD",
            MediaHiddenAirport = "NBO",
            AutoPresentationAirport = "LHR",
            SheetPresentationAirport = "CDG",
            UnknownAirport = "XXX",
            CreatePopupAirport = null,
            CreateTriggerAirport = null,
            CreateBothAirport = "BCN",
            CreatePopupDestinations = ["LIS"],
            CreateTriggerDestinations = ["MAD"],
            CreateBothDestinations = ["LIS", "BCN"],
            Destinations = ["LIS", "MAD", "BCN"],
            Guides = ["ana-ribeiro", "bruno-costa", "camila-torres"],
            RequiredDestinations = ["JFK"],
            Country = "United States",
            CountryAirport = "JFK",
            ReadOnlyAirport = "ZRH",
            DisabledAirport = "CDG",
            ReadOnlyDestinations = ["CDG", "AMS"],
            DisabledDestinations = ["CDG", "AMS"],
        };
}

// Filters GalleryAirportStore by the selected Country for the dependent LookupSelectEditor demo
public sealed class CountryAirportLookupSource(GalleryAirportStore store)
    : LookupSource<GalleryAirport, string, string>
{
    public override Task<IReadOnlyCollection<GalleryAirport>> FindAsync(
        IReadOnlyCollection<string> values,
        CancellationToken cancellationToken
    ) =>
        Task.FromResult<IReadOnlyCollection<GalleryAirport>>(
            store.ToArray().Where(airport => values.Contains(airport.Code)).ToArray()
        );

    public override string? GetCode(GalleryAirport item) => item.Code;

    public override string? GetDescription(GalleryAirport item) => item.Country;

    public override string GetTitle(GalleryAirport item) => item.City;

    public override string GetValue(GalleryAirport item) => item.Code;

    public override Task<LookupPage<GalleryAirport>> SearchAsync(
        string country,
        LookupQuery query,
        CancellationToken cancellationToken
    )
    {
        var matches = store
            .ToArray()
            .Where(airport =>
                string.Equals(airport.Country, country, StringComparison.OrdinalIgnoreCase)
                && (
                    string.IsNullOrEmpty(query.Term)
                    || airport.City.Contains(query.Term, StringComparison.CurrentCultureIgnoreCase)
                    || airport.Code.Contains(query.Term, StringComparison.OrdinalIgnoreCase)
                )
            )
            .OrderBy(airport => airport.City)
            .ThenBy(airport => airport.Code)
            .ToArray();

        return Task.FromResult(
            new LookupPage<GalleryAirport>(
                matches.Skip(query.Skip).Take(query.Take).ToArray(),
                matches.Length > query.Skip + query.Take
            )
        );
    }
}

// Compact 4-field record for testing LookupSelectEditor inside inline-editable table rows
public sealed class LookupSelectInlineGallery
    : FieldEditorGalleryRecord,
        IFieldEditorGalleryRecord<LookupSelectInlineGallery>
{
    public string? Airport { get; set; }

    public string? HubAirport { get; set; }

    public List<string> Destinations { get; set; } = [];

    public static LookupSelectInlineGallery CreateSample() =>
        new()
        {
            Airport = "LIS",
            HubAirport = "AMS",
            Destinations = ["LIS", "MAD", "BCN"],
        };
}
