# Non-EF Core resources for StellarAdmin.Mcp

Status: implemented (2026-12-27). All five stages are complete and verified.

## Goal and motivation

`StellarAdmin.Mcp` was split from `StellarAdmin.Mcp.EntityFrameworkCore` in [mcp-efcore-split.md](mcp-efcore-split.md) so non-EF Core applications can host an MCP server without pulling EF Core into their dependency graph. Right now, however, only `EfCoreResourceBuilder<TEntity>.EnableMcp(...)` exists. Applications using custom `IResourceDataSource<TResource>` / `IResourceCrudDataSource<TResource>` resources have no way to expose them over MCP.

This plan adds full Tier 1 MCP parity (reads, opt-in writes, and staged approvals) for non-EF Core `AddResource<T>` registrations directly in `StellarAdmin.Mcp`, adds transport-neutral structured filters to `ResourceListRequest`, promotes `IMcpResourceAdapter` to a clean public contract so `StellarAdmin.Mcp` no longer needs `InternalsVisibleTo` for `StellarAdmin.Mcp.EntityFrameworkCore`, and adds runnable samples, integration tests, consumer skill references, and website docs.

## Settled decisions (confirmed 2026-12-27)

1. **Capability scope:** Full Tier 1 parity for `ResourceBuilder<TResource>.EnableMcp(...)`. This covers discovery and reads (`list_resources`, `describe_resource`, `list_records`, `get_record`), opt-in writes (`create_record`, `update_record`, `delete_record`), and staged approvals (`RequireApproval`, `RequireApprovalWhen`, `RequireReason`, `ApprovalSummary`, `ApprovalExpiration`).
2. **Structured filtering on `ResourceListRequest`:** Add transport-neutral `Filters` (`IReadOnlyList<ResourceFilter>` + `ResourceFilterOperator`) to `ResourceListRequest` in `StellarAdmin` with already-converted CLR values. On non-EF Core resources, MCP fields default to `Filterable = false` and `Sortable = false` and opt in per field (with optional `AllowedOperators`).
3. **Single-record lookup (`get_record` and edit/delete baseline):** Call `FindAsync(key)` when the data source (or an explicit handler override) implements `IResourceViewHandler<TResource>` (which `IResourceEditHandler<TResource>` and `IResourceCrudDataSource<TResource>` both inherit). Otherwise fall back to `IResourceDataSource<TResource>.ListAsync(new ResourceListRequest { Keys = [key] })` matched by `KeySelector`.
4. **Write handlers and binding:** Bind MCP writes directly to `TResource` (`UI != MCP`). Support both data-source-backed handlers (`AllowCreate`, `AllowEdit`, `AllowDelete`) and dedicated `THandler` overrides (`AllowCreate<THandler>`, `AllowEdit<THandler>`, `AllowDelete<THandler>`).
5. **`update_record` patch and approval context:** Snapshot original field values before patching. Only call `FindAsync(key)` a second time when `RequireApprovalWhen` or `ApprovalSummary` requires a separate `Original` `TResource` instance.
6. **`IMcpResourceAdapter` visibility:** Promote `IMcpResourceAdapter` and its contract DTOs to `public` in `StellarAdmin.Mcp` and remove the `StellarAdmin.Mcp` → `StellarAdmin.Mcp.EntityFrameworkCore` `InternalsVisibleTo` grant.
7. **Samples, tests, and docs:** Wire `EnableMcp(...)` onto `Destination` (full CRUD, opt-in filters/sort, staged delete approval, excluding upload-only `Photo`) and `Customer` (read-only + filters/sort, demonstrating `UI != MCP` alongside its custom UI form models) in `sandbox/AdminPlayground/`, add EF-free integration tests in `tests/StellarAdmin.Mcp.IntegrationTests/`, and update `skills/stellar-admin/references/mcp.md`, `docs/plans/admin-mcp.md`, and `../website/content/docs/admin/mcp*.mdx`.

## Architecture and API design

### 1. Transport-neutral filters in `StellarAdmin`

Add to `src/StellarAdmin/Resources/`:

