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

            resource.AllowCreate<AncillariesSettingForm>(
                form => form.Setting,
                create =>
                {
                    create.Fields(ConfigureFields);
                    create.Events(events =>
                        events.OnCreating = async (context, cancellationToken) =>
                        {
                            context.Entity.Domain = string.Join(' ', context.Model.Domains);

                            var validator = context.Services.GetRequiredService<
                                IExternalValidator<AncillariesSetting>
                            >();
                            var result = await validator.ValidateAsync(
                                context.Entity,
                                cancellationToken
                            );
                            foreach (var error in result.Errors)
                            {
                                context.Fail(error.ErrorMessage);
                            }
                        }
                    );
                }
            );

            resource.AllowEdit<AncillariesSettingForm>(
                form => form.Setting,
                edit =>
                {
                    edit.Fields(ConfigureFields);
                    edit.Events(events =>
                    {
                        events.OnLoaded = (context, _) =>
                        {
                            context.Model.Domains = context
                                .Entity.Domain.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                                .ToList();

                            return Task.CompletedTask;
                        };
                        events.OnUpdating = async (context, cancellationToken) =>
                        {
                            context.Entity.Domain = string.Join(' ', context.Model.Domains);

                            var validator = context.Services.GetRequiredService<
                                IExternalValidator<AncillariesSetting>
                            >();
                            var result = await validator.ValidateAsync(
                                context.Entity,
                                cancellationToken
                            );
                            foreach (var error in result.Errors)
                            {
                                context.Fail(error.ErrorMessage);
                            }
                        };
                    });
                }
            );

            resource.AllowDelete();
        });
    }

    private static void ConfigureFields(ResourceFieldsBuilder<AncillariesSettingForm> fields)
    {
        fields
            .Add(form => form.Setting.Provider)
            .UseSelectEditor(select => select.UseItems(ProviderChoices));

        fields
            .Add(form => form.Domains)
            .DependsOn(form => form.Setting.Provider)
            .UseSelectEditor(select =>
                select.UseItems(
                    (form, _, _) => Task.FromResult(GetDomainChoices(form.Setting.Provider))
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
