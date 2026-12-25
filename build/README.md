# Release workflow

Run the **Release** workflow in GitHub Actions, select the product branch or tag, and enter a package version using SemVer without a leading `v` or build metadata. Leave **publish** unchecked for a dry run. Release orchestration lives in [the workflow](../.github/workflows/release.yml); its build job runs the [verify action](../.github/actions/verify/action.yml), which Build and Test also runs, then packs that build.

Every run builds and validates StellarAdmin.UI, StellarAdmin, StellarAdmin.EntityFrameworkCore, StellarAdmin.Mcp, and StellarAdmin.Mcp.EntityFrameworkCore, discovers and runs all solution TUnit unit and integration test projects, runs consumer reference checks, tests a temporary consumer app, and uploads all ten package/symbol files. Source Link validation remains enabled. `build/smoke-test.sh` contains the consumer test.

## Test discovery

Both [Build and Test](../.github/workflows/ci.yml) and [Release](../.github/workflows/release.yml) run the [verify action](../.github/actions/verify/action.yml), which uses `dotnet test --solution StellarAdmin.slnx --no-build --configuration Release --minimum-expected-tests 1` after building. `global.json` selects Microsoft.Testing.Platform; new TUnit projects added to the solution participate automatically. The active suites cover StellarAdmin.UI, the admin panel configuration and HTTP scenarios, and EF Core SQLite HTTP scenarios. See [commands and validation](../docs/development.md#commands-and-validation) for each test project.

## Publishing

Check **publish** only for an authorized release. The publishing job downloads the verified build artifact and publishes **StellarAdmin.UI**, **StellarAdmin**, **StellarAdmin.EntityFrameworkCore**, **StellarAdmin.Mcp**, and **StellarAdmin.Mcp.EntityFrameworkCore**, including their symbols, in dependency order. The job creates one product tag at the built SHA and a GitHub release containing the ten published package/symbol files, then mirrors the verified consumer skills from that same SHA (with `metadata.internal` stripped and `metadata.version` set) to `stellar-admin/skills`. Stable releases advance `master` and tag `v<version>` in `stellar-admin/skills`; prereleases push only tag `v<version>` so `master` stays on the latest stable release. Writes and OIDC permissions are confined to this job.

Publishing runs are serialized with cancellation disabled. Version checks use SemVer precedence and inspect product tags plus NuGet versions for the published packages, so a release must be newer than StellarAdmin's earlier 0.30.0. A normal run must advance the version. A draft release reserves the version before the NuGet push, with a hidden marker binding the source SHA, workflow run ID, and immutable package artifact ID. The release becomes public only after package pushes and release-asset uploads succeed. Dry runs create no draft, tag, or NuGet publication.

## Recovering a failed publish

Use **Re-run failed jobs** on the original workflow run, while its 30-day artifact remains available. This reruns the publishing job against the original verified bytes; it does not rebuild packages. Already accepted packages and symbols are skipped separately, missing release assets are uploaded, and the release is finalized. [GitHub rerun documentation](https://docs.github.com/en/actions/how-tos/manage-workflow-runs/re-run-workflows-and-jobs)

Do not dispatch a fresh run or select **Re-run all jobs** to recover a partial publication. A different run, artifact, or tag SHA is rejected. Recovery also refuses an older version after a newer release exists. Keep the draft's hidden marker intact. If the artifact expired, stop and recover the original bytes through an explicit maintenance decision; do not rebuild an already published version. A failed pre-push run can also leave a reserved draft/tag; review that reservation before deciding to abandon it.

## Required configuration and cutover

The product repository needs:

- A `nuget-org` GitHub environment, with the intended protection rules.
- An environment secret `NUGET_USER` naming the NuGet.org user.
- An environment secret `SKILLS_REPO_TOKEN` containing a fine-grained PAT with `Contents: Read and write` access to `stellar-admin/skills` (which must exist and be initialized with a `master` branch).
- A NuGet trusted policy for GitHub owner `stellar-admin`, repository `stellar-admin`, workflow `release.yml`, and environment `nuget-org`. Its packages must include StellarAdmin.UI, StellarAdmin, StellarAdmin.EntityFrameworkCore, StellarAdmin.Mcp, and StellarAdmin.Mcp.EntityFrameworkCore (the current policy covers all packages). New packages require new package creation as well as new versions. [NuGet trusted publishing](https://learn.microsoft.com/en-us/nuget/nuget-org/trusted-publishing)
- Repository variable `RELEASE_PUBLISHING_ENABLED=true`, set only after configuring NuGet trust and disabling the workspace publisher.

The workspace workflow is replaced with a retirement notice and must be disabled in GitHub before enabling this gate. Retain old credentials/trust until confirming they have no remaining consumers; do not use the workspace for new releases. The separate website is not a release input.

The hosted dry run at [run 35185318228](https://github.com/stellar-admin/stellar-admin/actions/runs/35185318228) passed on product commit `26b039d`. Publishing and OIDC exchange require the next separately authorized release to verify. See the [consolidation record](../docs/plans/archive/workspace-retirement.md) for live configuration and cutover status.
