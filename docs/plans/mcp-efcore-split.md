# Split EF Core out of StellarAdmin.Mcp

Status: done (2026-12-23, follow-up updated 2026-12-27). Extracted the Entity Framework Core MCP resource integration from `StellarAdmin.Mcp` into `StellarAdmin.Mcp.EntityFrameworkCore` under namespace `StellarAdmin.Mcp.EntityFrameworkCore`, split integration tests, and updated release tooling, consumer skills, and website docs. The product-to-product `InternalsVisibleTo` audit removed 3 of the 6 grants (`45ad99a2`), leaving 3 intentionally kept for now.

## Goal and motivation

`StellarAdmin.Mcp` currently references `StellarAdmin.EntityFrameworkCore` directly because the initial Tier 1 POC (`a6aae35b`) built `EfCoreMcpResourceAdapter<TEntity>` inside `src/StellarAdmin.Mcp/`. All core MCP infrastructure (`StellarAdminMcpToolHandler`, `McpContracts`, `McpPropertyMetadata`, `Approvals/`, and `Areas/StellarAdmin/`) already has zero EF Core references and sits cleanly behind `IMcpResourceAdapter`.

Splitting out `StellarAdmin.Mcp.EntityFrameworkCore` before v1.0 delivers three concrete benefits:

- Non-EF Core applications can install `StellarAdmin.Mcp` (and future generic `ResourceBuilder<T>` MCP support) without pulling `Microsoft.EntityFrameworkCore` into their dependency graph.
- `StellarAdmin.Mcp.EntityFrameworkCore` becomes the clean home for both EF Core resource exposure (`EfCoreResourceBuilder<TEntity>.EnableMcp(...)`) and the upcoming EF Core approval store (`UseEfCoreApprovalStore<TContext>()` + `modelBuilder.UseStellarAdminMcp()`).
- The package dependency graph stays symmetrical and predictable across the product family: `StellarAdmin.UI` → `StellarAdmin` → `StellarAdmin.EntityFrameworkCore` / `StellarAdmin.Mcp` → `StellarAdmin.Mcp.EntityFrameworkCore`.

## Scope

In scope for this plan:

- Creating `src/StellarAdmin.Mcp.EntityFrameworkCore/StellarAdmin.Mcp.EntityFrameworkCore.csproj` and adding it to `StellarAdmin.slnx`.
- Moving the 11 EF Core MCP source files out of `src/StellarAdmin.Mcp/` into `src/StellarAdmin.Mcp.EntityFrameworkCore/`.
- Removing the `StellarAdmin.EntityFrameworkCore` project reference from `src/StellarAdmin.Mcp/StellarAdmin.Mcp.csproj`.
- Splitting `PublicAPI.Unshipped.txt` between the two packages and seeding `PublicAPI.Shipped.txt` for the new package.
- Updating `sandbox/AdminPlayground`, test projects, `.github/workflows/release.yml`, `build/smoke-test.sh`, `build/README.md`, consumer skills (`skills/stellar-admin/`), and website MCP docs.

Explicitly deferred to follow-up work (not mixed into this structural split):

