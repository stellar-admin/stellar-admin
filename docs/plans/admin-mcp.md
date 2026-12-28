# Admin MCP

Status: in progress (updated 2026-12-27). Tier 1 read/write MCP server (`StellarAdmin.Mcp`), generic non-EF Core `ResourceBuilder<T>.EnableMcp(...)` with transport-neutral `ResourceListRequest.Filters` and public `IMcpResourceAdapter` ([mcp-non-efcore-resources.md](mcp-non-efcore-resources.md)), EF Core integration (`StellarAdmin.Mcp.EntityFrameworkCore`), staged approvals, reusable `<sa-diff>` component, shared resource model slices, public `ResourceRegistry`/`ResourceDescriptor`/`ResourceValidator` extensibility seams, OAuth 2.1 verification, release packaging, website docs, and consumer skill references are implemented and verified for an initial 0.x release. EF Core approval storage, Tier 2 insights, Tier 3 domain actions, approvals hardening, and pair-aware diffs remain planned.

Position StellarAdmin not just as an ASP.NET Core Admin Panel, but also as an Admin MCP server built on the same resource registration. This document captures our codebase audit, industry research, and emerging developer experience (DX) design as we iterate toward an executable plan.

## Goal and positioning

The goal is **not** to mechanically turn every entity into five REST-shaped MCP tools (`list_products`, `create_product`, and so on). Research across admin panels, headless CMSs, and production SaaS MCP servers shows that per-entity CRUD generation fails quickly once an application grows past a handful of entities.

Instead, the goal is to give AI agents a **safe, constant-size, schema-aware operational interface** over the same business domain already modeled for human operators—paired with StellarAdmin's unique advantage of owning **both** the Admin Panel and the Admin MCP:

- **Zero-bloat exploration and querying** through a small, fixed set of risk-separated generic resource tools with explicit MCP field selection, shared or MCP-specific scopes and search, flat structured filters, sorting, and bounded pagination.
- **Strict separation between UI and MCP mutations** so enabling a human-facing UI form (`AllowCreate`, `AllowEdit`, `AllowDelete`) never silently hands an AI agent write or delete privileges.
- **Human-in-the-loop staged mutations** where sensitive MCP creates, updates, or deletes can be staged as pending change requests—complete with before/after diffs and the agent's stated reason—for human admins to review, approve, or decline inside the Admin Panel.
- **Token-efficient operational insights** by exposing existing typed home page and resource Widgets and custom summary Data Layouts so agents do not have to paginate raw records to answer aggregate questions.
- **Safe domain workflows** by promoting opted-in custom resource actions (`resource.Actions(...)`) as focused, strongly typed domain tools.
- **Defense-in-depth guardrails by default**, including per-user authorization, read-only default per resource, first-class read-only mode, explicit delete gating, strict field-level projection, and audit logging.

## What StellarAdmin already has

Inspecting `src/StellarAdmin/` and `src/StellarAdmin.EntityFrameworkCore/` shows that most of the hard domain, metadata, and execution primitives are already UI-agnostic:

- **Transport-agnostic CRUD, validation, and action contracts:** `IResourceDataSource<TResource>`, `IResourceCrudDataSource<TResource>`, `IResourceViewHandler<TModel>`, `IResourceCreateHandler<TModel>`, `IResourceEditHandler<TModel>`, `IResourceDeleteHandler<TResource>` (including `AllowDelete<THandler>()`), `IResourceValidator<TResource>` (DI-discovered or registered via `resource.UseValidator<T>()`), and custom resource actions (`IResourceActionHandler`, `IResourceActionHandler<TInput>`, `IRecordActionHandler<TResource>`, `IRecordActionHandler<TResource, TInput>`) already operate on clean models, `ResourceListRequest`, `ResourceListResult<TResource>`, `ResourceOperationResult`, and `ResourceActionResult` (with structured `ResourceValidationError` entries and created or replacement keys).
- **EF Core execution engine:** `EfCoreResourceDataSource<TEntity>` already implements listing with scopes, search predicates, resource-level `OnQuerying` events (`EfCoreResourceEvents<TEntity>` for base soft-delete, archive, or tenant filters across lists, reads, writes, and references), dynamic `Include(...)` inference from `LambdaExpression` fields, expression-based `OrderBy` / `OrderByDescending`, paging, create/edit/delete save events inside transactions (including `EfCoreSaveContext.ReplaceWith(TEntity)` for append-only versioned updates and `EfCoreDeleteEvents<TEntity>`), and `CopyFieldsAsync`. `StellarAdmin.EntityFrameworkCore` also already inspects EF Core's `IEntityType` metadata (primary keys, foreign keys, owned types, concurrency tokens, generated values, default values, and many-to-many navigations).
- **Declarative capability and schema metadata:** `ResourceOptions<TResource>` already records `SingularLabel`, `PluralLabel`, `KeySelector`, `KeyPropertyName`, `Title` (`UseTitle`), scopes, search, and lookup references (`ResourceReference`), which format human-readable record titles alongside IDs.
- **Authorization metadata:** Panel-level (`StellarAdminOptions.AuthorizationMetadata`) and resource-level (`ResourceAuthorizationOptions<TResource>.Metadata`) requirements already live as standard ASP.NET Core authorization metadata.
- **Typed read models beyond CRUD:** Widget handlers (`IWidgetHandler<TModel>` and `IWidgetHandler<TParameters, TModel>`) and custom index Data Layout handlers (such as `CategorySummaryHandler` and `ProductPriceCheckHandler` in `sandbox/AdminPlayground/Resources/Products/ProductResourceRegistration.cs`) already return typed models independent of their Razor partials.

## Architectural seams to address

Before any MCP transport plugs into StellarAdmin, five seams need clean support (note that treating UI and MCP mutations as separate worlds simplifies binding significantly compared to reusing MVC form wrappers):

