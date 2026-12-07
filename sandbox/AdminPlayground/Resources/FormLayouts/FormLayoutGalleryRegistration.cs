using AdminPlayground.Resources.FieldEditors;
using Microsoft.Extensions.DependencyInjection;
using StellarAdmin;
using StellarAdmin.Resources.Builders;
using StellarAdmin.Resources.Displays;
using StellarAdmin.Resources.Editors;
using StellarAdmin.UI;

namespace AdminPlayground.Resources.FormLayouts;

// Visual harness for form grid layouts. See docs/plans/archive/dashboard-form-grid.md. Resize the window, or open
// the create forms from a lookup's New button, to see each breakpoint.
internal static class FormLayoutGalleryRegistration
{
    private const string Group = "Form layouts";

    internal static void AddFormLayoutGallery(this StellarAdminBuilder admin)
    {
        admin.Services.AddSingleton<LayoutDestinationStore>();
        admin.Services.AddSingleton<LayoutDestinationLookupSource>();
        admin.AddLayoutResource<ColumnsLayoutGallery>(
            "form-columns",
            "Columns",
            10,
            FormSectionLayout.Stacked,
            ConfigureColumnsFields
        );
        admin.AddLayoutResource<SpansLayoutGallery>(
            "form-spans",
            "Spans",
            20,
            FormSectionLayout.Stacked,
            ConfigureSpansFields
        );
        admin.AddLayoutResource<SectionsLayoutGallery>(
            "form-sections",
            "Sections and groups",
            30,
            FormSectionLayout.Card,
            ConfigureSectionsFields
        );
        admin.AddLayoutResource<SectionLayoutsGallery>(
            "form-section-layouts",
            "Section layouts",
            40,
            FormSectionLayout.Split,
            ConfigureSectionLayoutsFields
        );
        admin.AddLayoutResource<MixedEditorsLayoutGallery>(
            "form-mixed-editors",
            "Mixed editors",
            50,
            FormSectionLayout.Stacked,
            ConfigureMixedEditorsFields
        );
        admin.AddLayoutResource<DisplayFieldsLayoutGallery>(
            "form-display-fields",
            "Display fields",
            55,
            FormSectionLayout.Card,
            ConfigureDisplayFieldsFields,
            ConfigureDisplayFieldsColumns,
            ConfigureDisplayFieldsView
        );
        admin.AddDisplayColumnsResource();
        admin.AddDestinationResource();
    }

    private static void AddLayoutResource<TRecord>(
        this StellarAdminBuilder admin,
        string slug,
        string label,
        int order,
        FormSectionLayout sectionLayout,
        Action<ResourceFieldsBuilder<TRecord>> configureFields,
        Action<ResourceTableColumnsBuilder<TRecord>>? configureColumns = null,
        Action<ResourceViewFieldsBuilder<TRecord>>? configureView = null
    )
        where TRecord : FieldEditorGalleryRecord, IFieldEditorGalleryRecord<TRecord>
    {
        admin.AddResource<TRecord>(
            slug,
            resource =>
            {
                resource.PluralLabel = label;
                resource.SingularLabel = label;
                resource.SidebarItem(item =>
                {
                    item.Group = Group;
                    item.Order = order;
                });
                resource.UseDataSource<FieldEditorGalleryDataSource<TRecord>>();
                resource.UseKey(record => record.Id);
                resource.Index(index =>
                    index.AddTable(
                        "records",
                        table =>
                            table.Columns(
                                configureColumns ?? (columns => columns.Add(record => record.Id))
                            )
                    )
                );
                resource.AllowCreate(create =>
                {
                    create.SectionLayout = sectionLayout;
                    create.Fields(configureFields);
                });
                resource.AllowEdit(edit =>
                {
                    edit.SectionLayout = sectionLayout;
                    edit.Fields(configureFields);
                });
                if (configureView is not null)
                {
                    resource.AllowView(view =>
                    {
                        view.SectionLayout = sectionLayout;
                        view.Fields(configureView);
                    });
                }
            }
        );
    }

