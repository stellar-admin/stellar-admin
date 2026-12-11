using System.Linq.Expressions;
using System.Reflection;
using AdminPlayground.Data;
using StellarAdmin;
using StellarAdmin.EntityFrameworkCore;
using StellarAdmin.Resources.Builders;
using StellarAdmin.Resources.Displays;
using StellarAdmin.Resources.Editors;
using StellarAdmin.Widgets;

namespace AdminPlayground.Resources.PricingRules;

internal static class PricingRuleResourceRegistration
{
    private static readonly IReadOnlyList<ChoiceItem> CarrierChoices =
    [
        new("AA", "AA — American Airlines"),
        new("BA", "BA — British Airways"),
        new("JL", "JL — Japan Airlines"),
        new("JQ", "JQ — Jetstar"),
        new("LH", "LH — Lufthansa"),
        new("NZ", "NZ — Air New Zealand"),
        new("QF", "QF — Qantas"),
        new("SQ", "SQ — Singapore Airlines"),
        new("UA", "UA — United Airlines"),
        new("VA", "VA — Virgin Australia"),
    ];

    private static readonly MethodInfo StringToLowerMethod = typeof(string).GetMethod(
        nameof(string.ToLower),
        Type.EmptyTypes
    )!;

    private static readonly MethodInfo StringContainsMethod = typeof(string).GetMethod(
        nameof(string.Contains),
        [typeof(string)]
    )!;