- **EF Core approval store:** Built directly inside `StellarAdmin.Mcp.EntityFrameworkCore` once this split lands.
- **Generic `ResourceBuilder<TResource>.EnableMcp(...)` adapter:** Added to `StellarAdmin.Mcp` so non-EF Core `IResourceDataSource<T>` resources can opt into MCP directly.
- **Removing product-to-product `InternalsVisibleTo`:** Audited and eliminated as a dedicated follow-up across all product assemblies (see [Follow-up: eliminate product-to-product InternalsVisibleTo](#follow-up-eliminate-product-to-product-internalsvisibleto)).

## Decisions (confirmed 2026-12-23)

1. **Namespace for moved EF Core MCP types:** Switch to `StellarAdmin.Mcp.EntityFrameworkCore` to mirror `StellarAdmin.EntityFrameworkCore`.
2. **Integration test project layout:** Move the 7 EF-backed test files into `tests/StellarAdmin.Mcp.EntityFrameworkCore.IntegrationTests/` and keep `tests/StellarAdmin.Mcp.IntegrationTests/` EF-free for core `StellarAdmin.Mcp` tests (`AddMcp`, `MapStellarAdminMcp`, `InMemoryMcpApprovalStore`, Approvals UI, and dependency hygiene).
3. **Website docs:** Update the 4 website `mcp*.mdx` pages in the sibling `../website` repo as part of this split.

## Package dependency graph

```
StellarAdmin.UI
└── StellarAdmin
    ├── StellarAdmin.EntityFrameworkCore
    └── StellarAdmin.Mcp
        └── StellarAdmin.Mcp.EntityFrameworkCore (also references StellarAdmin.EntityFrameworkCore)
```

Consumers using EF Core install `StellarAdmin.Mcp.EntityFrameworkCore`, which transitively brings in `StellarAdmin.Mcp` and `StellarAdmin.EntityFrameworkCore`. Consumers using custom data sources install `StellarAdmin.Mcp` alone with no EF Core dependency.

## File inventory

### Stays in `src/StellarAdmin.Mcp/`

- `StellarAdmin.Mcp.csproj` (drops `ProjectReference` to `StellarAdmin.EntityFrameworkCore`)
- `AssemblyInfo.cs`
- `StellarAdminMcpBuilder.cs` (exposes `internal IServiceCollection Services` for `StellarAdmin.Mcp.EntityFrameworkCore` extensions)
- `StellarAdminMcpBuilderExtensions.cs`
- `StellarAdminMcpOptions.cs`
- `StellarAdminMcpToolHandler.cs`
- `McpContracts.cs`
- `McpFieldOptions.cs`, `McpWriteFieldOptions.cs`, `McpScopeOptions.cs`, `McpSearchOptions.cs`
- `McpPropertyMetadata.cs`
- `Approvals/` (`IMcpApprovalStore.cs`, `InMemoryMcpApprovalStore.cs`, `McpApprovalModels.cs`, `McpApprovalContexts.cs`)
- `Areas/StellarAdmin/` (`ApprovalsController.cs`, `ApprovalsViewModels.cs`, `Views/Approvals/*`)
- `PublicAPI.Shipped.txt`, `PublicAPI.Unshipped.txt` (trimmed to core MCP + approval APIs)

### Moves to `src/StellarAdmin.Mcp.EntityFrameworkCore/`

- `EfCoreResourceMcpBuilderExtensions.cs`
- `EfCoreResourceMcpBuilder.cs`
- `EfCoreResourceMcpOptions.cs`
- `EfCoreMcpFieldsBuilder.cs`
- `EfCoreMcpAllFieldsBuilder.cs`
- `EfCoreMcpWriteFieldsBuilder.cs`
- `EfCoreMcpScopesBuilder.cs`
- `EfCoreMcpMutationBuilders.cs`
- `EfCoreMcpFilterBuilder.cs`
- `EfCoreMcpWriteBinder.cs`
- `EfCoreMcpResourceAdapter.cs`
- New `StellarAdmin.Mcp.EntityFrameworkCore.csproj` (`Microsoft.NET.Sdk`, `net10.0`, `FrameworkReference Include="Microsoft.AspNetCore.App"`, `ProjectReference` to `StellarAdmin.Mcp` and `StellarAdmin.EntityFrameworkCore`)
- New `PublicAPI.Shipped.txt` and `PublicAPI.Unshipped.txt` (containing the moved `EfCore*` public API entries)

## Stages

### Stage 1: Create `StellarAdmin.Mcp.EntityFrameworkCore` and move files

- Create `src/StellarAdmin.Mcp.EntityFrameworkCore/StellarAdmin.Mcp.EntityFrameworkCore.csproj`, `PublicAPI.Shipped.txt`, and `PublicAPI.Unshipped.txt`, and register the project in `StellarAdmin.slnx`.
- Move the 11 `EfCore*` files from `src/StellarAdmin.Mcp/` into `src/StellarAdmin.Mcp.EntityFrameworkCore/` (applying the chosen namespace decision).
- Remove the `StellarAdmin.EntityFrameworkCore` `ProjectReference` from `src/StellarAdmin.Mcp/StellarAdmin.Mcp.csproj`.
- Expose `internal IServiceCollection Services => _services;` on `StellarAdminMcpBuilder` so extension packages can register services cleanly.
- Update `InternalsVisibleTo` entries for the split:
  - `src/StellarAdmin.Mcp/StellarAdmin.Mcp.csproj`: add `StellarAdmin.Mcp.EntityFrameworkCore`.
  - `src/StellarAdmin.EntityFrameworkCore/StellarAdmin.EntityFrameworkCore.csproj`: change `StellarAdmin.Mcp` to `StellarAdmin.Mcp.EntityFrameworkCore`.
  - `src/StellarAdmin/StellarAdmin.csproj`: add `StellarAdmin.Mcp.EntityFrameworkCore` alongside `StellarAdmin.Mcp`.
- Split `PublicAPI.Unshipped.txt` entries cleanly between the two packages so RS0016/RS0017 analyzers pass with zero warnings.

### Stage 2: Update playground and test projects

- Add a `ProjectReference` to `StellarAdmin.Mcp.EntityFrameworkCore` in `sandbox/AdminPlayground/AdminPlayground.csproj` (and update `using` directives if the namespace changed).
- Update `tests/StellarAdmin.Mcp.IntegrationTests/` (or split into `StellarAdmin.Mcp.IntegrationTests` + `StellarAdmin.Mcp.EntityFrameworkCore.IntegrationTests` per Decision 2).
- Add a dependency-hygiene check (test or build assertion) confirming `StellarAdmin.Mcp` does not reference `Microsoft.EntityFrameworkCore` or `StellarAdmin.EntityFrameworkCore`.

### Stage 3: Update release pipeline, smoke test, skills, and docs

- Update `.github/workflows/release.yml`, `build/smoke-test.sh`, and `build/README.md` to pack, smoke-test, and publish `StellarAdmin.Mcp.EntityFrameworkCore` in dependency order after `StellarAdmin.EntityFrameworkCore` and `StellarAdmin.Mcp`.
- Verify `build/smoke-test.sh` exercises both `StellarAdmin.Mcp` and `StellarAdmin.Mcp.EntityFrameworkCore` assembly loading.
- Update `skills/stellar-admin/SKILL.md` and `skills/stellar-admin/references/mcp.md` to document `StellarAdmin.Mcp.EntityFrameworkCore` alongside `StellarAdmin.Mcp`.
- Update `docs/plans/admin-mcp.md` to record the split.
- If included in scope (Decision 3), update the 4 website docs pages (`mcp.mdx`, `mcp-resources.mdx`, `mcp-approvals.mdx`, `mcp-authentication.mdx`) in the separate website repo.

## Verification performed (2026-12-23)

- `dotnet build StellarAdmin.slnx --configuration Release --no-restore` — 0 errors, 0 PublicAPI analyzer warnings.
- `dotnet test --solution StellarAdmin.slnx --no-build --configuration Release --minimum-expected-tests 1` (initial full run: 2,798/2,799 passed; 1 route prefix fix in `McpCoreServerTests`), followed by `dotnet test --project tests/StellarAdmin.Mcp.IntegrationTests --no-build --configuration Release --minimum-expected-tests 1` (4/4 passed) and `dotnet test --project tests/StellarAdmin.Mcp.EntityFrameworkCore.IntegrationTests --no-build --configuration Release --minimum-expected-tests 1` (31/31 passed).
- `dotnet pack` for all 5 packages (`StellarAdmin.UI`, `StellarAdmin`, `StellarAdmin.EntityFrameworkCore`, `StellarAdmin.Mcp`, `StellarAdmin.Mcp.EntityFrameworkCore`) and `.nuspec` inspection confirming `StellarAdmin.Mcp` depends only on `StellarAdmin` and `ModelContextProtocol.AspNetCore` with zero EF Core dependencies.
- `build/smoke-test.sh` against the locally packed 5 packages — passed (`SMOKE OK`).
- `dotnet run --project tools/StellarAdmin.Cli --no-build --no-launch-profile --configuration Release -- skills check` — 72 references up to date.
- `build/skill-validation` (`npm test`, `npm run check`, `npm run check:export`) — 18/18 tests passed, 4 consumer skills / 105 Markdown files validated.
- Website (`../website`): `pnpm lint`, `pnpm types:check`, and `pnpm build` — all passed.

## Follow-up: product-to-product `InternalsVisibleTo` audit (completed 2026-12-27)

An IL audit of all 6 product-to-product `InternalsVisibleTo` grants (excluding test-project grants) removed 3 grants in commit `45ad99a2` (verified with a Release build at 0 warnings/errors and 2,799/2,799 tests passing):

- **Removed `StellarAdmin.UI` → `StellarAdmin`:** Moved `DisplayNames`, `GridTiers`, and `ResponsiveGrid` into `src/Shared/` alongside `ComputedValue` (linked into both projects) and added an internal `FormSectionLayoutExtensions` in `StellarAdmin`. Also removed `StellarAdmin.UI` → `StellarAdmin.Tests` to avoid `CS0433` on `GridTiers`.
- **Removed `StellarAdmin` → `StellarAdmin.Mcp`:** Promoted `StellarAdminBuilder.AddController(Type, string)` to `public` with `[EditorBrowsable(EditorBrowsableState.Never)]` and moved `EnumMemberLabel` and `ResourcePropertyPath` into `src/Shared/`.
- **Removed `StellarAdmin` → `StellarAdmin.Mcp.EntityFrameworkCore`:** Added public `ResourceRegistry`, `ResourceDescriptor`, and `ResourceValidator` in `StellarAdmin.Resources`, promoted `ResourceReferences.FormatTitle(object)` to `public`, and promoted `ResourceBuilderBase<TResource, TBuilder>.Services` to `public` with `[EditorBrowsable(EditorBrowsableState.Never)]`. Switching `EfCoreMcpResourceAdapter` to `ResourceRegistry` also fixed panel-wide `admin.RequireAuthorization(...)` propagation to MCP.

Three tightly paired product-to-product grants remain intentionally kept for now:

- `StellarAdmin.Mcp` → `StellarAdmin.Mcp.EntityFrameworkCore` (deferred until generic `ResourceBuilder<TResource>.EnableMcp(...)` validates `IMcpResourceAdapter` before freezing its ~20 internal DTOs).
- `StellarAdmin` → `StellarAdmin.EntityFrameworkCore` (~57 internal builder, options, and loader hooks intentionally kept internal in [v1-readiness-review.md](v1-readiness-review.md) item 1.2).
- `StellarAdmin.EntityFrameworkCore` → `StellarAdmin.Mcp.EntityFrameworkCore` (tightly paired first-party EF Core siblings).
