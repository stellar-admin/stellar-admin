# Admin MCP

Status: proposed (2026-12-08). Research and design exploration — not yet finalized for implementation.

Position StellarAdmin not just as an ASP.NET Core admin UI, but also as an Admin MCP server built on the same resource registration. This document captures our initial codebase audit, developer experience (DX) exploration, and industry research so we can iterate toward a concrete design.

## Goal and positioning

The goal is **not** to mechanically turn every entity into five REST-shaped MCP tools (`list_products`, `create_product`, and so on). Research across admin panels, headless CMSs, and production SaaS MCP servers shows that per-entity CRUD generation fails quickly once an application grows past a handful of entities.

Instead, the goal is to give AI agents a **safe, constant-size, schema-aware operational interface** over the same business domain already modeled for human operators:

- **Zero-bloat exploration and CRUD** through a small, fixed set of risk-separated generic resource tools that reuse StellarAdmin's scopes, search, sorting, paging, field projections, title references, validation, and save hooks.
- **Token-efficient operational insights** by exposing existing typed dashboard/resource widgets and custom summary data layouts so agents do not have to paginate raw rows to answer aggregate questions.
- **Safe domain workflows** by promoting custom resource actions (once designed for both UI and MCP) as focused, strongly typed domain tools.
- **Defense-in-depth guardrails by default**, including per-user authorization, first-class read-only mode, explicit delete gating, strict field-level projection, and audit logging.

## What StellarAdmin already has

Inspecting `src/StellarAdmin/` and `src/StellarAdmin.EntityFrameworkCore/` shows that most of the hard domain, metadata, and execution primitives are already UI-agnostic:

- **Transport-agnostic CRUD contracts:** `IResourceDataSource<TResource>`, `IResourceCrudDataSource<TResource>`, `IResourceViewHandler<TModel>`, `IResourceCreateHandler<TModel>`, `IResourceEditHandler<TModel>`, and `IResourceDeleteHandler<TResource>` already operate on clean models, `ResourceListRequest`, `ResourceListResult<TResource>`, and `ResourceOperationResult` (with structured `ResourceValidationError` entries and created keys).
- **EF Core execution engine:** `EfCoreResourceDataSource<TEntity>` implements listing with scopes, search predicates, dynamic `Include(...)` inference from `LambdaExpression` fields, sorting, paging, create/edit save events inside transactions, and `CopyFieldsAsync` (which only mutates configured edit fields).
- **Declarative capability and schema metadata:** `ResourceOptions<TResource>` already records `SingularLabel`, `PluralLabel`, `KeySelector`, `KeyPropertyName`, `Title` (`UseTitle`), explicit opt-ins (`Create`, `Edit`, `View`, `Delete` remain `null` unless allowed), `Index` scopes/search/sortable columns/paging/layouts, and exact field lists (`View.Fields`, `Create.Fields`, `Edit.Fields`).
- **Field-level rules and relations:** `FormFieldOptions` captures `PropertyPath`, `Title`, `Description`, `IsDisabled`, `IsReadOnly(model)`, `FieldBinder` (including `ManyToManyFieldBinder`), `InferredResource`, and lookup references (`ResourceReference`), which format human-readable record titles alongside IDs.
- **Authorization metadata:** Panel-level (`StellarAdminOptions.AuthorizationMetadata`) and resource-level (`ResourceAuthorizationOptions<TResource>.Metadata`) requirements already live as standard ASP.NET Core authorization metadata.
- **Typed read models beyond CRUD:** Widget handlers (`IWidgetHandler<TModel>` and `IWidgetHandler<TParameters, TModel>`) and custom index layout handlers (such as `CategorySummaryHandler` and `ProductPriceCheckHandler` in `sandbox/AdminPlayground/Resources/Products/ProductResourceRegistration.cs`) already return typed models independent of their Razor partials.

## Architectural seams to address

Before any MCP transport plugs into StellarAdmin, four seams currently coupled to MVC need clean extraction:

1. **Extract a transport-neutral resource execution and binding layer from `ResourceController<TResource>`.** Today `ResourceController.Binding.cs`, `ResourceController.Forms.cs`, `ResourceController.Index.cs`, and `ResourceController.Delete.cs` perform binding and validation via MVC's `TryUpdateModelAsync`, `IValueProvider`, and `ModelState`. MCP inputs arrive as JSON, so a shared layer must enforce the same rules without MVC: bind only configured, non-disabled, non-read-only, non-key fields, support wrapping form models (such as `EditProductModel`), run `DataAnnotations` validation scoped to configured fields, run `FieldBinder` implementations (such as `ManyToManyFieldBinder`), run `IconEditor` validation, and sanitize rich text via `IRichTextSanitizer`.
2. **Enforce field-projected serialization.** Entities must never be raw-serialized directly to JSON, both to avoid EF Core navigation cycles and to prevent leaking unconfigured properties (such as `PasswordHash` or `SecurityStamp`). Projecting list results from configured index columns and get results from `View.Fields` (plus `id`, `title`, and reference labels) prevents both issues automatically.
3. **Expose a resource registry and descriptor.** `ResourceRegistration` (`src/StellarAdmin/Resources/ResourceRegistration.cs`) is currently `internal` and focused on MVC controllers and sidebar items. Exposing a structured `IResourceRegistry` or `ResourceDescriptor` lets an MCP layer enumerate registered resources, inspect metadata, and execute typed operations without controller coupling.
4. **Decouple UI-only services invoked from user save hooks.** User event delegates such as `OnUpdated` can resolve UI services like `IToastNotifier` (for example in `sandbox/AdminPlayground/Resources/Products/ProductResourceRegistration.cs`). Outside an MVC request, `IToastNotifier` needs a safe no-op or ambient implementation (which could even capture notification text to include in the MCP tool response).

## Research findings: MCP tool design and real-world precedents

Three parallel research passes investigated (1) authoritative MCP tool design guidance from Anthropic, Cloudflare, Block, and the MCP specification, (2) admin panel, headless CMS, and .NET data platform MCP implementations, and (3) production SaaS operational MCP servers.

### Why 1:1 per-entity CRUD tools fail at scale

- **Tool count accuracy cliff and context tax:** Anthropic's engineering guides (*Writing effective tools for agents*, *Code execution with MCP*, *Introducing advanced tool use*) and Block's playbook (distilled from 60+ internal MCP servers) document two forms of context bloat: upfront tool-definition bloat and intermediate-result bloat. Below ~10–15 tools, selection accuracy stays high and schema overhead stays small. Past ~30 tools, parameter hallucination spikes and JSON schemas burn 20K–40K+ tokens before the user's prompt is even processed.
- **Concrete industry pivots away from per-entity CRUD:**
  - **Payload CMS (`@payloadcms/plugin-mcp`)** started in v3 with per-collection generated tools (`findPosts`, `findPages`) and deliberately migrated in v4 to **generic document tools** (`findDocuments`, `getCollectionSchema`, `createDocuments`, `updateDocument`, `deleteDocuments`) plus custom `defineTool`.
  - **Strapi (v5 native `/mcp`)** generates up to 8 tools per content type (`list_<slug>`, `get_<slug>`, `create_<slug>`, `update_<slug>`, `delete_<slug>`, `publish_<slug>`, `unpublish_<slug>`, `discard_draft`). Medium apps with 15–20 types immediately hit 100+ tools, spawning multiple community MCP servers specifically to replace per-type tools with 5–22 generic tools.
  - **Stripe (`mcp.stripe.com`)** deprecated its ~20+ static CRUD tools (`create_customer`, `list_customers`, `create_product`) in favor of **4 progressive API dispatchers** (`stripe_api_search`, `stripe_api_details`, `stripe_api_read`, `stripe_api_write`) paired with dedicated high-level analytics and money-movement tools (`stripe_analytics`, `get_balance_summary`, `send_money`).
  - **GitHub (`github/github-mcp-server`)** evolved from ~100 flat endpoints to domain `--toolsets`, consolidated tools (`issue_read`/`issue_write`), `--dynamic-toolsets` lazy loading, OAuth scope filtering, and `--read-only`.
  - **Cloudflare (`@cloudflare/codemode`)** collapsed 2,500+ endpoints (~1.17M tokens in definitions) into two sandboxed tools (`search` and `execute`), though sandboxed code execution is heavyweight for typical admin panels and weakens per-tool approval UX.

### Admin panel, headless CMS, and .NET precedents