    // Every column shows its type's default display
    private static void ConfigureDisplayFieldsColumns(
        ResourceTableColumnsBuilder<DisplayFieldsLayoutGallery> columns
    )
    {
        columns.Add(record => record.TravellerName);
        columns.Add(record => record.Departure);
        columns.Add(record => record.CreatedAt);
        columns.Add(record => record.CheckIn);
        columns.Add(record => record.Cabin);
        columns.Add(record => record.IsPaid);
        columns.Add(record => record.Total);
        columns.Add(record => record.ContactEmail);
        columns.Add(record => record.HotelWebsite);
        columns.Add(record => record.HotelPhone);
    }

    // The same booking with configured column displays, a [UIHint] template and empty text
    private static void AddDisplayColumnsResource(this StellarAdminBuilder admin)
    {
        admin.AddResource<DisplayColumnsGallery>(
            "form-display-columns",
            resource =>
            {
                resource.PluralLabel = "Display columns";
                resource.SingularLabel = "Display columns";
                resource.SidebarItem(item =>
                {
                    item.Group = Group;
                    item.Order = 56;
                });
                resource.UseDataSource<FieldEditorGalleryDataSource<DisplayColumnsGallery>>();
                resource.Index(index =>
                    index.AddTable(
                        "records",
                        table =>
                            table.Columns(columns =>
                            {
                                columns.Add(record => record.BookingReference);
                                columns.Add(record => record.Status);
                                columns.Add(
                                    record => record.Cabin,
                                    column => column.UseDisplay<BadgeDisplay>()
                                );
                                columns.Add(
                                    record => record.IsPaid,
                                    column =>
                                        column.UseDisplay<BooleanDisplay>(boolean =>
                                        {
                                            boolean.Appearance =
                                                BooleanDisplayAppearance.IconAndText;
                                            boolean.TrueText = "Paid";
                                            boolean.FalseText = "Unpaid";
                                        })
                                );
                                columns.Add(
                                    record => record.Total,
                                    column =>
                                        column.UseDisplay<NumberDisplay>(number =>
                                            number.Format = "C"
                                        )
                                );
                                columns.Add(
                                    record => record.Departure,
                                    column =>
                                        column.UseDisplay<DateDisplay>(date =>
                                            date.Format = "ddd d MMM"
                                        )
                                );
                                columns.Add(
                                    record => record.Itinerary,
                                    column =>
                                        column.UseDisplay<TextDisplay>(text => text.LineClamp = 2)
                                );
                                columns.Add(
                                    record => record.UpdatedAt,
                                    column => column.EmptyText = "Never"
                                );
                                columns.Add(
                                    record => record.CreatedAt,
                                    column =>
                                    {
                                        column.Title = "Created (built-in)";
                                        column.UseBuiltInRendering();
                                    }
                                );
                            })
                    )
                );
            }
        );
    }

    // The section create form is Split with two columns, so the sheet shows it stacked and narrow
    private static void AddDestinationResource(this StellarAdminBuilder admin)
    {
        admin.AddResource<LayoutDestination>(
            "form-destinations",
            resource =>
            {
                resource.PluralLabel = "Destinations";
                resource.SingularLabel = "Destination";
                resource.SidebarItem(item =>
                {
                    item.Group = Group;
                    item.Order = 60;
                });
                resource.UseDataSource<LayoutDestinationDataSource>();
                resource.Index(index =>
                    index.AddTable(
                        "destinations",
                        table =>
                            table.Columns(columns =>
                            {
                                columns.Add(destination => destination.Name);
                                columns.Add(destination => destination.Code);
                                columns.Add(destination => destination.Country);
                            })
                    )
                );
                resource.AllowCreate<CreateLayoutDestinationModel, CreateLayoutDestinationHandler>(
                    create =>
                        create.Fields(fields =>
                            fields.AddSection(
                                "Destination",
                                section =>
                                {
                                    section.Description = "This is a description for destination.";

                                    section.Layout = FormSectionLayout.Split;
                                    section.Columns(columns => columns.Small(2));
                                    section.Add(model => model.Name);
                                    section.Add(model => model.Code);
                                    section.Add(model => model.Country);
                                    section.Add(model => model.Region);
                                    section
                                        .Add(model => model.Notes)
                                        .UseTextareaEditor(textarea => textarea.Rows = 3)
                                        .ColumnSpanFull();
                                }
                            )
                        )
                );
            }
        );
    }