1. **Expose a resource registry and descriptor (done in `45ad99a2`).** `ResourceRegistration` (`src/StellarAdmin/Resources/ResourceRegistration.cs`) remains `internal` for MVC controllers and sidebar items, while public `ResourceRegistry`, `ResourceDescriptor`, and `ResourceValidator` in `StellarAdmin.Resources` let `StellarAdmin.Mcp.EntityFrameworkCore` and other extensions enumerate registered resources, inspect metadata and authorization, and run validators without `InternalsVisibleTo` into `StellarAdmin`.
2. **Lift shared query definitions (`Scopes` and `Search`) and extend `ResourceListRequest` for structured filters.** Today `EnableScopes` and `EnableSearch` live on `resource.Index(...)`, and `Sortable()` lives on individual `index.AddTable(...)` columns. Moving shared `EnableScopes` and `EnableSearch` up to `resource.*` (while keeping `index` and `mcp` able to define surface-only overrides) and extending `ResourceListRequest` / `EfCoreResourceDataSource.Narrow` with flat structured filter predicates gives MCP full query power without coupling it to UI tables. Filter expression builders should parameterize values via closure-captured `ValueBox<T>` (matching `EfCoreResourceKey`) rather than `Expression.Constant` so ad-hoc agent queries do not pollute database query plan caches, and reuse `EfCoreOrdering` and `ExecuteInTransactionAsync`.
3. **Enforce explicit field-projected JSON serialization.** Entities must never be raw-serialized directly to JSON, both to avoid EF Core navigation cycles and to prevent leaking unconfigured or newly added properties (such as `PasswordHash` or `InternalCostPrice`). MCP reads should project strictly from the resource's explicitly configured MCP field list, rendering related navigations as shallow `{ key, title }` References.
4. **Build a clean, transport-neutral JSON binding and execution pipeline for MCP writes.** Because MCP mutations are configured separately from UI forms (`UI != MCP`), MCP writes do not need to emulate MVC's `TryUpdateModelAsync`, form sections, `DisplayField`, `IconEditor`, or UI-only wrapper models (like `PasswordConfirmation` or `IToastNotifier` hooks in UI events). Instead, MCP create/edit/delete needs its own lightweight JSON binder, patch semantics on update (modifying only supplied allowlisted fields), `DataAnnotations` and `IResourceValidator<TResource>` validation (reusing `ResourceValidatorRunner`), many-to-many relation binding, proper handling of DB-defaulted or `OnCreating`-populated required fields, support for replacement keys returned by `EfCoreSaveContext.ReplaceWith(TEntity)`, and a clean interception seam so mutations can either execute immediately or be routed to a staged approval queue.
5. **Handle UI-only services and action results safely when sharing handlers.** If an application intentionally shares a create/edit/delete handler, action handler, or save event between UI and MCP that resolves a UI service like `IToastNotifier`, providing a safe no-op or message-capturing implementation outside MVC requests prevents runtime crashes. For custom actions (`resource.Actions(...)`), MCP should translate `ResourceActionResult.Redirect` / `RedirectToIndex` into clean success responses and optionally support a structured `Data` payload on `ResourceActionResult.Success(message, data)` (ignored by the UI, serialized as JSON by MCP).

## Research findings

Five research passes investigated (1) authoritative MCP tool design guidance from Anthropic, Cloudflare, Block, Phil Schmid, Speakeasy, and the MCP specification, (2) admin panel, headless CMS, and .NET data platform MCP implementations, (3) production SaaS operational MCP servers, (4) real-world filtering, searching, sorting, pagination, and LLM JSON Schema constraints, and (5) server-side staged mutations and human-in-the-loop approval workflows.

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
| **Directus** (v11.12+ `/mcp`) | Unified generic tools (`items`, `collections`, `schema`, `flows`) + optional `?tool_mode=registry` (3 tools: `search`, `execute`, `schema`) | Admin UI (Settings -> AI -> MCP) or env vars | Inherits user/token RBAC + global `mcp_allow_deletes` kill-switch + draft workflow stages | `schema` (kept top-level even in registry mode) | `read-flows` / `trigger-flow` |
| **Microsoft Data API Builder (DAB)** (.NET / ASP.NET Core) | 7 fixed generic DML tools (`describe_entities`, `read_records`, `create_record`, `update_record`, `delete_record`, `aggregate_records`, `execute_entity`) + named custom tools | Global per-DML-tool toggles + per-entity `mcp.dml-tools` / `custom-tool` | Full RBAC and field permissions, no raw SQL, response caching | `describe_entities` (enriched by entity/column descriptions) | Stored procedures promoted to `snake_case` named MCP tools |
| **Payload CMS** (`@payloadcms/plugin-mcp`, v4) | Fixed generic tools (`findDocuments`, `createDocuments`, `updateDocument`, `deleteDocuments`, globals, optional auth) | Per-collection `enabled: { find, create, update, delete }`, `description`, `overrideResponse` | Dedicated `mcp-api-keys` collection with per-key CRUD matrix + native access/hooks | `getConfigInfo`, `getCollectionSchema`, `getGlobalSchema` | `defineTool`, `defineCollectionTool`, `defineGlobalTool`, `definePrompt` |
| **Strapi** (v5 native `/mcp`) | Per-collection generated (up to 8 tools per content type) | Disabled by default (`server.mcp.enabled: false`) | Admin API tokens only, tools filtered by token RBAC | Baked into per-tool JSON Schema `$defs` | Programmatic `strapi.ai.mcp` API |
| **Sanity** (`mcp.sanity.io`) | Fixed generic suite (~40 tools: `get_schema`, `query_documents`, `patch_documents`, releases, assets) | Managed remote endpoint | OAuth user login attributed in revision history + Draft vs. Published separation | `get_schema` + workspace rules | Content Releases, semantic search, asset tools |
| **Filament (Laravel)** — `filament-mcp` vs. `laravel-loop-filament` | Contrasting community approaches: per-resource generated from Form schemas vs. 4 fixed generic tools (`list`, `describe`, `get_data`, `execute_action`) | Config allowlist + closed-by-default gate, or `ReadWrite` mode toggle | Policies, tenancy (`canAccessTenant`), `$hidden` stripped, in-panel tool-call audit log | Form schema introspection or `describe_filament_resource` | Guardrailed resource actions / bulk actions |
| **Django Admin** (`django-admin-mcp`) | Generic `ModelAdmin`-backed CRUD + history + autocomplete + bulk actions | Opt-in `MCPAdminMixin` (`mcp_expose = True`, `mcp_exclude_fields`) | Inherits `has_*_permission`, routes writes through `ModelForm` and `save_model()` | Introspects `list_display`, `list_filter`, `search_fields`, form fields | Registered `ModelAdmin.actions` auto-exposed |
| **Forest Admin** (`@forestadmin/forest-mcp`) | Generic CRUD + auto-discovered Smart Actions and Workflows | Role/permission scoping behind customer firewall | Dedicated AI service accounts, RBAC, unified audit trail, native **Approval Queue** (`actionApproval`) | Auto-discovers collection and Smart Action schemas | Smart Actions (including signed out-of-band file upload references) and Workflows |
| **Supabase MCP** (`mcp.supabase.com/mcp`) | Fixed generic tools grouped by feature (`database`, `docs`, `functions`, `branching`, and so on) | URL query params (`?project_ref=...&read_only=true&features=...`) | OAuth / PAT, `read_only=true` enforced at Postgres role level, warns against raw SQL on prod | `list_tables` | Feature groups |