| Platform | Tool shape | Opt-in and config | Auth, permissions, and safety | Schema discovery | Custom actions / tools |
| --- | --- | --- | --- | --- | --- |
| **Avo (Rails)** (`avo-mcp_server`) | 10 fixed generic tools: `list_resources`, `list_records`, `count_records`, `show_record`, `search_records`, `create_record`, `update_record`, `delete_record`, `list_actions`, `run_action` | Per-connection resource grants in Admin UI | OAuth 2.0 consent flow, Pundit policies, field visibility, audit log, rate limit (300/min) | `list_resources`, `list_actions` | Existing Avo Actions via `run_action` + `extra_tools` |
| **Directus** (v11.12+ `/mcp`) | Unified generic tools (`items`, `collections`, `schema`, `flows`) + optional `?tool_mode=registry` (3 tools: `search`, `execute`, `schema`) | Admin UI (Settings -> AI -> MCP) or env vars | Inherits user/token RBAC + global `mcp_allow_deletes` kill-switch | `schema` (kept top-level even in registry mode) | `read-flows` / `trigger-flow` |
| **Microsoft Data API Builder (DAB)** (.NET / ASP.NET Core) | 7 fixed generic DML tools (`describe_entities`, `read_records`, `create_record`, `update_record`, `delete_record`, `aggregate_records`, `execute_entity`) + named custom tools | Global per-DML-tool toggles + per-entity `mcp.dml-tools` / `custom-tool` | Full RBAC and field permissions, no raw SQL, response caching | `describe_entities` (enriched by entity/column descriptions) | Stored procedures promoted to `snake_case` named MCP tools |
| **Payload CMS** (`@payloadcms/plugin-mcp`, v4) | Fixed generic tools (`findDocuments`, `createDocuments`, `updateDocument`, `deleteDocuments`, globals, optional auth) | Per-collection `enabled: { find, create, update, delete }`, `description`, `overrideResponse` | Dedicated `mcp-api-keys` collection with per-key CRUD matrix + native access/hooks | `getConfigInfo`, `getCollectionSchema`, `getGlobalSchema` | `defineTool`, `defineCollectionTool`, `defineGlobalTool`, `definePrompt` |
| **Strapi** (v5 native `/mcp`) | Per-collection generated (up to 8 tools per content type) | Disabled by default (`server.mcp.enabled: false`) | Admin API tokens only, tools filtered by token RBAC | Baked into per-tool JSON Schema `$defs` | Programmatic `strapi.ai.mcp` API |
| **Sanity** (`mcp.sanity.io`) | Fixed generic suite (~40 tools: `get_schema`, `query_documents`, `patch_documents`, releases, assets) | Managed remote endpoint | OAuth user login attributed in revision history | `get_schema` + workspace rules | Content Releases, semantic search, asset tools |
| **Filament (Laravel)** — `filament-mcp` vs. `laravel-loop-filament` | Contrasting community approaches: per-resource generated from Form schemas vs. 4 fixed generic tools (`list`, `describe`, `get_data`, `execute_action`) | Config allowlist + closed-by-default gate, or `ReadWrite` mode toggle | Policies, tenancy (`canAccessTenant`), `$hidden` stripped, in-panel tool-call audit log | Form schema introspection or `describe_filament_resource` | Guardrailed resource actions / bulk actions |
| **Django Admin** (`django-admin-mcp`) | Generic `ModelAdmin`-backed CRUD + history + autocomplete + bulk actions | Opt-in `MCPAdminMixin` (`mcp_expose = True`, `mcp_exclude_fields`) | Inherits `has_*_permission`, routes writes through `ModelForm` and `save_model()` | Introspects `list_display`, `list_filter`, `search_fields`, form fields | Registered `ModelAdmin.actions` auto-exposed |
| **Forest Admin** (`@forestadmin/gateway`) | Generic CRUD + auto-discovered Smart Actions and Workflows | Role/permission scoping behind customer firewall | Dedicated AI service accounts, RBAC, unified audit trail | Auto-discovers collection and Smart Action schemas | Smart Actions (including signed out-of-band file upload references) and Workflows |
| **Supabase MCP** (`mcp.supabase.com/mcp`) | Fixed generic tools grouped by feature (`database`, `docs`, `functions`, `branching`, and so on) | URL query params (`?project_ref=...&read_only=true&features=...`) | OAuth / PAT, `read_only=true` enforced at Postgres role level, warns against raw SQL on prod | `list_tables` | Feature groups |