    private static void ConfigureColumnsFields(ResourceFieldsBuilder<ColumnsLayoutGallery> fields)
    {
        fields.AddSection(
            "Columns(3)",
            section =>
            {
                section.Description = "One column below Medium (40rem), three from Medium.";
                section.Columns(3);
                section.Add(model => model.TripName);
                section.Add(model => model.Destination);
                section.Add(model => model.Departure);
                section.Add(model => model.ReturnDate);
                section.Add(model => model.Travellers);
                section.Add(model => model.Budget);
            }
        );
        fields.AddSection(
            "Columns(columns => columns.Small(2).Medium(3).Large(4))",
            section =>
            {
                section.Description =
                    "One column by default, two from Small (30rem), three from Medium (40rem) and four from Large (56rem).";
                section.Columns(columns => columns.Small(2).Medium(3).Large(4));
                section.Add(model => model.FirstName);
                section.Add(model => model.LastName);
                section.Add(model => model.Email);
                section.Add(model => model.Phone);
                section.Add(model => model.PassportNumber);
                section.Add(model => model.Nationality);
                section.Add(model => model.LoyaltyNumber);
                section.Add(model => model.SeatPreference);
            }
        );
        fields.AddSection(
            "Columns(columns => columns.Base(2))",
            section =>
            {
                section.Description = "Two columns at every width, even on a phone.";
                section.Columns(columns => columns.Base(2));
                section.Add(model => model.Street);
                section.Add(model => model.City);
                section.Add(model => model.PostalCode);
                section.Add(model => model.Country);
            }
        );
        fields.AddSection(
            "No Columns",
            section =>
            {
                section.Description = "The default: one column at every width.";
                section.Add(model => model.EmergencyContact);
                section.Add(model => model.EmergencyPhone);
            }
        );
    }

    private static void ConfigureSpansFields(ResourceFieldsBuilder<SpansLayoutGallery> fields)
    {
        fields.AddSection(
            "Spans in Columns(4)",
            section =>
            {
                section.Description =
                    "Items fill the grid in order and wrap. Below Medium the grid has one column, so every item takes a row.";
                section.Columns(4);
                section.Add(model => model.Airline);
                section.Add(model => model.FlightNumber);
                section.Add(model => model.Route).ColumnSpan(2);
                section.Add(model => model.Terminal).ColumnSpan(3);
                section.Add(model => model.Gate);
                section.Add(model => model.Remarks).ColumnSpanFull();
                section.Add(model => model.Departs).ColumnSpan(2);
                section.Add(model => model.Arrives).ColumnSpan(2);
            }
        );
        fields.AddSection(
            "Spans per breakpoint in Small(2).Medium(4)",
            section =>
            {
                section.Description =
                    "An unset breakpoint uses the next smaller one, and each span is capped at the grid's columns.";
                section.Columns(columns => columns.Small(2).Medium(4));
                section.Add(model => model.Hotel).ColumnSpan(span => span.SmallFull().Medium(2));
                section.Add(model => model.CheckIn);
                section.Add(model => model.CheckOut);
                section.Add(model => model.RoomType).ColumnSpan(span => span.Small(2).Medium(3));
                section.Add(model => model.Guests);
                section
                    .Add(model => model.SpecialRequests)
                    .ColumnSpan(span => span.SmallFull().Medium(2).LargeFull());
            }
        );
        fields.AddSection(
            "Spans larger than Columns(2)",
            section =>
            {
                section.Description = "A span of 4 or 12 is reduced to the grid's two columns.";
                section.Columns(2);
                section.Add(model => model.CarRental).ColumnSpan(4);
                section.Add(model => model.PickUp);
                section.Add(model => model.DropOff);
                section.Add(model => model.Insurance).ColumnSpan(12);
            }
        );
        fields.AddSection(
            "Fewer items than Columns(4)",
            section =>
            {
                section.Description = "The remaining columns stay empty.";
                section.Columns(4);
                section.Add(model => model.Visa);
                section.Add(model => model.VisaExpiry);
            }
        );
        fields.AddSection(
            "Starts in Columns(3)",
            section =>
            {
                section.Description =
                    "A start of 1 begins a new row, and a later start leaves the columns before it empty. Starts are dropped below Medium, where the grid has one column.";
                section.Columns(3);
                section.Add(model => model.LeadTraveller);
                section.Add(model => model.Total).ColumnStart(3);
                section.Add(model => model.Outbound).ColumnStart(1);
                section.Add(model => model.Inbound);
                section.Add(model => model.PartySize);
                section
                    .Add(model => model.Notes)
                    .ColumnSpan(2)
                    .ColumnStart(start => start.Base(2).Large(1));
            }
        );
    }