- `ResourceFilterOperator` enum: `Eq`, `Neq`, `Contains`, `StartsWith`, `EndsWith`, `Gt`, `Gte`, `Lt`, `Lte`, `In`, `IsNull`.
- `ResourceFilter` record: `string Field`, `ResourceFilterOperator Operator`, `object? Value` (typed CLR value for scalar comparisons, `IReadOnlyList<object?>` for `In`, `bool` for `IsNull`).
- `ResourceListRequest.Filters`: `public IReadOnlyList<ResourceFilter> Filters { get; init; } = [];`.

Data sources that ignore `Filters` continue to work unchanged, while data sources that support filtering can switch on `filter.Field` and `filter.Operator` using typed CLR values without depending on `System.Text.Json`.

### 2. Public `IMcpResourceAdapter` contract and `InternalsVisibleTo` removal

Promote the adapter seam in `src/StellarAdmin.Mcp/` so `StellarAdmin.Mcp.EntityFrameworkCore` (and any future adapter package) compiles against `StellarAdmin.Mcp`'s public API without `InternalsVisibleTo`:

- Promote `IMcpResourceAdapter` and the contract DTOs in `McpContracts.cs` (`McpToolOutcome<T>`, `McpError`, `McpValidationError`, `McpResourceSummary`, `McpCapabilities`, `McpResourceDescription`, `McpScopeDescription`, `McpSearchDescription`, `McpSortDescription`, `McpFieldDescription`, `McpWriteOperationDescription`, `McpDeleteOperationDescription`, `McpWriteFieldDescription`, `McpFieldConstraints`, `McpListRequest`, `McpFilterCriterion`, `McpSortRequest`, `McpListResult`, `McpRecordResult`, `McpMutationResult`, `McpStaleCheckResult`, `McpChangeRequestResult`).
- Audit and expose the remaining internal helpers used by `StellarAdmin.Mcp.EntityFrameworkCore`:
  - `StellarAdminMcpOptions` (expose read-only access or public options class so adapters can read `DefaultPageSize`, `MaxPageSize`, `ReadOnly`, `DefaultApprovalExpiration`).
  - `McpPropertyMetadata` (move to `src/Shared/` or expose internal-free helper surface as appropriate — avoid duplicating reflection/DataAnnotations logic).
  - `McpCreateApprovalContext<T>`, `McpEditApprovalContext<T>`, and `McpDeleteApprovalContext<T>` constructors (make public so external adapters can construct them).
  - `StellarAdminMcpBuilder.Services` (promote to `public` with `[EditorBrowsable(EditorBrowsableState.Never)]`, matching `ResourceBuilderBase.Services`).
- Remove `<InternalsVisibleTo Include="StellarAdmin.Mcp.EntityFrameworkCore" />` from `src/StellarAdmin.Mcp/StellarAdmin.Mcp.csproj`.
- Add XML documentation per `docs/conventions/xml-documentation.md` and update `PublicAPI.Unshipped.txt` in `StellarAdmin` and `StellarAdmin.Mcp`.

### 3. `ResourceBuilder<TResource>.EnableMcp(...)` in `StellarAdmin.Mcp`

Mirror `EfCoreResourceMcpBuilder<TEntity>` in `StellarAdmin.Mcp` for non-EF Core resources:

- `ResourceMcpBuilderExtensions.EnableMcp<TResource>(this ResourceBuilder<TResource> resource, Action<ResourceMcpBuilder<TResource>>? configure = null)` (registers `ResourceMcpAdapter<TResource>` as `IMcpResourceAdapter`).
- `ResourceMcpBuilder<TResource>`:
  - `Description`, `DefaultPageSize`, `MaxPageSize`, `DefaultSortBy(...)`, `RequireAuthorization(...)`.
  - `UseViewHandler<THandler>()` (optional single-record lookup override implementing `IResourceViewHandler<TResource>`).
  - `Fields(Action<ResourceMcpFieldsBuilder<TResource>>)` with `Add(...)`, `AddAll().Exclude(...)`, `Configure(...)`. Extend `McpFieldOptions` with `IReadOnlyList<ResourceFilterOperator>? AllowedOperators` (optional narrowing of valid operators when `Filterable = true`). Non-EF fields default to `Filterable = false` and `Sortable = false`.
  - `EnableScopes(Action<ResourceMcpScopesBuilder>)` (key, label, description — no LINQ predicate, passed through as `request.Scope`) and `DisableScopes()`.
  - `EnableSearch(Action<McpSearchOptions>?)` (passed through as `request.Search`) and `DisableSearch()`.
  - `AllowCreate(Action<ResourceMcpCreateBuilder<TResource>>)` and `AllowCreate<THandler>(Action<ResourceMcpCreateBuilder<TResource>>)`.
  - `AllowEdit(Action<ResourceMcpEditBuilder<TResource>>)` and `AllowEdit<THandler>(Action<ResourceMcpEditBuilder<TResource>>)`.
  - `AllowDelete(Action<ResourceMcpDeleteBuilder<TResource>>?)` and `AllowDelete<THandler>(Action<ResourceMcpDeleteBuilder<TResource>>?)`.
