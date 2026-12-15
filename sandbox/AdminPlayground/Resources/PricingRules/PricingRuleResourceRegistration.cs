using System.Linq.Expressions;
using System.Reflection;
using AdminPlayground.Data;
using StellarAdmin;
using StellarAdmin.EntityFrameworkCore;
using StellarAdmin.Mcp;
using StellarAdmin.Resources;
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

            resource.EnableMcp(mcp =>
            {
                mcp.Description = "Active and inactive travel pricing rules (archived and deleted versions are automatically excluded).";
                mcp.DefaultSortBy(rule => rule.Name);
                mcp.Fields(fields =>
                {
                    fields
                        .AddAll()
                        .Exclude(rule => rule.IsArchive)
                        .Exclude(rule => rule.IsDeleted);
                });
                mcp.EnableScopes(scopes =>
                {
                    scopes.Add(
                        "active",
                        "Active",
                        rule => rule.Active,
                        s => s.Description = "Currently enabled pricing rules."
                    );
                    scopes.Add(
                        "inactive",
                        "Inactive",
                        rule => !rule.Active,
                        s => s.Description = "Disabled pricing rules."
                    );
                });
                mcp.EnableSearch(
                    term => rule => rule.Name.Contains(term),
                    search => search.Description = "Matches pricing rule name."
                );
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

                index.AddCards(
                    "cards",
                    cards =>
                    {
                        cards.Title = "Cards";
                        cards.Icon = "layout-grid";
                        cards.DefaultSortByDescending(rule => rule.DateChanged);
                        cards.Card(card =>
                        {
                            card.Title(rule => rule.Name);
                            card.Description(rule =>
                                PricingRuleFormatting.FormatOptionsSummary(rule.Options)
                            );
                            card.Badge(rule => rule.Active ? "Active" : "Inactive");
                            card.Fields(fields =>
                            {
                                fields.Layout = ResourceCardFieldLayout.Grid;
                                fields
                                    .Add(rule => PricingRuleFormatting.ParseCodes(rule.Carriers))
                                    .UseDisplay<BadgeDisplay>()
                                    .Title = "Carriers";
                                fields
                                    .Add(rule => PricingRuleFormatting.ParseCodes(rule.Markets))
                                    .UseDisplay<BadgeDisplay>()
                                    .Title = "Markets";
                            });
                            card.ActionsPlacement = ResourceCardActionsPlacement.Footer;
                        });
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
                    events.OnCreating = (context, _) =>
                    {
                        var id = Guid.NewGuid();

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
                        context.Entity.UserName = GetUserName(context.Services);
                        context.Entity.DateChanged = DateTime.UtcNow;
                        context.Entity.Notes = context.Entity.Notes.Trim();

                        return Task.CompletedTask;
                    }
                );

                create.Fields(fields => ConfigureFormFields(fields, isEdit: false));
            });

            resource.AllowEdit(edit =>
            {
                edit.Events(events =>
                {
                    events.OnLoaded = (context, _) =>
                    {
                        context.Entity.Notes = string.Empty;

                        return Task.CompletedTask;
                    };

                    events.OnUpdating = (context, _) =>
                    {
                        var current = context.Entity;
                        var next = new PricingRule
                        {
                            Id = Guid.NewGuid(),
                            RuleId = current.RuleId,
                            Name = current.Name.Trim(),
                            Carriers = PricingRuleFormatting.NormalizeCodes(current.Carriers),
                            Markets = PricingRuleFormatting.NormalizeCodes(current.Markets),
                            Active = current.Active,
                            Options = current.Options,
                            IsArchive = false,
                            IsDeleted = false,
                            UserName = GetUserName(context.Services),
                            DateChanged = DateTime.UtcNow,
                            Notes = current.Notes.Trim(),
                        };

                        context.Entry.CurrentValues.SetValues(context.Entry.OriginalValues);
                        current.IsArchive = true;

                        context.Db.Add(next);
                        context.ReplaceWith(next);

                        return Task.CompletedTask;
                    };
                });

                edit.Fields(fields => ConfigureFormFields(fields, isEdit: true));

                edit.Widgets(widgets =>
                    AddHistoryWidget(widgets, rule => new(rule.RuleId, rule.Id))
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
                                UserName = GetUserName(context.Services),
                                DateChanged = DateTime.UtcNow,
                                Notes = "Deleted via admin panel",
                            }
                        );

                        await context.Db.SaveChangesAsync(cancellationToken);
                        context.Handled();
                    }
                );
            });

            resource.Actions(actions =>
            {
                actions.AddAction<ClearPricingRuleCacheHandler>(
                    "clear-cache",
                    action =>
                    {
                        action.Label = "Clear cache";
                        action.Icon = "refresh-cw";
                        action.Confirm(confirm =>
                        {
                            confirm.Title = "Clear pricing rules cache";
                            confirm.Message =
                                "Clears the cached pricing rules so the next lookup reloads from the database.";
                            confirm.ConfirmLabel = "Clear cache";
                        });
                    }
                );

                actions.AddRecordAction<DuplicatePricingRuleHandler>(
                    "duplicate",
                    action =>
                    {
                        action.Label = "Duplicate";
                        action.Icon = "copy";
                        action.Display = ResourceActionDisplay.Inline;
                    }
                );

                actions.AddRecordAction<DeactivatePricingRuleHandler>(
                    "deactivate",
                    action =>
                    {
                        action.Label = "Deactivate";
                        action.Icon = "pause";
                        action.VisibleWhen(rule => rule.Active);
                        action.Confirm(confirm =>
                        {
                            confirm.Title = "Deactivate pricing rule";
                            confirm.Message =
                                "Deactivating creates a new inactive version of this rule. History is preserved.";
                            confirm.ConfirmLabel = "Deactivate";
                        });
                    }
                );

                actions.AddRecordAction<ActivatePricingRuleHandler>(
                    "activate",
                    action =>
                    {
                        action.Label = "Activate";
                        action.Icon = "play";
                        action.VisibleWhen(rule => !rule.Active);
                        action.Confirm(confirm =>
                        {
                            confirm.Title = "Activate pricing rule";
                            confirm.Message =
                                "Activating creates a new active version of this rule. History is preserved.";
                            confirm.ConfirmLabel = "Activate";
                        });
                    }
                );

                actions.AddRecordAction<ArchivePricingRuleInput, ArchivePricingRuleHandler>(
                    "archive",
                    action =>
                    {
                        action.Label = "Archive";
                        action.Icon = "archive";
                        action.Destructive = true;
                        action.Display = ResourceActionDisplay.Overflow;
                        action.Form(form =>
                        {
                            form.Title = "Archive pricing rule";
                            form.Description =
                                "Archives the current version and records a deleted tombstone version. History is preserved.";
                            form.SubmitLabel = "Archive rule";
                            form.Fields(fields =>
                            {
                                fields.Add(
                                    input => input.Notes,
                                    field =>
                                    {
                                        field.Title = "Reason";
                                        field.Description =
                                            "Required. Recorded on the tombstone version in the audit trail.";
                                        field.UseTextareaEditor();
                                    }
                                );
                            });
                        });
                    }
                );
            });
        });
    }

    private static void ConfigureFormFields(
        ResourceFieldsBuilder<PricingRule> fields,
        bool isEdit
    )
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
                if (isEdit)
                {
                    field.Title = "Change note";
                    field.Description =
                        "Required. Recorded on the new version; never prefilled from the previous version.";
                }
                else
                {
                    field.Description = "Optional note for the initial version.";
                }

                field.UseTextareaEditor();
            }
        );
    }

    private static string GetUserName(IServiceProvider services) =>
        services.GetService<IHttpContextAccessor>()?.HttpContext?.User?.Identity?.Name
        ?? "playground@voyager.test";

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