### Production SaaS operational MCP patterns

- **Separate read-only endpoints and strict risk modes:** Linear exposes `/mcp/readonly`. Salesforce pre-splits hosted catalogs into `sobject-reads` vs. `sobject-all` and separates `/sandbox/` endpoints. GitHub provides `--read-only` (which strictly overrides all other flags) and `--lockdown-mode` to mitigate indirect prompt injection from untrusted public authors. Zendesk keeps public replies and merges disabled by default and omits hard-delete tools entirely.
- **Polymorphic CRUD plus dedicated domain actions:** HubSpot uses polymorphic CRM tools (`discover_hubspot_schema`, `search_crm_objects`, `get_crm_objects`, `query_crm_data`, `manage_crm_objects`) rather than repeating CRUD across every object type. Across Stripe, Zendesk, Linear, and Salesforce, dedicated domain tools (`create_refund`, `finalize_invoice`, `send_money`) are strongly preferred whenever an action involves irreversible side effects, financial movement, external notifications, or state-machine invariants.
- **Step-up confirmation for high-risk mutations:** Stripe intercepts live money-moving writes and returns a 24-hour dashboard approval URL. Other production servers use `dry_run` previews or two-step signed confirmation tokens.
- **Human-readable identifiers and compact representations:** Linear accepts `ENG-123` and Notion accepts full URLs alongside UUIDs. Notion's Markdown v2 representation cuts response tokens 6–7x compared to raw block JSON and fails safely with warnings when a replacement would orphan child pages.

### MCP protocol and client realities

- **Keep read, write, and delete as separate tools:** Block and GitHub both learned that MCP clients gate human approval prompts **by tool name** and `ToolAnnotations`. Collapsing creates, updates, and deletes into a single `manage_record` tool ruins client approval UX.
- **Always set `ToolAnnotations` accurately:** The MCP spec defaults unannotated tools to `readOnlyHint: false`, `destructiveHint: true`, and `openWorldHint: true`, which triggers severe confirmation fatigue on safe read tools. Annotations are UI/UX hints only, never security enforcement.
- **Do not rely solely on MCP `Resources` or `Elicitation`:** Many MCP clients do not let LLMs autonomously invoke `resources/read`, and `elicitation/create` still has uneven client adoption. Back essential schema discovery and reads with read-only **Tools** (treating MCP Resources and Templates as an optional bonus), and never depend exclusively on client elicitation for safety.
- **Self-correcting `isError: true` responses:** Return recoverable validation, missing-field, or invalid-scope errors as `CallToolResult` with `isError: true` (not JSON-RPC crashes) using a three-part pattern: what failed, why it failed, and the exact valid values or discovery tool to call next. Never leak stack traces or SQL.
- **Keep binary files out of tool payloads:** Neither Strapi nor Forest Admin pushes raw binary blobs through MCP JSON payloads. Use out-of-band upload handles or URLs, or omit upload-only fields from MCP write schemas.
- **Official .NET SDK capabilities (`ModelContextProtocol.AspNetCore`):** Supports Streamable HTTP (`MapMcp()`), dynamic runtime tool creation via `McpServerTool.Create(...)`, and per-user/per-request dynamic tool listing and dispatch via `WithListToolsHandler`, `WithCallToolHandler`, and `ConfigureSessionOptions`—letting the server prune unauthorized resources and disabled operations from `tools/list` per authenticated `ClaimsPrincipal`.

### Reference sources

