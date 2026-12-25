#!/usr/bin/env bash
# Smoke-tests the packed StellarAdmin.UI, StellarAdmin, StellarAdmin.EntityFrameworkCore, StellarAdmin.Mcp, and StellarAdmin.Mcp.EntityFrameworkCore packages as a consumer:
# scaffolds a throwaway Razor Pages app, installs the packages from a folder feed, renders
# a page with tag helpers, and asserts the page and the RCL static web assets are served.
#
# Usage: build/smoke-test.sh <version> <artifacts-dir> [port]
#
# Runs both locally (against `dotnet pack -o <artifacts-dir>`) and in the release
# workflow. Requires the .NET SDK, curl and network access to nuget.org for the
# framework packages the scaffolded app pulls in.
set -euo pipefail

VERSION="${1:?usage: smoke-test.sh <version> <artifacts-dir> [port]}"
ARTIFACTS="$(cd "${2:?usage: smoke-test.sh <version> <artifacts-dir> [port]}" && pwd)"
PORT="${3:-5299}"
PACKAGES=(StellarAdmin.UI StellarAdmin StellarAdmin.EntityFrameworkCore StellarAdmin.Mcp StellarAdmin.Mcp.EntityFrameworkCore)

WORK="$(mktemp -d)"
APP="$WORK/SmokeApp"
# Resolve the SDK from the product pin even inside the throwaway consumer directory.
cp "$(dirname "${BASH_SOURCE[0]}")/../global.json" "$WORK/global.json"
# Never satisfy the tested version from a previous run in the global package cache.
export NUGET_PACKAGES="$WORK/packages"
SERVER_PID=""

cleanup() {
  if [[ -n "$SERVER_PID" ]] && kill -0 "$SERVER_PID" 2>/dev/null; then
    kill "$SERVER_PID" 2>/dev/null || true
    wait "$SERVER_PID" 2>/dev/null || true
  fi
  rm -rf "$WORK"
}
trap cleanup EXIT

fail() { echo "SMOKE FAIL: $*" >&2; exit 1; }
step() { echo; echo "==> $*"; }

for PACKAGE in "${PACKAGES[@]}"; do
  [[ -f "$ARTIFACTS/$PACKAGE.$VERSION.nupkg" ]] \
    || fail "$ARTIFACTS/$PACKAGE.$VERSION.nupkg not found"
done

if curl -s -o /dev/null --connect-timeout 1 "http://127.0.0.1:$PORT/"; then
  fail "port $PORT is already in use"
fi

step "Scaffolding consumer app in $APP"
dotnet new webapp --name SmokeApp --output "$APP" --no-restore

# Package sources: the folder feed for the packages under test, nuget.org for everything
# else. Isolated from the user's global NuGet.Config so only these two sources apply.
cat > "$APP/nuget.config" <<XML
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear />
    <add key="artifacts" value="$ARTIFACTS" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
  <packageSourceMapping>
    <packageSource key="artifacts"><package pattern="StellarAdmin" /><package pattern="StellarAdmin.*" /></packageSource>
    <packageSource key="nuget.org"><package pattern="*" /></packageSource>
  </packageSourceMapping>
</configuration>
XML

for PACKAGE in "${PACKAGES[@]}"; do
  step "Adding $PACKAGE $VERSION from the folder feed"
  dotnet add "$APP" package "$PACKAGE" --version "$VERSION" --no-restore
done

# Wire the packages up exactly as the readme's quick start describes.
cat > "$APP/Program.cs" <<'CS'
using StellarAdmin;
using StellarAdmin.Mcp;
using StellarAdmin.UI;
using StellarAdmin.UI.Icons;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorPages();
builder.Services.AddStellarAdmin(admin =>
{
    admin.ConfigureUI(ui => ui.ConfigureForms(forms => forms.SectionLayout = FormSectionLayout.Stacked));
    admin.AddMcp();
});

var app = builder.Build();
if (app.Services.GetRequiredService<Microsoft.Extensions.Options.IOptions<StellarAdminFormsOptions>>()
    .Value.SectionLayout != FormSectionLayout.Stacked)
    throw new InvalidOperationException("Form configuration was not applied.");
var icons = app.Services.GetRequiredService<Microsoft.Extensions.Options.IOptions<IconOptions>>().Value;
if (typeof(IconOptions).Assembly.GetName().Name != "StellarAdmin.UI"
    || !icons.TryGetIcon("check", out var checkIcon)
    || checkIcon!.Shapes.Count == 0)
    throw new InvalidOperationException("Icon definitions were not packaged correctly.");
if (typeof(StellarAdmin.EntityFrameworkCore.EfCoreResourceBuilder<>).Assembly.GetName().Name != "StellarAdmin.EntityFrameworkCore")
    throw new InvalidOperationException("StellarAdmin.EntityFrameworkCore assembly did not load.");
if (typeof(StellarAdminMcpBuilder).Assembly.GetName().Name != "StellarAdmin.Mcp")
    throw new InvalidOperationException("StellarAdmin.Mcp assembly did not load.");
if (typeof(StellarAdmin.Mcp.EntityFrameworkCore.EfCoreResourceMcpBuilder<>).Assembly.GetName().Name != "StellarAdmin.Mcp.EntityFrameworkCore")
    throw new InvalidOperationException("StellarAdmin.Mcp.EntityFrameworkCore assembly did not load.");
app.UseStaticFiles();
app.UseRouting();
app.MapRazorPages();
app.MapStellarAdminMcp();
app.Run();
CS

cat >> "$APP/Pages/_ViewImports.cshtml" <<'RAZOR'
@using StellarAdmin.UI
@addTagHelper *, StellarAdmin.UI
@addTagHelper *, StellarAdmin
RAZOR