- `ResourceMcpAdapter<TResource> : IMcpResourceAdapter`:
  - Uses `ResourceRegistry` / `ResourceDescriptor` for slug, labels, `KeySelector`, `Title`, resource-level authorization, scopes, and search.
  - **List:** Validates scope, search, filters (checking `Filterable` and allowed operators, converting JSON values to typed CLR values for `ResourceListRequest.Filters`), sort (checking `Sortable`), and paging, then calls `IResourceDataSource<TResource>.ListAsync(request)` and projects configured fields to `JsonObject`.
  - **Get:** Resolves `IResourceViewHandler<TResource>` (explicit `UseViewHandler`, or data source implementing `IResourceViewHandler<TResource>`) and calls `FindAsync(key)`. Falls back to `ListAsync(new ResourceListRequest { Keys = [key] })` and matches by `KeySelector`.
  - **Create:** Instantiates `TResource`, binds allowlisted JSON fields (including nested owned/complex properties and enums), validates via `DataAnnotations` + `ResourceValidator` (`IResourceValidator<TResource>`), evaluates approval policy, and either stages `McpChangeRequest` or calls `IResourceCreateHandler<TResource>.CreateAsync(record)` (mapping `ResourceOperationResult` errors and `CreatedKey` / `ReplacementKey`).
  - **Update:** Resolves `IResourceEditHandler<TResource>` (explicit handler or data source), loads via `FindAsync(key)`, snapshots original field values, calls `FindAsync(key)` a second time only when `ApprovalPredicate` or `ApprovalSummary` is configured, applies patched allowlisted fields, validates via `DataAnnotations` + `ResourceValidator`, and either stages `McpChangeRequest` or calls `UpdateAsync(key, proposed)`.
  - **Delete:** Loads baseline record (via `FindAsync` or `Keys` fallback) for approval context/summary and `OriginalFieldSnapshot`, evaluates approval policy, and either stages `McpChangeRequest` or calls `IResourceDeleteHandler<TResource>.DeleteAsync(key)`.
  - **Approvals (`ApplyApprovedAsync` / `CheckStaleAsync`):** Compares current field snapshot against `OriginalFieldSnapshot` for stale detection and replays create/update/delete through the same binding, validation, and handler pipeline on approval.

## Stages

### Stage 1: Transport-neutral filters in `StellarAdmin` and public `IMcpResourceAdapter`

- Add `ResourceFilterOperator`, `ResourceFilter`, and `ResourceListRequest.Filters` in `src/StellarAdmin/Resources/` and update `src/StellarAdmin/PublicAPI.Unshipped.txt`.
- Add `AllowedOperators` to `McpFieldOptions` in `src/StellarAdmin.Mcp/`.
- Promote `IMcpResourceAdapter`, its contract DTOs, approval context constructors, options access, and `StellarAdminMcpBuilder.Services` to public (and share `McpPropertyMetadata` cleanly), remove `InternalsVisibleTo` for `StellarAdmin.Mcp.EntityFrameworkCore` from `StellarAdmin.Mcp.csproj`, and update `PublicAPI.Unshipped.txt`.
- Verify `StellarAdmin.Mcp.EntityFrameworkCore` builds cleanly with zero analyzer warnings and all existing EF Core MCP tests pass.

### Stage 2: Generic `ResourceBuilder<TResource>.EnableMcp(...)` and `ResourceMcpAdapter<TResource>`