- Anthropic Engineering: *Writing effective tools for agents* (`https://www.anthropic.com/engineering/writing-tools-for-agents`), *Code execution with MCP* (`https://www.anthropic.com/engineering/code-execution-with-mcp`), *Introducing advanced tool use* (`https://www.anthropic.com/engineering/advanced-tool-use`)
- Cloudflare: *Code Mode* (`https://blog.cloudflare.com/code-mode`)
- Block Engineering: *Block's Playbook for Designing MCP Servers* (`https://engineering.block.xyz/blog/blocks-playbook-for-designing-mcp-servers`)
- Phil Schmid: *MCP Best Practices* (`https://www.philschmid.de/mcp-best-practices`)
- MCP Specification (Tools, Resources, Elicitation): `https://modelcontextprotocol.io/specification/latest/server/tools`
- Admin / CMS / .NET MCP implementations: Avo (`https://docs.avohq.io/4.0/mcp.html`), Directus (`https://directus.io/docs/guides/ai/mcp`), Microsoft DAB (`https://learn.microsoft.com/en-us/azure/data-api-builder/mcp`), Payload CMS (`https://payloadcms.com/docs/plugins/mcp`), Strapi (`https://docs.strapi.io`), Sanity (`https://www.sanity.io/docs/compute-and-ai/mcp-server`), Forest Admin (`https://docs.forestadmin.com`), Filament MCP (`https://github.com/mattiasgeniar/filament-mcp`, `https://github.com/kirschbaum-development/laravel-loop-filament`), Django Admin MCP (`https://github.com/7tg/django-admin-mcp`), Official C# MCP SDK (`https://github.com/modelcontextprotocol/csharp-sdk`)
- SaaS MCP implementations: GitHub (`https://github.com/github/github-mcp-server`), Stripe (`https://docs.stripe.com/mcp`), Linear (`https://linear.app/docs/mcp`), Notion (`https://developers.notion.com/docs/mcp`), HubSpot (`https://developers.hubspot.com/mcp`), Shopify (`https://shopify.dev/docs/apps/build/devmcp`), Supabase (`https://supabase.com/docs/guides/getting-started/mcp`)

## Proposed direction: hybrid tiered MCP surface

The research converges on a three-tier surface that maps naturally onto StellarAdmin:

### Tier 1: Fixed, risk-separated generic resource tools

A constant ~7–8 tools regardless of whether an app registers 3 or 80 resources:

- **Discovery (`readOnlyHint: true`, `idempotentHint: true`):** `list_resources` (returns slugs, labels, descriptions, allowed MCP operations, scopes, and available insights/actions) and `describe_resource` (returns exact view/create/edit field schemas, types, constraints, lookup references, sortable columns, and scope descriptions).
- **Read (`readOnlyHint: true`, `idempotentHint: true`):** `list_records` (accepts resource slug, `scope`, `search`, `sortBy`, `sortDirection`, `page`, `pageSize` and returns concise index-column projections plus `totalCount` and `hasMore`) and `get_record` (returns configured `View.Fields` plus record title and human-readable labels for referenced records).
- **Write (`readOnlyHint: false`, `destructiveHint: false`):** `create_record` (validates against configured `Create.Fields` and returns the created key) and `update_record` (patch semantics—loads the existing record and updates only supplied configured editable fields, running `FieldBinder`, validation, and EF save events).
- **Destructive (`readOnlyHint: false`, `destructiveHint: true`):** `delete_record` (separate tool, gated by an explicit delete opt-in or kill-switch, and omitted from `tools/list` when no resource allows MCP deletion).

### Tier 2: Operational insights from widgets and custom summary layouts

Expose opted-in `IWidgetHandler` widgets (home, index, and record widgets such as `CatalogStatsHandler`, `TopCategoriesHandler`, and `ProductPriceSummaryHandler`) and custom summary data layouts (such as `CategorySummaryHandler` and `ProductPriceCheckHandler`) as read-only MCP capabilities—either via a generic `get_insight` / `list_insights` pair or promoted named read-only tools. This solves the aggregation gap without raw SQL exposure.

### Tier 3: First-class domain actions

Custom row and page actions are already the top item in [admin-panel-backlog.md](admin-panel-backlog.md). Designing typed resource actions once for both UI and MCP lets an action render as a button + modal form in the admin panel and automatically surface in MCP (either via `list_actions` / `run_action` or promoted as dedicated named, strongly typed MCP tools such as `refund_order` with bespoke descriptions and `destructiveHint` metadata).

## Options to iterate on

These decisions remain open and should be settled before drafting an implementation plan.

### 1. Packaging and boundaries

- **Option A — Separate `StellarAdmin.Mcp` package (recommended starting point):** Mirrors `StellarAdmin.EntityFrameworkCore`. Extends `StellarAdminBuilder` (`admin.AddMcp(...)`) and `IEndpointRouteBuilder` (`app.MapStellarAdminMcp("/stellaradmin/mcp")`). Keeps `ModelContextProtocol.AspNetCore` out of UI-only apps and lets UI and MCP run with distinct authentication schemes (cookies for humans, OAuth/Bearer or API keys for agents).
- **Option B — Built directly into `StellarAdmin`:** One package and optional mapping inside `MapStellarAdmin()`, at the cost of pulling MCP SDK dependencies into every UI-only consumer.
- **Option C — Split headless `StellarAdmin.Core` underneath UI and MCP:** Enables pure headless Admin MCP apps with zero Razor/MVC/HTMX dependencies. High refactor cost upfront, though Option A can evolve into Option C later without breaking consumer registration syntax.