    internal static void AddPricingRuleResource(this StellarAdminBuilder admin)
    {
        admin.AddEfCoreResource<PricingRule>(resource =>
        {
            resource.UseTitle(rule => rule.Name);
            resource.Events(events =>
                events.OnQuerying = (context, _) =>
                {
                    context.Query = context.Query.Where(rule => !rule.IsArchive && !rule.IsDeleted);

                    return Task.CompletedTask;
                }
            );
            resource.SidebarItem(item =>
            {
                item.Group = "Commerce";
                item.Icon = "scale";
                item.Order = 26;
            });

            resource.Index(index =>
            {
                index.EnableScopes(scopes =>
                {
                    scopes.Add("active", "Active", rule => rule.Active);
                    scopes.Add("inactive", "Inactive", rule => !rule.Active);
                    scopes.Add("all", "All");
                    scopes.DefaultScope = "active";
                });

                index.EnableSearch(
                    BuildMultiWordNameSearch,
                    search => search.Placeholder = "Search pricing rules (all words match)..."
                );

                index.AddTable(
                    "pricing-rules",
                    table =>
                    {
                        table.Columns(columns =>
                        {
                            columns.Add(rule => rule.Name, column => column.Sortable());
                            columns.Add(
                                rule => PricingRuleFormatting.ParseCodes(rule.Carriers),
                                column =>
                                {
                                    column.Title = "Carriers";
                                    column.UseDisplay<BadgeDisplay>();
                                }
                            );
                            columns.Add(
                                rule => PricingRuleFormatting.ParseCodes(rule.Markets),
                                column =>
                                {
                                    column.Title = "Markets";
                                    column.UseDisplay<BadgeDisplay>();
                                }
                            );
                            columns.Add(rule => rule.Active, column => column.Sortable());
                            columns.Add(
                                rule => PricingRuleFormatting.FormatOptionsSummary(rule.Options),
                                column => column.Title = "Options"
                            );
                            columns.Add(rule => rule.UserName, column => column.Title = "Changed by");
                            columns.Add(
                                rule => rule.DateChanged,
                                column =>
                                {
                                    column.Title = "Changed";
                                    column.Sortable();
                                }
                            );
                        });
                        table.DefaultSortByDescending(rule => rule.DateChanged);
                    }
                );
            });

            resource.AllowView(view =>
                view.Fields(fields =>
                    {
                        fields.AddSection(
                            "Rule",
                            section =>
                            {
                                section.Columns(2);
                                section.Add(rule => rule.Name);
                                section.Add(rule => rule.Active);
                                section.Add(
                                    rule => PricingRuleFormatting.ParseCodes(rule.Carriers),
                                    field =>
                                    {
                                        field.Title = "Carriers";
                                        field.UseDisplay<BadgeDisplay>();
                                    }
                                );
                                section.Add(
                                    rule => PricingRuleFormatting.ParseCodes(rule.Markets),
                                    field =>
                                    {
                                        field.Title = "Markets";
                                        field.UseDisplay<BadgeDisplay>();
                                    }
                                );
                            }
                        );
                        fields.AddSection(
                            "Pricing options",
                            section =>
                            {
                                section.Add(
                                    rule => PricingRuleFormatting.FormatOptionsSummary(rule.Options),
                                    field => field.Title = "Options"
                                );
                            }
                        );
                        fields.AddSection(
                            "Audit",
                            section =>
                            {
                                section.Columns(2);
                                section.Add(rule => rule.UserName, field => field.Title = "Changed by");
                                section.Add(rule => rule.DateChanged, field => field.Title = "Date changed");
                                section.Add(rule => rule.Notes, field => field.ColumnSpan(2));
                            }
                        );
                    })
                    .Widgets(widgets =>
                        AddHistoryWidget(widgets, rule => new(rule.RuleId, rule.Id))
                    )
            );

            resource.AllowCreate(create =>
            {
                create.Events(events =>
                {
                    events.OnCreating = (context, _) =>
                    {
                        var id = Guid.NewGuid();
                        var userName =
                            context.Services.GetService<IHttpContextAccessor>()?.HttpContext?.User
                                ?.Identity?.Name
                            ?? "playground@voyager.test";

                        context.Entity.Id = id;
                        context.Entity.RuleId = id;
                        context.Entity.Name = context.Entity.Name.Trim();
                        context.Entity.Carriers = PricingRuleFormatting.NormalizeCodes(
                            context.Entity.Carriers
                        );
                        context.Entity.Markets = PricingRuleFormatting.NormalizeCodes(
                            context.Entity.Markets
                        );
                        context.Entity.IsArchive = false;
                        context.Entity.IsDeleted = false;
                        context.Entity.UserName = userName;
                        context.Entity.DateChanged = DateTime.UtcNow;
                        context.Entity.Notes = context.Entity.Notes.Trim();

                        return Task.CompletedTask;
                    };
                });

                create.Fields(fields =>
                {
                    fields.Add(rule => rule.Name);
                    fields.Add(rule => rule.Active);
                    fields
                        .Add(rule => rule.Carriers)
                        .HasConversion(
                            convert: PricingRuleFormatting.ParseCodes,
                            convertBack: PricingRuleFormatting.NormalizeCodes
                        )
                        .UseSelectEditor(select => select.UseItems(CarrierChoices));
                    fields.Add(
                        rule => rule.Markets,
                        field =>
                        {
                            field.Description =
                                "Enter 2-letter country codes separated by spaces, commas, or new lines. Saved trimmed, uppercased, deduplicated, and sorted.";
                            field
                                .HasConversion(
                                    convert: value => value,
                                    convertBack: PricingRuleFormatting.NormalizeCodes
                                )
                                .UseTextareaEditor();
                        }
                    );
                    fields.Add(
                        rule => rule.Options,
                        field =>
                        {
                            field.Description = "Baggage tiers stored as a JSON array.";
                            field
                                .HasConversion(
                                    convert: PricingRuleFormatting.DeserializeOptions,
                                    convertBack: PricingRuleFormatting.SerializeOptions
                                )
                                .UseEditor<PricingOptionsEditor>();
                        }
                    );
                    fields.Add(
                        rule => rule.Notes,
                        field =>
                        {
                            field.Description = "Optional note for the initial version.";
                            field.UseTextareaEditor();
                        }
                    );
                });
            });

            resource.AllowEdit<EditPricingRuleModel, EditPricingRuleHandler>(edit =>
            {
                edit.Fields(fields =>
                {
                    fields.Add(model => model.Name);
                    fields.Add(model => model.Active);
                    fields
                        .Add(model => model.Carriers)
                        .HasConversion(
                            convert: PricingRuleFormatting.ParseCodes,
                            convertBack: PricingRuleFormatting.NormalizeCodes
                        )
                        .UseSelectEditor(select => select.UseItems(CarrierChoices));
                    fields.Add(
                        model => model.Markets,
                        field =>
                        {
                            field.Description =
                                "Enter 2-letter country codes separated by spaces, commas, or new lines. Saved trimmed, uppercased, deduplicated, and sorted.";
                            field
                                .HasConversion(
                                    convert: value => value,
                                    convertBack: PricingRuleFormatting.NormalizeCodes
                                )
                                .UseTextareaEditor();
                        }
                    );
                    fields.Add(
                        model => model.Options,
                        field =>
                        {
                            field.Description = "Baggage tiers stored as a JSON array.";
                            field
                                .HasConversion(
                                    convert: PricingRuleFormatting.DeserializeOptions,
                                    convertBack: PricingRuleFormatting.SerializeOptions
                                )
                                .UseEditor<PricingOptionsEditor>();
                        }
                    );
                    fields.Add(
                        model => model.Notes,
                        field =>
                        {
                            field.Title = "Change note";
                            field.Description =
                                "Required. Recorded on the new version; never prefilled from the previous version.";
                            field.UseTextareaEditor();
                        }
                    );
                });

                edit.Widgets(widgets =>
                    AddHistoryWidget(widgets, model => new(model.RuleId, model.Id))
                );
            });

            resource.AllowDelete(delete =>
            {
                delete.Title = "Delete pricing rule";
                delete.Message =
                    "This archives the current version and records a deleted tombstone version. History is preserved.";
                delete.ConfirmLabel = "Delete rule";

                delete.Events(events =>
                    events.OnDeleting = async (context, cancellationToken) =>
                    {
                        var userName =
                            context.Services.GetService<IHttpContextAccessor>()?.HttpContext?.User
                                ?.Identity?.Name
                            ?? "playground@voyager.test";
                        var current = context.Entity;
                        current.IsArchive = true;

                        context.Db.Add(
                            new PricingRule
                            {
                                Id = Guid.NewGuid(),
                                RuleId = current.RuleId,
                                Name = current.Name,
                                Carriers = current.Carriers,
                                Markets = current.Markets,
                                Active = current.Active,
                                Options = current.Options,
                                IsArchive = false,
                                IsDeleted = true,
                                UserName = userName,
                                DateChanged = DateTime.UtcNow,
                                Notes = "Deleted via admin panel",
                            }
                        );

                        await context.Db.SaveChangesAsync(cancellationToken);
                        context.Handled();
                    }
                );
            });
        });
    }

    private static void AddHistoryWidget<TRecord>(
        WidgetsBuilder<RecordWidgetContext<TRecord>> widgets,
        Func<TRecord, PricingRuleHistoryParameters> parameters
    ) =>
        widgets.Add<PricingRuleHistoryHandler>(
            "Version history",
            "_PricingRuleHistoryWidget",
            widget =>
            {
                widget.Placement = WidgetPlacement.Aside;
                widget.Parameters(context => parameters(context.Record));
            }
        );

    private static Expression<Func<PricingRule, bool>> BuildMultiWordNameSearch(string term)
    {
        var words = term.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0)
        {
            return _ => true;
        }

        var parameter = Expression.Parameter(typeof(PricingRule), "rule");
        var lowerName = Expression.Call(
            Expression.Property(parameter, nameof(PricingRule.Name)),
            StringToLowerMethod
        );

        Expression? body = null;
        foreach (var word in words)
        {
            var contains = Expression.Call(
                lowerName,
                StringContainsMethod,
                Expression.Constant(word.ToLowerInvariant())
            );
            body = body is null ? contains : Expression.AndAlso(body, contains);
        }

        return Expression.Lambda<Func<PricingRule, bool>>(body!, parameter);
    }
}