### Filtering, searching, sorting, and schema discovery

Production MCP servers use five distinct patterns for querying records, and real-world failure modes have pushed several platforms to simplify or layer their schemas:

| Filtering pattern | Real-world examples | Strengths | Documented LLM failure modes |
| --- | --- | --- | --- |
| **1. Named scopes / saved views + simple `search`** | Laravel Filament MCP (`describe_filament_resource` + named table filters), Django Admin MCP (`list_filter` + `search_fields`), Notion Hosted MCP (`notion-query-database-view`) | Near-zero hallucination. Compresses business rules (`low-stock`, `overdue`, `needs-review`) into discoverable identifiers and enforces tenant/RBAC scoping automatically. Notion specifically added saved-view querying because LLMs struggled to construct its verbose type-tagged filter JSON. | Not expressive enough on its own for ad-hoc field queries unless paired with structured filters. |
| **2. Flat predicate array / fixed-depth DNF** | HubSpot Remote MCP (`search_crm_objects` with 2-level `filterGroups` -> `filters: [{ propertyName, operator, value }]`, `sorts`, `properties`), NocoDB MCP (`conditions: [{ field, operator, value }]`) | Expressive on any field, strongly typed operator `enum`, zero recursion, closed JSON objects (`additionalProperties: false`), easy to validate and translate to EF Core LINQ expressions. | Needs upfront field discovery (`describe_resource`) so the model uses exact field names and types. |
| **3. Nested Mongo/Directus-style JSON AST** | Directus MCP (`filter: { status: { _eq: "published" } }`), Strapi 5 MCP (`filters` with `$eq`/`$containsi`), Payload CMS (`where`) | Supports arbitrary nested boolean logic without a string parser. | **Breaks portable strict tool schemas:** OpenAI and Anthropic strict mode reject open key-value maps (`additionalProperties: true`) and Anthropic rejects recursive `$ref`. Strapi 5 had to add forgiving input normalization (implicit equality shorthand and 4 accepted `sort` shapes) because LLMs varied formats. Payload hit repeated schema-conversion bugs (`#14930`, `#15399`, `#16214`, `#17125`, `#17844`). |
| **4. String query DSL** | Microsoft DAB (`read_records` OData `filter`, `select`, `orderby`, `first`/`after`), Jira (`searchJiraIssuesUsingJql`), Salesforce (`run_soql_query`), Sanity (`query_documents` GROQ), Airtable (`filterByFormula`) | Compact and zero JSON Schema complexity. | Highest syntax-hallucination rate (LLMs mix SQL `==`/`AND` into OData `eq`/`and`, drop `{}` braces in Airtable, or misformat date literals). DAB had to patch whitespace handling in `select`, `+` URL-decoding in `filter`, and string-vs-array `orderby` mismatches. Airtable added a separate `search_records` tool just to avoid formula syntax for keyword lookups. |
| **5. Flat typed params + semantic shortcuts** | Linear MCP (`list_issues` with flat `status`, `assigneeId: "me"`, `cycle: "current"`, `updatedAt: "-P7D"`, `query`), GitHub MCP (`list_issues` flat params vs. `search_issues` DSL, both supporting `fields` projection) | Highest accuracy across all model sizes and 100% strict-schema compliant. | Only works naturally on single-entity tools, not a generic multi-entity `list_records` tool. |

**Hidden portability constraint — LLM provider strict JSON Schema limits:**

- **OpenAI (`strict: true`) and Anthropic (`strict: true`) reject `oneOf` and reject `additionalProperties: true`** (requiring closed objects with `additionalProperties: false`).
- **Anthropic (`strict: true`) rejects recursive `$ref`**, and strict modes across providers often reject or strip validation keywords like `minimum`, `maximum`, and `pattern` (so server-side validation and clear descriptions remain mandatory).
- This directly favors a **flat predicate array** (`[{ "field": "price", "op": "gte", "value": 50 }]`, AND-ed, with an optional fixed 2-level group only if `OR` is ever needed) over Mongo/Directus-style nested maps or recursive ASTs.

**How an MCP server communicates valid scopes, filter fields, operators, and sorts to the agent (four-layer protocol pattern):**