- Implement `ResourceMcpBuilderExtensions`, `ResourceMcpBuilder<TResource>`, field/scope/write/approval builders, JSON write binder, and `ResourceMcpAdapter<TResource>` in `src/StellarAdmin.Mcp/`.
- Share JSON value parsing/coercion and field-projection helpers between `StellarAdmin.Mcp` and `StellarAdmin.Mcp.EntityFrameworkCore` where cleanly applicable.
- Update `src/StellarAdmin.Mcp/PublicAPI.Unshipped.txt`.

### Stage 3: EF-free integration tests in `tests/StellarAdmin.Mcp.IntegrationTests/`

- Add comprehensive integration tests using in-memory `IResourceDataSource<T>` and `IResourceCrudDataSource<T>` resources (zero EF Core references) covering:
  - `list_resources` and `describe_resource` (including `Filterable`/`Sortable` defaults, opt-in `AllowedOperators`, DataAnnotations constraints, scopes, and search).
  - `list_records` with scopes, search, structured filters, sorting, paging, and invalid filter/sort self-correcting errors.
  - `get_record` via `IResourceViewHandler<T>.FindAsync` and via `ListAsync(Keys)` fallback.
  - `create_record`, `update_record` (patch semantics), and `delete_record` via both `IResourceCrudDataSource<T>` and dedicated `THandler` overrides.
  - DataAnnotations + `IResourceValidator<T>` + handler `ResourceOperationResult` validation errors.
  - Three-tier authorization (`resource.RequireAuthorization`, `mcp.RequireAuthorization`, per-operation `RequireAuthorization`).
  - Staged approvals (`RequireApproval`, `RequireApprovalWhen`, `RequireReason`, `ApprovalSummary`, `Original` vs `Proposed`, stale detection, approve/decline/cancel).

### Stage 4: `AdminPlayground` samples

- Update `DestinationDataSource` to handle `ResourceListRequest.Filters` and `Sort` (and `Scope`/`Search` if helpful) and wire `EnableMcp(...)` on `sandbox/AdminPlayground/Resources/Destinations/DestinationResourceRegistration.cs` with full CRUD, opt-in filters/sort, staged delete approval, and `Photo` excluded.
- Update `CustomerDataSource` to handle `ResourceListRequest.Filters` and `Sort` and wire read-only `EnableMcp(...)` on `sandbox/AdminPlayground/Resources/Customers/CustomerResourceRegistration.cs` (demonstrating `UI != MCP` alongside its custom UI form models and `Keys` fallback).

### Stage 5: Consumer skills and website docs

- Update `skills/stellar-admin/references/mcp.md` and `docs/plans/admin-mcp.md` to document non-EF Core `AddResource<T>` MCP setup, `ResourceListRequest.Filters`, and handler resolution.
- Update `../website/content/docs/admin/mcp.mdx`, `mcp-resources.mdx`, and `mcp-approvals.mdx` to document standalone `StellarAdmin.Mcp` with custom `IResourceDataSource<T>` resources alongside `StellarAdmin.Mcp.EntityFrameworkCore`.

## Verification results (2026-12-27)

- `dotnet build StellarAdmin.slnx --configuration Release --no-restore`: succeeded (0 errors; 0 warnings in `StellarAdmin.Mcp` and `StellarAdmin.Mcp.EntityFrameworkCore`; RS0016/RS0017 clean).
- `dotnet test --project tests/StellarAdmin.Mcp.IntegrationTests --configuration Release --no-build`: 17/17 passed (EF-free core + custom resource tests, including dependency-hygiene check confirming `StellarAdmin.Mcp` has no EF Core references).
- `dotnet test --project tests/StellarAdmin.Mcp.EntityFrameworkCore.IntegrationTests --configuration Release --no-build`: 31/31 passed.
- `dotnet test --project tests/StellarAdmin.Tests --configuration Release --no-build`: 495/495 passed.
- `dotnet run --project tools/StellarAdmin.Cli --configuration Release --no-build -- skills check`: 72 references up to date.
- Website (`../website`): `pnpm lint`, `pnpm types:check`, and `pnpm build` all succeeded (0 errors, 0 lint warnings).