cat > "$APP/Pages/Shared/_Layout.cshtml" <<'RAZOR'
<!DOCTYPE html>
<html lang="en">
<head>
    <meta charset="utf-8" />
    <title>Smoke</title>
    <link rel="stylesheet" href="/_content/StellarAdmin.UI/stellar-admin.css" />
    <link rel="stylesheet" href="/_content/StellarAdmin/stellar-admin-panel.css" />
</head>
<body>
    @RenderBody()
</body>
</html>
RAZOR

cat > "$APP/Pages/Index.cshtml" <<'RAZOR'
@page
@model IndexModel
<sa-alert id="smoke-alert">
    <sa-alert-title>Smoke test alert</sa-alert-title>
    <sa-alert-description>Rendered from the packed StellarAdmin.UI.</sa-alert-description>
</sa-alert>
<sa-button id="smoke-button">Smoke button</sa-button>
<sa-data-grid items='@(new[] { new { Name = "Smoke row" } })'>
    <sa-data-grid-column title="Name" field="Name" />
</sa-data-grid>
<sa-accordion id="smoke-accordion">
    <sa-accordion-item value="item-1">
        <sa-accordion-trigger>Smoke accordion</sa-accordion-trigger>
        <sa-accordion-panel>Smoke accordion content</sa-accordion-panel>
    </sa-accordion-item>
</sa-accordion>
RAZOR

step "Restoring and building"
dotnet restore "$APP"
dotnet build "$APP" --no-restore -c Release

# Confirm the restore really resolved each package under test at the requested version.
for PACKAGE in "${PACKAGES[@]}"; do
  grep -q "\"$PACKAGE/$VERSION\"" "$APP/obj/project.assets.json" \
    || fail "project.assets.json does not reference $PACKAGE/$VERSION"
done

step "Starting app on port $PORT"
ASPNETCORE_ENVIRONMENT=Development ASPNETCORE_URLS="http://127.0.0.1:$PORT" \
  dotnet run --project "$APP" --no-build --no-launch-profile -c Release \
    --urls "http://127.0.0.1:$PORT" >"$WORK/server.log" 2>&1 &
SERVER_PID=$!

for _ in $(seq 1 60); do
  if curl -fsS -o /dev/null "http://127.0.0.1:$PORT/" 2>/dev/null; then break; fi
  kill -0 "$SERVER_PID" 2>/dev/null || { cat "$WORK/server.log"; fail "app exited early"; }
  sleep 1
done
curl -fsS -o /dev/null "http://127.0.0.1:$PORT/" || { cat "$WORK/server.log"; fail "app did not start"; }

step "Asserting rendered page"
PAGE="$(curl -fsS "http://127.0.0.1:$PORT/")"
echo "$PAGE" | grep -q 'id="smoke-alert"' || fail "alert tag helper did not render"
echo "$PAGE" | grep -q 'role="alert"' || fail "alert markup missing role=\"alert\" (tag helper not applied?)"
echo "$PAGE" | grep -q '<sa-alert' && fail "raw <sa-alert> left in output (tag helpers not registered)"
echo "$PAGE" | grep -q 'id="smoke-button"' || fail "button tag helper did not render"
echo "$PAGE" | grep -q '<sa-button' && fail "raw <sa-button> left in output (tag helpers not registered)"

echo "$PAGE" | grep -q 'Smoke row' || fail "data grid did not render its row"
echo "$PAGE" | grep -q '<sa-data-grid' && fail "raw data grid tags left in output"

echo "$PAGE" | grep -q 'id="smoke-accordion"' || fail "accordion tag helper did not render"
echo "$PAGE" | grep -q '<sa-accordion' && fail "raw <sa-accordion> left in output"
ACCORDION_SCRIPT="$(echo "$PAGE" | grep -oE '<script[^>]*src="/_content/StellarAdmin\.UI/js/accordion\.js\?v=[^"]+"[^>]*>' | head -n 1 || true)"
[[ -n "$ACCORDION_SCRIPT" ]] || fail "accordion tag helper did not emit a versioned module script"
echo "$ACCORDION_SCRIPT" | grep -q 'type="module"' || fail "accordion script tag missing type=\"module\""
ACCORDION_SCRIPT_URL="$(echo "$ACCORDION_SCRIPT" | sed -E 's/.*src="([^"]+)".*/\1/')"

step "Asserting static web assets from the package"
assert_asset() {
  local path="$1" needle="$2"
  local file="$WORK/asset"
  curl -fsS -o "$file" "http://127.0.0.1:$PORT$path" || fail "$path not served"
  [[ -s "$file" ]] || fail "$path is empty"
  if ! grep -q -- "$needle" "$file"; then
    echo "--- response headers for $path:" >&2
    curl -sSI "http://127.0.0.1:$PORT$path" >&2 || true
    echo "--- first bytes:" >&2
    head -c 300 "$file" >&2; echo >&2
    fail "$path does not contain '$needle'"
  fi
  echo "ok $path ($(wc -c <"$file") bytes)"
}
assert_asset /_content/StellarAdmin.UI/stellar-admin.css "--sa-color-"
assert_asset /_content/StellarAdmin.UI/stellar-admin.theme-variables.json "--sa-accent"
assert_asset "$ACCORDION_SCRIPT_URL" "ui-accordion-trigger"
assert_asset /_content/StellarAdmin.UI/js/rich-text-editor.js "ui-sa-rich-text-editor"
assert_asset /_content/StellarAdmin/stellar-admin-panel.css "sa-resource-view"
assert_asset /_content/StellarAdmin/htmx.min.js "htmx"

echo
echo "SMOKE OK: all five packages at $VERSION restore; tag helpers, data grid, and MCP wire up with static assets"
