using AdminPlayground.Data;
using StellarAdmin;
using StellarAdmin.EntityFrameworkCore;
using StellarAdmin.Resources.Builders;
using StellarAdmin.Resources.Displays;
using StellarAdmin.Resources.Editors;

namespace AdminPlayground.Resources.AncillariesSettings;

internal static class AncillariesSettingResourceRegistration
{
    private static readonly IReadOnlyList<ChoiceItem> ProviderChoices =
    [
        new("Alpha", "Alpha"),
        new("Beta", "Beta"),
        new("Blocked", "Blocked"),
    ];

    internal static void AddAncillariesSettingResource(this StellarAdminBuilder admin)
    {
        admin.AddEfCoreResource<AncillariesSetting>(resource =>
        {
            resource.UseTitle(setting => $"{setting.Provider} ({setting.Domain})");
            resource.SidebarItem(item =>
            {
                item.Group = "Commerce";
                item.Icon = "sliders-horizontal";
                item.Order = 25;
            });

            resource.Index(index =>
            {
                index.EnableSearch(
                    term =>
                        setting => setting.Provider.Contains(term) || setting.Domain.Contains(term),
                    search => search.Placeholder = "Search ancillaries settings..."
                );
                index.AddTable(
                    "ancillaries-settings",
                    table =>
                    {
                        table.Columns(columns =>
                        {
                            columns.Add(setting => setting.Provider, column => column.Sortable());
                            columns.Add(
                                setting =>
                                    setting.Domain.Split(
                                        ' ',
                                        StringSplitOptions.RemoveEmptyEntries
                                    ),
                                column =>
                                {
                                    column.Title = "Domains";
                                    column.UseDisplay<BadgeDisplay>();
                                }
                            );
                        });
                        table.DefaultSortBy(setting => setting.Provider);
                    }
                );
            });

            resource.AllowCreate(create =>
            {
                create.Fields(ConfigureFields);
                create.Events(events =>
                    events.OnCreating = async (context, cancellationToken) =>
                    {
                        var validator = context.Services.GetRequiredService<
                            IExternalValidator<AncillariesSetting>
                        >();
                        var result = await validator.ValidateAsync(
                            context.Entity,
                            cancellationToken
                        );
                        foreach (var error in result.Errors)
                        {
                            context.Fail(error.PropertyName, error.ErrorMessage);
                        }
                    }
                );
            });

            resource.AllowEdit(edit =>
            {
                edit.Fields(ConfigureFields);
                edit.Events(events =>
                    events.OnUpdating = async (context, cancellationToken) =>
                    {
                        var validator = context.Services.GetRequiredService<
                            IExternalValidator<AncillariesSetting>
                        >();
                        var result = await validator.ValidateAsync(
                            context.Entity,
                            cancellationToken
                        );
                        foreach (var error in result.Errors)
                        {
                            context.Fail(error.PropertyName, error.ErrorMessage);
                        }
                    }
                );
            });

            resource.AllowDelete();
        });
    }

    private static void ConfigureFields(ResourceFieldsBuilder<AncillariesSetting> fields)
    {
        fields
            .Add(setting => setting.Provider)
            .UseSelectEditor(select => select.UseItems(ProviderChoices));

        fields
            .Add(setting => setting.Domain)
            .HasConversion(
                convert: value => value.Split(' ', StringSplitOptions.RemoveEmptyEntries),
                convertBack: values => string.Join(' ', values)
            )
            .DependsOn(setting => setting.Provider)
            .UseSelectEditor(select =>
                select.UseItems(
                    (setting, _, _) => Task.FromResult(GetDomainChoices(setting.Provider))
                )
            );
    }

    private static IReadOnlyList<ChoiceItem> GetDomainChoices(string? provider) =>
        provider switch
        {
            "Alpha" => [new("AU", "AU"), new("NZ", "NZ"), new("SG", "SG"), new("JP", "JP")],
            "Beta" =>
            [
                new("US", "US"),
                new("CA", "CA"),
                new("UK", "UK"),
                new("DE", "DE"),
                new("FR", "FR"),
            ],
            "Blocked" => [new("AU", "AU"), new("NZ", "NZ")],
            _ => [],
        };
}