### 2. Developer registration DX

All options follow [docs/conventions/options-builders.md](../conventions/options-builders.md) (verbs mark feature boundaries, nouns drill into structure, properties hold values). MCP can only narrow what `AllowView`, `AllowCreate`, `AllowEdit`, and `AllowDelete` enable, never bypass a disabled operation.

- **Option 1 — Explicit opt-in per resource (`resource.EnableMcp(...)`):** Nothing is exposed to MCP unless the resource calls `EnableMcp`. Safest and easiest to audit per resource file, with slight repetition across large panels.

```csharp
admin.AddEfCoreResource<Product>(resource =>
{
    // Existing Index, AllowView, AllowCreate, AllowEdit, AllowDelete...

    resource.EnableMcp(mcp =>
    {
        mcp.Description = "Store catalog products with SKU, category, tags, and unit price.";
        mcp.AllowCreate();
        mcp.AllowEdit();
        // AllowDelete() omitted -> humans can delete in UI, agents cannot via MCP
    });
});
```

- **Option 2 — Panel-wide default + per-resource tuning (`resource.Mcp(...)` / `DisableMcp()`):** `admin.AddMcp(mcp => mcp.DefaultAccess = McpResourceAccess.ReadOnly)` makes every registered resource immediately queryable (read-only), while writes require opt-in and sensitive resources call `resource.DisableMcp()`. Best zero-config first experience, with the risk of forgetting `DisableMcp()` on a newly added sensitive resource.
- **Option 3 — Shared metadata + inline operation toggles:** Put `Description` directly on `resource`, scopes, and fields, and toggle MCP exposure inline on `AllowCreate` / `AllowEdit` / `AllowDelete`. Feels unified but scatters MCP auditability across a long resource file and lacks a natural home for MCP-only settings (such as choosing which index layout backs `list_records`).

### 3. Safety, auth, and observability defaults

- **Read-only mode:** Should `StellarAdmin.Mcp` support a first-class read-only endpoint or option (like Linear's `/mcp/readonly` or Directus's global delete kill-switch) that guarantees no mutating tools are advertised or executable regardless of per-resource config?
- **Default delete posture:** Should deletes be disallowed in MCP by default even when `AllowDelete()` is enabled for the UI, requiring an explicit MCP delete opt-in?
- **Authentication:** How should `MapStellarAdminMcp(...)` interact with `admin.RequireAuthorization(...)` when the host's admin UI uses Identity cookies while MCP clients use OAuth 2.1 / JWT Bearer / scoped API keys?
- **Audit and lifecycle hooks:** Should v1 include an `IMcpAuditSink` / `OnToolExecuted` hook (recording caller identity, tool, resource, record ID, duration, and outcome) so host apps can log agent activity immediately?
- **Per-resource vs. generic tool mode:** Should we commit strictly to the fixed generic toolset (plus named domain actions), or also allow an opt-in per-resource tool mode for tiny 2–5 resource apps?

### 4. Roadmap synergies and sequencing

- **Resource and scope descriptions:** Adding optional `Description` properties on resources and scopes (matching `FormFieldOptions.Description`) benefits both UI hints and `describe_resource` output.
- **Structured index filters** and **custom resource actions** (both on [admin-panel-backlog.md](admin-panel-backlog.md)): Designing these with MCP in mind ensures filters map cleanly to `list_records` and actions map cleanly to dedicated domain MCP tools.
- **Multiple index layouts:** Decide how `list_records` chooses its default projection when a resource configures multiple layouts (natural default: the first record table layout, with an optional override in MCP configuration).
- **MCP Resources and Prompts:** Decide whether to emit read-only MCP Resources/Templates (`stellar://resources`, `stellar://resources/{slug}/schema`, `stellar://records/{slug}/{id}`) alongside the read-only tools in v1 or defer them to a later phase.