    private static void ConfigureSectionsFields(ResourceFieldsBuilder<SectionsLayoutGallery> fields)
    {
        fields.Columns(columns => columns.Medium(2).Large(3));
        fields.AddSection(
            "Traveller",
            section =>
            {
                section.Description =
                    "The form has two columns from Medium and three from Large. This section spans two from Large and has Columns(2) of its own.";
                section.ColumnSpan(span => span.Large(2));
                section.Columns(2);
                section.Add(model => model.FirstName);
                section.Add(model => model.LastName);
                section.Add(model => model.Email);
                section.Add(model => model.Phone);
            }
        );
        fields.AddSection(
            "Loyalty",
            section =>
            {
                section.Description = "Span 1.";
                section.Add(model => model.LoyaltyProgramme);
                section.Add(model => model.LoyaltyNumber);
            }
        );
        fields.AddSection(
            "Itinerary",
            section =>
            {
                section.Description =
                    "ColumnSpanFull with Small(2).Large(4): a group stacks two fields in one cell, and a group spanning two columns has Small(2). A plain Columns(2) would keep one column, since the group is narrower than Medium (40rem).";
                section.ColumnSpanFull();
                section.Columns(columns => columns.Small(2).Large(4));
                section.AddGroup(group =>
                {
                    group.Add(model => model.Origin);
                    group.Add(model => model.Destination);
                });
                section.AddGroup(group =>
                {
                    group.ColumnSpan(2);
                    group.Columns(columns => columns.Small(2));
                    group.Add(model => model.Departure);
                    group.Add(model => model.ReturnDate);
                });
                section.Add(model => model.Travellers);
            }
        );
        fields.AddSection(
            "Preferences",
            section =>
            {
                section.Description =
                    "Spans two columns. A group with Columns(2) holds a stacked group and a field.";
                section.ColumnSpan(2);
                section.AddGroup(group =>
                {
                    group.Columns(2);
                    group.AddGroup(inner =>
                    {
                        inner.Add(model => model.Seat);
                        inner.Add(model => model.Meal);
                    });
                    group.Add(model => model.Notes);
                });
            }
        );
        fields.AddSection(
            "Emergency contact",
            section =>
            {
                section.Description = "Span 1, filling the last cell.";
                section.Add(model => model.EmergencyContact);
                section.Add(model => model.EmergencyPhone);
            }
        );
    }

    private static void ConfigureSectionLayoutsFields(
        ResourceFieldsBuilder<SectionLayoutsGallery> fields
    )
    {
        fields.AddSection(
            "Form layout",
            section =>
            {
                section.Description = "No Layout, so the section uses the form's Split layout.";
                section.Columns(2);
                section.Add(model => model.TripName);
                section.Add(model => model.Budget);
            }
        );
        fields.AddSection(
            "Layout = Stacked",
            section =>
            {
                section.Description = "Overrides the form's Split layout.";
                section.Layout = FormSectionLayout.Stacked;
                section.Columns(2);
                section.Add(model => model.Airline);
                section.Add(model => model.FlightNumber);
            }
        );
        fields.AddSection(
            "Layout = Card",
            section =>
            {
                section.Description = "Overrides the form's Split layout.";
                section.Layout = FormSectionLayout.Card;
                section.Columns(2);
                section.Add(model => model.Hotel);
                section.Add(model => model.RoomType);
            }
        );
        fields.AddSection(
            "Create sheet",
            section =>
            {
                section.Description =
                    "New opens the destination create form in the sheet. Its section is Split with Small(2), and the sheet stacks it.";
                section.Add(model => model.Destination).UseLookupSelectEditor(UseDestinations);
            }
        );
    }

