using StellarAdmin;
using StellarAdmin.EntityFrameworkCore;
using StellarAdmin.ScenarioTesting.Hosting;
using VoyagerTravel.Models;

namespace StellarAdmin.Cli.Docs.Screenshots.ForeignKeys;

public sealed class ForeignKeysConfigureScenario : Scenario
{
    public override string Description =>
        "The booking create page with a traveller lookup using custom placeholders, hidden avatars and ten travellers per page.";

    public override string StartPath => "/stellaradmin/bookings/create";

    public override void ConfigureAdmin(StellarAdminBuilder admin)
    {
        admin.ConfigureBranding(branding => branding.Title = "Voyager Travel");
        admin.AddEfCoreResource<Traveller>(resource =>
        {
            resource.UseTitle(traveller => traveller.FirstName + " " + traveller.LastName);
            resource.Reference(reference =>
                reference
                    .UseDescription(traveller => traveller.Email)
                    .UseAvatar(traveller => traveller.AvatarUrl)
            );
            resource.Index(index => index.AddTable("travellers", table => table.EnablePaging()));
        });
        admin.AddEfCoreResource<Booking>(resource =>
        {
            resource.Index(index =>
                index.AddTable(
                    "bookings",
                    table =>
                    {
                        table.EnablePaging();
                        table.Columns(columns => columns.Add(booking => booking.Reference));
                    }
                )
            );
            resource.AllowCreate(create =>
                create.Fields(fields =>
                {
                    // Two columns, so the lookup takes only half the form's width
                    fields.Columns(2);
                    fields
                        .Add(booking => booking.TravellerId)
                        .UseLookupSelectEditor(lookup =>
                        {
                            lookup.Placeholder = "Select a traveller";
                            lookup.SearchPlaceholder = "Name or email";
                            lookup.ShowMedia = false;
                            lookup.PageSize = 10;
                        });
                })
            );
        });
    }
}
