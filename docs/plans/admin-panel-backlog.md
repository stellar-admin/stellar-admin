# Admin panel backlog

Status: backlog (2026-10-14).

Admin panel features that comparable frameworks (Filament, Nova, Avo, ActiveAdmin, react-admin) offer and StellarAdmin does not. Recorded during the [admin panel skills](archive/admin-panel-skills.md) research so the consumer skill can name them as unsupported. None is scheduled; an item becomes a plan when it is picked up. Source: the API survey of 2026-10-14. Sidebar icons were removed from the table when they were implemented (2026-10-15, recorded in [sidebar-branding-user-menu](archive/sidebar-branding-user-menu.md)). The many-to-many follow-ups were removed when they were implemented (2026-10-20): a many-to-many field without a multi-select editor fails at startup, as does a column or display field showing a value with no text of its own (no `ToString()` override), or a collection of such values, with a built-in display other than `BadgeDisplay.UseText`. Unit tests in `ValueTextOptionsValidatorTests` cover the exemptions (badge text, custom displays, `[UIHint]`, `ToString()` overrides, scalar collections). Verified with the solution tests (1680, including new EF integration tests) and an AdminPlayground start. Delete handler registration (`AllowDelete<THandler>()`) was removed and save hooks were updated when EF Core query, delete and entity-replacement events were implemented (2026-12-11, recorded in [append-only-versioned-rules](append-only-versioned-rules.md)). Custom row and page actions were removed when resource and record actions were implemented (2026-12-13, recorded in [custom-resource-actions](archive/custom-resource-actions.md)).

| Feature | Current state |
| --- | --- |
| Bulk actions | No row selection or bulk operations on the index. Follow-up noted in [custom-resource-actions](archive/custom-resource-actions.md). |
| Index filters | Scopes (named tabs) only; no field filters such as select, date range or ternary. |
| Form tabs and wizards | Forms have sections and groups only. |
| Dashboard and widgets | The home page shows a setup checklist in Development and links to the resources elsewhere; there is no widget or stat API. |
| File uploads | No general file upload editor. Images have `ImageEditor` and `ImageDisplay` ([image-field](archive/image-field.md)). |
| Live read-only and disabled fields | `ReadOnly(predicate)` and `Disabled()` are decided as the form renders; a field can't become read-only or disabled as other fields change in the browser ([read-only-fields](archive/read-only-fields.md)). |
| Save hooks | EF Core resources have query, create, edit (including entity replacement) and delete events ([efcore-form-models](archive/efcore-form-models.md), [append-only-versioned-rules](append-only-versioned-rules.md)). Custom data sources have no callbacks beyond their handlers. |
| Search and scope predicates for custom data sources | Only EF Core builders accept predicates; other data sources interpret `ResourceListRequest.Search` and `Scope` themselves. |
| Display handlers in index columns | Throws; see [display-defaults](display-defaults.md). |
| View page display fields | The view fields builder has no `AddDetails`, unlike the form fields builder. |
| Localization | Labels are configured through `ConfigureResourceLabels` delegates, without `IStringLocalizer` integration. |
| Per-operation CRUD authorization | Requirements apply per panel, resource, link, widget and custom action; built-in CRUD operations (view, create, edit, delete) still share resource-level authorization. Also deferred in [dashboard-authorization](archive/dashboard-authorization.md). |
| Sidebar group order | Groups appear where their label is first registered; there is no group order setting. |
| Index content slot | `sa-index-page` has no slot between the page header and the grid, so an override adding a summary has to place it above the header. |
| Global search | The command palette searches navigation labels only, not records. |