    private static void ConfigureMixedEditorsFields(
        ResourceFieldsBuilder<MixedEditorsLayoutGallery> fields
    )
    {
        fields.AddSection(
            "Gallery options",
            section =>
            {
                section.Description =
                    "Turn on Reject every field to see error messages in every column.";
                section.Columns(2);
                section.Add(record => record.RejectEveryField);
                section.Add(record => record.SkipClientValidation);
            }
        );
        fields.AddSection(
            "Editors in Columns(3)",
            section =>
            {
                section.Description =
                    "Text, select, lookup, date, number, radio group, textarea and toggle editors of different heights.";
                section.Columns(3);
                section.Add(model => model.TravellerName);
                section.Add(model => model.Cabin).UseNativeSelectEditor();
                section.Add(model => model.Destination).UseLookupSelectEditor(UseDestinations);
                section.Add(model => model.Departure);
                section.Add(model => model.CheckedBags);
                section.Add(model => model.SeatCabin).UseRadioGroupEditor();
                section
                    .Add(model => model.Notes)
                    .UseTextareaEditor(textarea => textarea.Rows = 4)
                    .ColumnSpan(2);
                section.Add(model => model.Insurance).UseToggleEditor();
            }
        );
        fields.AddSection(
            "Horizontal fields in Columns(2)",
            section =>
            {
                section.Description = "Toggles and checkboxes keep their label beside the control.";
                section.Columns(2);
                section.Add(model => model.EmailUpdates).UseToggleEditor();
                section.Add(model => model.TextMessages).UseToggleEditor();
                section.Add(model => model.AcceptTerms).UseCheckboxEditor();
                section.Add(model => model.SharePartners).UseCheckboxEditor();
            }
        );
    }

    private static void ConfigureDisplayFieldsFields(
        ResourceFieldsBuilder<DisplayFieldsLayoutGallery> fields
    )
    {
        fields.AddDisplayField(model => model.Summary);
        fields.AddSection(
            "Display fields among inputs in Columns(3)",
            section =>
            {
                section.Description =
                    "AddDisplayField beside Add: labels and rows line up with the inputs, and nothing is bound.";
                section.Columns(3);
                section.Add(model => model.TravellerName);
                section.Add(model => model.Destination);
                section.AddDisplayField(model => model.BookingReference);
                section.Add(model => model.Departure);
                section
                    .AddDisplayField(model => model.Total)
                    .UseDisplay<NumberDisplay>(number => number.Format = "€#,##0.00");
                section.AddDisplayField(model => model.IsPaid);
            }
        );
        fields.AddDetails(
            "AddDetails in Columns(3)",
            details =>
            {
                details.Description =
                    "Stacked labels; the cabin uses UseDisplay<BadgeDisplay>, the status a [UIHint] template that picks the badge by value, and the notes are empty.";
                details.Columns(3);
                details.Add(model => model.BookingReference);
                details
                    .Add(model => model.Cabin)
                    .UseDisplay<BadgeDisplay>(badge => badge.Variant = BadgeVariant.Outline);
                details.Add(model => model.Status);
                details.Add(model => model.IsPaid);
                details
                    .Add(model => model.Total)
                    .UseDisplay<NumberDisplay>(number => number.Format = "€#,##0.00");
                details.Add(model => model.ContactEmail).ColumnSpan(2);
                var notes = details.Add(model => model.AgentNotes).ColumnSpanFull();
                notes.EmptyText = "No notes";
            }
        );
        fields.AddDetails(
            "Standard displays in Columns(3)",
            details =>
            {
                details.Description =
                    "No UseDisplay: each value renders with the default display for its type or data type, and the created date with its [DisplayFormat].";
                details.Columns(3);
                details.Add(model => model.HotelWebsite);
                details.Add(model => model.HotelPhone);
                details.Add(model => model.ContactEmail);
                details.Add(model => model.Departure);
                details.Add(model => model.CheckIn);
                details.Add(model => model.CreatedAt);
                details.Add(model => model.Cabin);
                details.Add(model => model.Nights);
                details.Add(model => model.IsPaid);
                details.Add(model => model.Itinerary).ColumnSpanFull();
            }
        );
        fields.AddDetails(
            "Display settings in Columns(3)",
            details =>
            {
                details.Description =
                    "Formats on NumberDisplay and DateDisplay, BooleanDisplay text, a link that opens in the same tab, a clamped multiline text, and UseBuiltInRendering.";
                details.Columns(3);
                details
                    .Add(model => model.Total)
                    .UseDisplay<NumberDisplay>(number => number.Format = "N2");
                details
                    .Add(model => model.Departure)
                    .UseDisplay<DateDisplay>(date => date.Format = "dddd d MMMM yyyy");
                details
                    .Add(model => model.IsPaid)
                    .UseDisplay<BooleanDisplay>(boolean =>
                    {
                        boolean.Appearance = BooleanDisplayAppearance.IconAndText;
                        boolean.TrueText = "Paid in full";
                    });
                details
                    .Add(model => model.HotelWebsite)
                    .UseDisplay<LinkDisplay>(link => link.OpenInNewTab = false);
                details.Add(
                    model => model.IsPaid,
                    field =>
                    {
                        field.Title = "Paid (text)";
                        field.UseDisplay<BooleanDisplay>(boolean =>
                            boolean.Appearance = BooleanDisplayAppearance.Text
                        );
                    }
                );
                details.Add(
                    model => model.CreatedAt,
                    field =>
                    {
                        field.Title = "Created (built-in)";
                        field.UseBuiltInRendering();
                    }
                );
                details
                    .Add(model => model.Itinerary)
                    .ColumnSpanFull()
                    .UseDisplay<TextDisplay>(text => text.LineClamp = 2);
            }
        );
        fields.AddDetails(
            "Audit: horizontal and divided in Columns(2)",
            details =>
            {
                details.Description = "Orientation = Horizontal and Variant = Divided.";
                details.Orientation = DetailsOrientation.Horizontal;
                details.Variant = DetailsVariant.Divided;
                details.Columns(2);
                details.Add(model => model.CreatedAt);
                details.Add(model => model.CreatedBy);
                details.Add(model => model.UpdatedAt, field => field.EmptyText = "Never");
            }
        );
    }