1. **Two-step progressive discovery (`list_resources` -> `describe_resource`):** `list_resources` returns a compact catalog (slugs, labels, descriptions, allowed capabilities, scope IDs). `describe_resource(resource)` returns the full contract for that resource: `scopes` (ID, title, description, default), `search` (`enabled`, `hint` falling back to `Placeholder`), and `fields` (name, JSON type, nullability, description, reflected C# `enum` `values`, `referenceResource` slug for FKs/navigations, `filterable` + type-specific `operators`, `sortable`, plus write field schemas when writes are enabled).
2. **MCP `initialize` `instructions` + dynamic `resource` enum:** The server's `instructions` string tells clients to call `describe_resource` before querying or mutating a resource for the first time in a session. Meanwhile, `WithListToolsHandler` injects `"enum": [...]` on the `resource` argument containing only the resource slugs authorized for the current user, preventing slug hallucinations.
3. **Self-correcting validation errors (`isError: true`):** When a model skips `describe_resource` and guesses a scope, field, or operator, `list_records` returns an actionable `isError: true` message listing the exact valid scopes, filterable/sortable fields, or supported operators so the agent self-corrects in one turn.
4. **Optional MCP Resource mirror (`stellar://resources/{slug}/schema`):** The exact same descriptor can be exposed as an MCP Resource Template for clients that support pinning resources into context, while keeping `describe_resource` as a Tool because many MCP clients do not let models read MCP Resources autonomously.

### Production SaaS operational patterns and staged approvals

- **Separate read-only endpoints and strict risk modes:** Linear exposes `/mcp/readonly`. Salesforce pre-splits hosted catalogs into `sobject-reads` vs. `sobject-all` and separates `/sandbox/` endpoints. GitHub provides `--read-only` (which strictly overrides all other flags) and `--lockdown-mode` to mitigate indirect prompt injection from untrusted public authors. Zendesk keeps public replies and merges disabled by default and omits hard-delete tools entirely.
- **Polymorphic CRUD plus dedicated domain actions:** HubSpot uses polymorphic CRM tools (`discover_hubspot_schema`, `search_crm_objects`, `get_crm_objects`, `query_crm_data`, `manage_crm_objects`) rather than repeating CRUD across every object type. Across Stripe, Zendesk, Linear, and Salesforce, dedicated domain tools (`create_refund`, `finalize_invoice`, `send_money`) are strongly preferred whenever an action involves irreversible side effects, financial movement, external notifications, or state-machine invariants.
- **Server-side staged mutations and approval queues:** Relying solely on MCP client-side *"Allow tool call?"* popups is weak governance because users click *"Always allow"*, client prompts cannot display a before/after database diff, and client prompts cannot route approval to a different reviewer (four-eyes / manager sign-off or unattended agents). Real-world server-side precedents include:
  - **Forest Admin (`@forestadmin/forest-mcp`):** Native **Approval Workflows** (`actionApproval`) intercept sensitive MCP actions into a pending **Approval Queue** in Forest Admin where human operators inspect target records and proposed values, then Approve, Reject, or Comment.
  - **Stripe MCP (`mcp.stripe.com`):** Sensitive live-mode writes return a pending state with a **Human Confirmation review URL** pointing into the Stripe Dashboard where a human approves the action.
  - **Sanity & Directus:** Agents write into **Drafts / Review stages** rather than published records, requiring human editors to review and publish inside the Studio or Admin UI.
  - **HumanLayer:** Dedicated server-side middleware and approval queue intercepting MCP tool calls so approvals are auditable, fail-closed, and isolated from agent self-approval.
- **Human-readable identifiers and compact representations:** Linear accepts `ENG-123` and Notion accepts full URLs alongside UUIDs. GitHub (`fields`), Directus (`fields`), Payload (`select`), and HubSpot (`properties`) all support field projection plus hard server-side page-size caps (such as Strapi's default `25`, max `100`) to protect context windows.

### MCP protocol and client realities

- **Keep read, write, and delete as separate tools:** Block and GitHub both learned that MCP clients gate human approval prompts **by tool name** and `ToolAnnotations`. Collapsing creates, updates, and deletes into a single `manage_record` tool ruins client approval UX.
- **Always set `ToolAnnotations` accurately:** The MCP spec defaults unannotated tools to `readOnlyHint: false`, `destructiveHint: true`, and `openWorldHint: true`, which triggers severe confirmation fatigue on safe read tools. Annotations are UI/UX hints only, never security enforcement.
- **Do not rely solely on MCP `Resources` or `Elicitation`:** Many MCP clients do not let LLMs autonomously invoke `resources/read`, and `elicitation/create` still has uneven client adoption. Back essential schema discovery and reads with read-only **Tools**, and never depend exclusively on client elicitation for safety.
- **Keep binary files out of tool payloads:** Neither Strapi nor Forest Admin pushes raw binary blobs through MCP JSON payloads. Use out-of-band upload handles or URLs, or omit upload-only fields from MCP write schemas.
- **Official .NET SDK capabilities (`ModelContextProtocol.AspNetCore`):** Supports Streamable HTTP (`MapMcp()`), dynamic runtime tool creation via `McpServerTool.Create(...)`, server `instructions`, and per-user/per-request dynamic tool listing and dispatch via `WithListToolsHandler`, `WithCallToolHandler`, and `ConfigureSessionOptions`—letting the server prune unauthorized resources and disabled operations from `tools/list` per authenticated `ClaimsPrincipal`.

### Reference sources

- Anthropic Engineering: *Writing effective tools for agents* (`https://www.anthropic.com/engineering/writing-tools-for-agents`), *Code execution with MCP* (`https://www.anthropic.com/engineering/code-execution-with-mcp`), *Introducing advanced tool use* (`https://www.anthropic.com/engineering/advanced-tool-use`), *Structured outputs & strict tool use* (`https://platform.claude.com/docs/en/build-with-claude/structured-outputs`)
- OpenAI: *Structured Outputs supported schemas* (`https://platform.openai.com/docs/guides/structured-outputs`)
- Google Gemini: *Structured output & function calling JSON Schema* (`https://ai.google.dev/gemini-api/docs/structured-output`)
- Cloudflare: *Code Mode* (`https://blog.cloudflare.com/code-mode`)
- Block Engineering: *Block's Playbook for Designing MCP Servers* (`https://engineering.block.xyz/blog/blocks-playbook-for-designing-mcp-servers`)
- Phil Schmid: *MCP Best Practices* (`https://www.philschmid.de/mcp-best-practices`)
- Speakeasy: *MCP Tool Design & Agent Experience* (`https://www.speakeasy.com/mcp`)
- MCP Specification (Tools, Resources, Elicitation, JSON Schema 2020-12 / SEP-1613): `https://modelcontextprotocol.io/specification/latest/server/tools`
- Admin / CMS / .NET MCP implementations: Avo (`https://docs.avohq.io/4.0/mcp.html`), Directus (`https://directus.io/docs/guides/ai/mcp`, `https://directus.io/docs/guides/apis/filter-rules`, `https://github.com/directus/mcp`), Microsoft DAB (`https://learn.microsoft.com/en-us/azure/data-api-builder/mcp`, `https://github.com/Azure/data-api-builder`), Payload CMS (`https://payloadcms.com/docs/plugins/mcp`, `https://github.com/payloadcms/payload`), Strapi (`https://docs.strapi.io`), Sanity (`https://www.sanity.io/docs/compute-and-ai/mcp-server`), Forest Admin (`https://docs.forestadmin.com`), Filament MCP (`https://github.com/mattiasgeniar/filament-mcp`, `https://github.com/kirschbaum-development/laravel-loop-filament`), Django Admin MCP (`https://github.com/7tg/django-admin-mcp`), Airtable MCP (`https://github.com/domdomegg/airtable-mcp-server`), NocoDB (`https://nocodb.com`), HumanLayer (`https://humanlayer.com`), Official C# MCP SDK (`https://github.com/modelcontextprotocol/csharp-sdk`)
- SaaS MCP implementations: GitHub (`https://github.com/github/github-mcp-server`), Stripe (`https://docs.stripe.com/mcp`, `https://github.com/stripe/agent-toolkit`), Linear (`https://linear.app/docs/mcp`), Notion (`https://developers.notion.com/docs/mcp`, `https://github.com/makenotion/notion-mcp-server`), HubSpot (`https://developers.hubspot.com/docs/apps/developer-platform/build-apps/remote-mcp-server-tools`), Atlassian / Jira (`https://developer.atlassian.com/`), Salesforce (`https://developer.salesforce.com/`), Shopify (`https://shopify.dev/docs/apps/build/devmcp`), Supabase (`https://supabase.com/docs/guides/getting-started/mcp`)

## Emerging design direction

The sections below capture the working consensus from our design discussions so far. These are still open to iteration before we draft an implementation plan.

### 1. Strict surface boundaries: `resource` = shared, `index` = UI-only, `mcp` = MCP-only

Rather than having MCP implicitly fall back to UI index settings, each level of resource registration owns a clear, explicit boundary:

| Scope | Responsibility |
| --- | --- |
| **`resource.*` (shared domain)** | Data source (`AddEfCoreResource` / `UseDataSource`), identity (`UseKey`, `UseTitle`, `SingularLabel`, `PluralLabel`, `Description`), resource-level `Events` (`OnQuerying` base filters), shared `UseValidator<T>()`, shared `EnableScopes(...)`, shared `EnableSearch(...)`, base authorization, and shared `Actions(...)` (explicitly opted into MCP via `action.EnableMcp(...)`) |
| **`resource.Index(...)`, `AllowView`, `AllowCreate`, `AllowEdit`, `AllowDelete`, `SidebarItem` (UI-only)** | Sidebar navigation, HTML Data Layouts (`AddTable`, `AddCards`, `AddPartial`), narrow UI columns, Row Details, Widgets, UI forms/sections/Editors/toasts, and optional UI-only `EnableScopes` / `EnableSearch` overrides |
| **`resource.EnableMcp(...)` (MCP-only)** | Explicit MCP fields, MCP filtering and sorting rules, optional MCP-only `EnableScopes` / `EnableSearch` overrides, MCP-only authorization/descriptions, and explicitly opted-in MCP mutations (including approval policies) |

A natural consequence of keeping `index` strictly UI-only is that **MCP-only resources** (such as `AuditLog` or `WebhookDelivery`) work cleanly out of the box by omitting `Index` and `SidebarItem`.

### 2. Explicit MCP field exposure (`AddAll()` instead of silent auto-seeding)

UI index tables only show the 4–5 columns that fit on screen, whereas MCP agents typically need full record visibility. However, **silently auto-seeding all entity properties** on `EnableMcp()` creates a real leak hazard: adding a sensitive column (`PasswordHash`, `StripeSecretKey`, `InternalCostPrice`) in a future migration would silently expose it to every connected LLM.

Instead, MCP field exposure should be **explicit**—consistent with `Columns`, `View.Fields`, `Create.Fields`, and `Edit.Fields`—with a concise helper (such as `AddAll()` + `Exclude(...)`, exact fluent shape still to iterate on) when the developer intentionally wants all scalar and owned properties exposed:

```csharp
mcp.Fields(fields =>
{
    fields.AddAll().Exclude(p => p.InternalCostPrice);
    fields.Add(p => p.Category); // shallow { key, title } Reference
    fields.Configure(p => p.Details.Sku, f => f.Description = "Warehouse SKU, e.g. WDG-001.");
});
```

Developers who want a strict allowlist on sensitive entities (like `User`) simply omit `AddAll()` and call `fields.Add(...)` for each allowed field.

### 3. UI != MCP for mutations (two separate worlds)

UI `AllowCreate(...)`, `AllowEdit(...)`, and `AllowDelete()` must **not** dictate what is writable or deletable through MCP:

- **Different blast radius:** Humans act slowly behind browser confirmation dialogs, one record at a time. An AI agent can be prompt-injected by untrusted data returned from a prior read and issue dozens of mutating calls in seconds.
- **Different input shapes:** UI forms include presentation artifacts and human-only fields (such as `PasswordConfirmation` in `CustomerResourceRegistration`, sections, lookup editors, widgets, and `IToastNotifier` hooks in `ProductResourceRegistration`) that do not belong in an MCP schema.
- **Read-only by default:** Calling `resource.EnableMcp(...)` enables reads (`list_resources`, `describe_resource`, `list_records`, `get_record`) only. Any MCP create, edit, or delete must be explicitly opted into inside `EnableMcp(...)` with its own clean field allowlist or handler (or omitted altogether in favor of read-only MCP plus targeted domain actions).

### 4. Hybrid tiered MCP surface and layered querying

#### Tier 1: Fixed, risk-separated generic resource tools

A constant ~7–8 tools regardless of whether an app registers 3 or 80 resources:

- **Discovery (`readOnlyHint: true`, `idempotentHint: true`):** `list_resources` and `describe_resource` (returning scopes, search hint, fields with types/enums/`referenceResource`, per-field filter operators, sortable fields, and write schemas when enabled).
- **Read (`readOnlyHint: true`, `idempotentHint: true`):** `list_records` using the layered query shape (`resource`, optional `scope`, optional `search`, optional flat `filters: [{ field, op, value }]` AND-ed, optional `sort: { field, direction }`, optional `fields` projection, `page`, and server-capped `pageSize`) returning `records`, `totalCount`, and `hasMore`. `get_record` returns all configured MCP fields for a single record plus Record Title and Reference titles.
- **Write (`readOnlyHint: false`, `destructiveHint: false`):** `create_record` and `update_record` (patch semantics updating only supplied MCP-allowlisted fields). Omitted from `tools/list` when no resource visible to the user allows that MCP operation.
- **Destructive (`readOnlyHint: false`, `destructiveHint: true`):** `delete_record` (separate tool, omitted from `tools/list` when no resource visible to the user allows MCP deletion).

Example `list_records` call:

```json
{
  "resource": "products",
  "scope": "low-stock",
  "search": "widget",
  "filters": [
    { "field": "price", "op": "gte", "value": 50 },
    { "field": "categoryId", "op": "eq", "value": 3 }
  ],
  "sort": { "field": "price", "direction": "desc" },
  "fields": ["id", "name", "details.sku", "price", "stockQuantity"],
  "page": 1,
  "pageSize": 25
}
```

#### Tier 2: Operational insights from Widgets and custom summary Data Layouts

Expose opted-in `IWidgetHandler` Widgets (home page, index, and record Widgets such as `CatalogStatsHandler`, `TopCategoriesHandler`, and `ProductPriceSummaryHandler`) and custom summary Data Layouts (such as `CategorySummaryHandler` and `ProductPriceCheckHandler`) as read-only MCP capabilities—either via a generic `list_insights` / `get_insight` pair or promoted named read-only tools. This solves the aggregation gap without raw SQL exposure.

#### Tier 3: First-class domain actions

Custom resource and record actions (`resource.Actions(...)`) are now built into StellarAdmin with `IResourceActionHandler`, `IResourceActionHandler<TInput>`, `IRecordActionHandler<TResource>`, and `IRecordActionHandler<TResource, TInput>` (key-only), per-action `RequireAuthorization(...)`, `VisibleWhen(Func<TResource, bool>)`, modal form fields, and `ResourceActionResult`. Opting an action into MCP via `action.EnableMcp(...)` (never auto-exposed, consistent with `UI != MCP`) lets the same handler, `VisibleWhen` guard, and validation pipeline surface in MCP—either via `list_actions` / `run_action` or promoted as dedicated named, strongly typed MCP tools such as `refund_order` with bespoke descriptions, `destructiveHint` metadata, and optional approval policies. Adding an optional structured `Data` payload to `ResourceActionResult.Success(message, data)` lets shared handlers return rich JSON receipts to agents while the Admin Panel continues displaying the toast message.

### 5. Staged mutations and Admin Panel Approval Queue (HITL control plane)

Because StellarAdmin owns both the Admin Panel and the Admin MCP, it can turn MCP mutations into a first-class **human-in-the-loop (HITL) control plane**—a major differentiator over standalone MCP servers:

- For chosen resources, operations, or users/roles, `create_record`, `update_record`, `delete_record` (and future domain actions) do **not** apply immediately. Instead, StellarAdmin **stages** a pending change request and returns a non-blocking receipt to the agent immediately (avoiding MCP client timeouts):

```json
{
  "status": "pending_approval",
  "changeRequestId": "cr_01J...",
  "reviewUrl": "https://app.example.com/admin/approvals/cr_01J...",
  "summary": "Update Product #42 (Price: 50.00 -> 42.00)",
  "expiresAt": "2026-12-09T08:48:00Z"
}
```

- An admin opens the built-in **Approvals** inbox inside the Admin Panel (styled with StellarAdmin's own CSS and tokens, with no Tailwind dependency), inspects the target record, **before/after field diff**, requester/agent identity, and the agent's stated **reason**, and clicks **Approve** or **Decline** (with optional reviewer comment). Only on approval does StellarAdmin execute the underlying mutation.
- **Core engineering requirements for staged approvals:**
  - **Non-blocking receipt + status tool:** Never block an MCP tool call waiting for human input. Return `pending_approval` with a `reviewUrl` immediately, and optionally provide a read-only `get_change_request` tool so agents can check whether a proposal was approved or declined.
  - **Validate before staging (and again on apply):** Run side-effect-free validation — field allowlists, `DataAnnotations`, and `IResourceValidator<TResource>` (including DI-registered adapters like FluentValidation) — when staging so agents get immediate self-correcting `isError: true` feedback instead of flooding the inbox with invalid proposals, then re-validate at apply time. **Do not run `OnCreating`/`OnUpdating`/`OnDeleting` during staging dry-runs:** persistence events may write related rows, call `Handled()` (for example `UserManager`), or call `ReplaceWith(TEntity)` and must only execute inside a real save transaction; pure validation rules belong in `IResourceValidator<TResource>`. When an approved edit uses `EfCoreSaveContext.ReplaceWith(TEntity)` (append-only versioned entities), record the resulting `appliedRecordKey` on the approved change request.
  - **Approval diff presentation (parked for a later phase):** A dedicated diff component prototype lives at `sandbox/html/diff.html` (exploring Split, Unified, and Inline views across scalars with numeric deltas, badges, tags, collapsible word-level prose, line-level JSON/code, images with side-by-side/wipe/onion-skin compare, file attachments, and single-column Create/Delete modes). When built later, split it into two reusable layers so both **MCP Approvals** (proposed changes) and future **Audit / Change Tracing** (already-committed changes) share the same UI: (1) pure presentation tag helpers in `StellarAdmin.UI` (`<sa-diff>`, `<sa-diff-field>`, `<sa-diff-before>`, `<sa-diff-after>`, plus pair-aware `<sa-diff-text>`, `<sa-diff-code>`, `<sa-diff-tags>`, `<sa-diff-image>` and recursive nested `<sa-diff>` for dictionaries and object lists), and (2) a `RecordDiff` / `FieldDiffDisplay` resolution layer in `StellarAdmin` that reuses existing `FieldDisplay`s for scalars, automatically selects pair-aware diff renderers from CLR types and DataAnnotations (`IDictionary`, `IEnumerable<T>`, `[DataType(DataType.ImageUrl | MultilineText | Html)]`), degrades gracefully to plain text/JSON when historical audit fields no longer match live C# properties, and lets resources override specific fields via a lightweight resource-level `resource.Diffs(diffs => diffs.Configure(..., d => d.UseDiffDisplay<...>(...)))` (with optional MCP-level overrides if needed).
  - **Stale-data / concurrency conflict detection:** Capture original field values (or concurrency token) at stage time so the review UI can warn the admin if the underlying record changed while the proposal sat in the queue.
  - **Strict isolation from self-approval:** MCP tools can submit, inspect, or cancel pending requests, never approve them. Approval only runs through the authenticated Admin Panel (and can optionally enforce four-eyes separation from the requester).
  - **Pluggable storage (`IStagedChangeStore`):** Keep core storage-agnostic with an opt-in EF Core implementation so Host Applications that do not enable staging incur zero schema overhead.
  - **Clean phasing:** Designing v1 MCP writes around an execution pipeline with an interception seam allows staged approvals to layer on cleanly without reworking the core registration or tool contracts.

### Combined registration sketch

All examples follow [docs/conventions/options-builders.md](../conventions/options-builders.md) (verbs mark feature boundaries, nouns drill into structure, properties hold values):

```csharp
admin.AddEfCoreResource<Product>(resource =>
{
    // Shared domain: identity, description, scopes, and search
    resource.Description = "Storefront catalog products, inventory, and pricing.";
    resource.UseTitle(p => p.Name);
    resource.EnableScopes(scopes =>
    {
        scopes.Add("all", "All products");
        scopes.Add("low-stock", "Low stock", p => p.StockQuantity < 10);
        scopes.DefaultScope = "all";
    });
    resource.EnableSearch(
        term => p => p.Name.Contains(term) || p.Details.Sku.Contains(term),
        search => search.Placeholder = "Search by name or SKU..."
    );

    // UI world (narrow table, forms, editors, widgets, toasts)
    resource.SidebarItem(item => item.Group = "Commerce");
    resource.Index(index =>
    {
        index.AddTable("catalog", table =>
        {
            table.DefaultSortBy(p => p.Name);
            table.Columns(columns =>
            {
                columns.Add(p => p.Details.Sku, c => c.Sortable());
                columns.Add(p => p.Name, c => c.Sortable());
                columns.Add(p => p.Category);
                columns.Add(p => p.Price, c => c.Sortable());
            });
        });
    });
    resource.AllowCreate(create => ...);
    resource.AllowEdit<EditProductModel>(model => model.Product, edit => ...);
    resource.AllowDelete();

    // MCP world — read-only by default, completely explicit
    resource.EnableMcp(mcp =>
    {
        mcp.Fields(fields =>
        {
            fields.AddAll().Exclude(p => p.InternalCostPrice);
            fields.Add(p => p.Category);
            fields.Configure(p => p.LongDescription, f =>
            {
                f.Filterable = false;
                f.Sortable = false;
            });
        });

        // Optional MCP-only scopes/search overrides when UI and MCP diverge
        // mcp.EnableScopes(...) or mcp.EnableSearch(...)

        // Mutations are explicitly opted in for MCP, independent of UI AllowEdit/AllowDelete
        mcp.AllowEdit(edit =>
        {
            edit.RequireApproval = true; // or policy/predicate per user or change
            edit.RequireReason = true;
            edit.Fields(fields =>
            {
                fields.Add(p => p.Price);
                fields.Add(p => p.StockQuantity);
            });
        });

        mcp.AllowDelete(delete =>
        {
            delete.RequireApproval = true;
            delete.RequireReason = true;
        });
    });
});
```

## Companion design samples

Concrete C# configuration sketches and MCP protocol examples live in separate companion files under `docs/plans/admin-mcp/`:

- [Host setup, endpoints, security, and approvals](admin-mcp/host-setup-and-security.md): `Program.cs` setup, cookie Admin Panel vs. OAuth/Bearer MCP auth separation, dual `/readonly` and full endpoints, global kill-switches, audit sinks, and the Approvals inbox configuration.
- [Resource configurations: cascading rules and read scenarios](admin-mcp/resource-configs-cascading-and-reads.md): Cascading matrix (`resource.*` -> `index.*` / `mcp.*`) and six read scenarios covering shared scopes/search, divergent Admin Panel vs. MCP overrides, strict allowlists on sensitive entities, MCP-only resources, Admin Panel-only resources, and custom non-EF Core data sources.
- [Resource configurations: mutations, staged approvals, insights, and domain actions](admin-mcp/resource-configs-mutations-and-approvals.md): Six scenarios covering `UI != MCP` read-only protection, direct low-risk writes, always-staged mutations, conditional threshold/role-based approvals, custom MCP write models/handlers, Tier 2 Widget and Data Layout insights, and a Tier 3 promoted domain action (`refund_order`).
- [MCP tool catalog, annotations, and schemas](admin-mcp/mcp-tools-catalog.md): `initialize` payload, per-user dynamic tool pruning matrix, full `tools/list` JSON definitions with `ToolAnnotations` and schemas, and optional MCP Resource Templates.
- [MCP request and response samples](admin-mcp/mcp-transcripts-and-responses.md): Realistic `tools/call` requests and responses covering progressive discovery, layered `list_records`, `get_record`, self-correcting `isError: true` validation errors, direct writes, staged `pending_approval` receipts, `get_change_request` outcomes, insights, and `refund_order`.

## Implementation status (2026-12-17)

### Completed for initial 0.x release

- **Package & server (`src/StellarAdmin.Mcp` and `src/StellarAdmin.Mcp.EntityFrameworkCore`):** Separate core `StellarAdmin.Mcp` package (EF-free MCP server, tool dispatch, and staged approvals UI via `admin.AddMcp(...)` and `app.MapStellarAdminMcp("/admin/mcp")`) and `StellarAdmin.Mcp.EntityFrameworkCore` package (`resource.EnableMcp(...)` on `EfCoreResourceBuilder<TEntity>`), backed by `ModelContextProtocol.AspNetCore` over stateless Streamable HTTP.
- **Tier 1 Read-Only tools:** `list_resources`, `describe_resource`, `list_records`, and `get_record` with explicit field exposure (`Add`, `AddAll().Exclude(...)`, `Configure`), CLR-derived filter operators, sorting, bounded paging (`DefaultPageSize` / `MaxPageSize`), and self-correcting error messages.
- **Tier 1 Write tools:** Opt-in `AllowCreate`, `AllowEdit`, and `AllowDelete` (`create_record`, `update_record`, `delete_record`) with writable field allow-lists, JSON patch semantics, `DataAnnotations` + `IResourceValidator<T>` validation, server-wide `ReadOnly` kill switch, and three-tier authorization (resource UI auth + MCP resource auth + per-operation auth) with dynamic tool/resource pruning.
- **Shared resource model (Slices 1–3):** Lifted `EnableScopes` and `EnableSearch` to `resource.*` with index and MCP inheritance/overrides/disable; added entity-level lifecycle events (`OnCreating`, `OnCreated`, `OnUpdating`, `OnUpdated`, `OnDeleting`, `OnDeleted`) on `EfCoreResourceEvents<TEntity>` (skipped on approval staging dry-runs); aligned MCP schemas and formatted approval diffs with `DataAnnotations` (`[Display]`, `[DisplayFormat]`, `[Required]`, `[Range]`, `[StringLength]`, enum display names).
- **Staged approvals & Review UI:** `RequireApproval`, `RequireApprovalWhen(...)`, `RequireReason`, `ApprovalExpiration`, `ApprovalSummary`, typed approval contexts, `get_change_request`, `cancel_change_request`, `IMcpApprovalStore` / `InMemoryMcpApprovalStore`, stale-record detection, auth-agnostic MCP client attribution (`ResolveClient` -> `ClientInfo` -> `User-Agent`), and built-in Approvals Inbox and Review pages under `/admin/approvals`.
- **Reusable `<sa-diff>` component (`src/StellarAdmin.UI`):** Base v1 `<sa-diff>` / `<sa-diff-field>` / `<sa-diff-before>` / `<sa-diff-after>` with pure `before`/`after` DX, automatic `Unchanged` inference, split/unified/inline layouts, single-column create/delete modes, `ComponentPlayground` and `DocsSamples` demos, website docs (`content/docs/ui/components/diff.mdx`), consumer skill reference (`skills/stellar-admin-ui/references/components/diff.md`), and integration into `Approvals/Review.cshtml`.
- **Auth & local OAuth 2.1 testing:** `StellarAdmin.Mcp` stays auth-mechanism-agnostic (`MapStellarAdminMcp().RequireAuthorization(...)`); verified OAuth 2.1 Protected Resource Metadata (`AddAuthentication().AddMcp(...)`) + bearer auth alongside cookie UI in `McpOAuthAuthenticationTests`; added embedded OpenIddict OAuth 2.1 server with PKCE, DCR, and persistent SQLite DB/keys in `sandbox/AdminPlayground`.
- **Release, docs & consumer skills:** Added `StellarAdmin.Mcp` and `StellarAdmin.Mcp.EntityFrameworkCore` to `.github/workflows/release.yml`, `build/smoke-test.sh`, and `build/README.md`, wrote 4 website docs pages (`mcp.mdx`, `mcp-resources.mdx`, `mcp-approvals.mdx`, `mcp-authentication.mdx`) under `content/docs/admin/`, and added `skills/stellar-admin/references/mcp.md` linked from `skills/stellar-admin/SKILL.md`.

### Verification performed (2026-12-17)

- `npm run check --prefix src/StellarAdmin.UI/Client` — passed (`tsc -p .`).
- `dotnet build StellarAdmin.slnx --configuration Release --no-restore` — 0 errors.
- `dotnet test --solution StellarAdmin.slnx --no-build --configuration Release` + `StellarAdmin.ScenarioTesting.Tests` — **2,777 / 2,777 passed** across all 9 test projects (including 31 tests in `StellarAdmin.Mcp.IntegrationTests`, 1,093 in `StellarAdmin.UI.Tests`, and 23 in `StellarAdmin.ScenarioTesting.Tests`).
- `dotnet run --project tools/StellarAdmin.Cli --no-build --no-launch-profile --configuration Release -- skills check` — 72 references up to date.
- `build/skill-validation` (`npm test`, `npm run check`, `npm run check:export`) — 18/18 tests passed, 4 consumer skills / 105 Markdown files validated.
- `dotnet pack src/StellarAdmin.Mcp/StellarAdmin.Mcp.csproj --configuration Release` — 0 warnings, `.nupkg` and `.snupkg` produced.
- Website (`/home/jerriep/projects/stellar-admin/website`): `pnpm lint`, `pnpm types:check`, and `pnpm build` — all passed.

### Known 0.x limitations and hardening items

- **Persistent approval store:** Default `IMcpApprovalStore` is `InMemoryMcpApprovalStore` (lost on restart, single-instance only). Ship a built-in EF Core `IMcpApprovalStore` (or opt-in table/entity) so apps get durable approvals without implementing the store by hand.
- **Approvals reviewer authorization & four-eyes:** `ApprovalsController` currently inherits only the global admin panel `RequireAuthorization()`. Add per-resource reviewer authorization checks and a self-approval guard (`AllowSelfApproval = false` default).
- **Change-request caller scoping:** `get_change_request` and `cancel_change_request` currently check authorization on the target resource rather than verifying that the caller is the original requester (or an admin).
- **Stale-record enforcement on Approve:** The Review page warns when the record changed since staging, but **Approve & Apply** still applies the patch without requiring an explicit override or blocking.
- **Audit logging & lifecycle hooks:** Add `IMcpAuditSink` / `OnToolExecuted` and approval notification/webhook hooks (`OnChangeStaged`, `OnChangeApproved`, `OnChangeDeclined`).

### Remaining roadmap and open items

- **Tier 3 — Domain actions (`resource.Actions(...)` -> MCP):** Opt-in `action.EnableMcp(...)`, optional structured `Data` payload on `ResourceActionResult.Success(message, data)`, action metadata in `describe_resource`, MCP execution, and staged approval integration for mutating actions.
- **Tier 2 — Operational insights (Widgets & custom Data Layouts -> MCP):** `list_insights` / `run_insight` for opted-in `IWidgetHandler` widgets and summary layout handlers.
- **Pair-aware diffs & `FieldDiffDisplay` layer:** Dedicated diff tag helpers (`<sa-diff-text>`, `<sa-diff-code>`, `<sa-diff-tags>`, `<sa-diff-image>`, `<sa-diff-number>`) and resource-level display/diff resolution (prototyped in `sandbox/html/diff.html`).
- **Querying & binding enhancements:** `HasConversion` support on MCP read/write fields, optional `fields` projection narrowing on `list_records`, custom `IResourceDataSource<T>` structured filter opt-in, and optional MCP Resource Templates (`stellar://resources/{slug}/schema`) / Prompts.
- **Approval UX enhancements:** Edit-and-Approve workflow, grouped/batch change proposals, and optional per-resource tool mode for tiny apps if developer feedback asks for it.