    // The view page: every field is a display field, laid out with the same sections, groups and columns as a form
    private static void ConfigureDisplayFieldsView(
        ResourceViewFieldsBuilder<DisplayFieldsLayoutGallery> fields
    )
    {
        fields.Add(model => model.Summary);
        fields.AddSection(
            "Booking in Columns(3)",
            section =>
            {
                section.Description =
                    "Add is a display field on the view page; the cabin uses UseDisplay<BadgeDisplay> and the status a [UIHint] template.";
                section.Columns(3);
                section.Add(model => model.TravellerName);
                section.Add(model => model.Destination);
                section.Add(model => model.BookingReference);
                section
                    .Add(model => model.Cabin)
                    .UseDisplay<BadgeDisplay>(badge => badge.Variant = BadgeVariant.Outline);
                section.Add(model => model.Status);
                section.Add(model => model.IsPaid);
                section
                    .Add(model => model.Total)
                    .UseDisplay<NumberDisplay>(number => number.Format = "€#,##0.00");
                section.Add(model => model.ContactEmail).ColumnSpan(2);
                section.Add(model => model.AgentNotes, field => field.EmptyText = "No notes");
            }
        );
        fields.AddSection(
            "Trip: groups in Columns(2)",
            section =>
            {
                section.Description =
                    "Each column is a group of its own, and the itinerary spans both.";
                section.Columns(2);
                section.AddGroup(group =>
                {
                    group.Add(model => model.Departure);
                    group.Add(model => model.CheckIn);
                    group.Add(model => model.Nights);
                });
                section.AddGroup(group =>
                {
                    group.Add(model => model.HotelWebsite);
                    group.Add(model => model.HotelPhone);
                });
                section
                    .Add(model => model.Itinerary)
                    .ColumnSpanFull()
                    .UseDisplay<TextDisplay>(text => text.LineClamp = 2);
            }
        );
        fields.AddSection(
            "Audit: horizontal labels",
            section =>
            {
                section.Description =
                    "Orientation = Horizontal on the section, inherited by its nested section; Last updated sets its own.";
                section.Orientation = FieldOrientation.Horizontal;
                section.Columns(2);
                section.Add(model => model.CreatedAt);
                section.Add(model => model.CreatedBy);
                section.AddSection(
                    "Changes",
                    changes =>
                    {
                        changes.ColumnSpanFull();
                        changes.Columns(2);
                        changes.Add(model => model.Status);
                        changes.Add(
                            model => model.UpdatedAt,
                            field =>
                            {
                                field.EmptyText = "Never";
                                field.Orientation = DisplayFieldOrientation.Vertical;
                            }
                        );
                    }
                );
            }
        );
    }

    private static void UseDestinations<TModel>(LookupSelectEditor<TModel> lookup)
    {
        lookup.UseSource<LayoutDestinationLookupSource>();
        lookup.EnableCreate();
    }
}
