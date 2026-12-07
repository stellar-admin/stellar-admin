# Troubleshooting the admin panel installation

Match the symptom from a real request (not just a successful build) to its cause.

| Symptom | Cause |
| --- | --- |
| 404 at `/stellaradmin` | `app.MapStellarAdmin()` missing, or a different path was passed to it. |
| Unstyled page | Static assets not mapped (`MapStaticAssets` or `UseStaticFiles`). |
| Literal `<sa-index-page>` or other `sa-` tags | An app view under `Areas/StellarAdmin/Views/` has no `_ViewImports.cshtml` registering the tag helpers. |
| Every page is a 500 | An exception, not a configuration problem (those never fail requests). Read the exception in the log. |
| Anonymous users see the panel | No `RequireAuthorization`, or authentication and authorization middleware missing. |
| Foreign key shows a number box | Register the related type as a resource so an EF Core entity form gives the field a lookup select. A form model's field needs an editor with `UseResource<T>()`, and a related type that isn't a resource needs `UseItems` or a lookup source. |
| `/stellaradmin/{slug}` returns 404 (a rendered diagnostic page in Development with the problem, fix and source file and line, or a plain 404 outside Development), and the log says no registered DbContext maps the entity or more than one does | Register the context that maps it with `AddDbContext`, or pick one with `resource.UseDbContext<TContext>()`. |
| `/stellaradmin/{slug}` returns 404 for one resource, with a configuration problem in the log | The resource's configuration is invalid, so it is unavailable. In Development, requesting its URL returns HTTP 404 with a rendered diagnostic page showing the problem, fix and source file and line directly in the browser (plain 404 outside Development). |
| `/stellaradmin/{slug}` 404 for one resource, with no problem logged | The slug differs from the guess: it is the kebab-case plural of the type name (`OrderItem` → `order-items`) unless one was passed to `AddEfCoreResource` or `AddResource`. |
| Signed-in users without access land on a 404 | Cookie authentication redirects them to `/Account/AccessDenied`. Add that page or set `AccessDeniedPath`. |
| A sidebar or user menu link shows red with "No page …" or "No action …" (Development), or is missing in production with a warning in the log | The `Page` or `Action` target doesn't exist: check the page name, the controller and action, and the area (targets resolve outside any area unless one is given). See the `stellar-admin` skill's sidebar guidance. |
| Create or Edit button missing | `AllowCreate` or `AllowEdit` not called for that resource. |
| Date fields show 0001-01-01 on create | Set defaults in `create.UseFactory(() => new Booking { ... })`. |

## Reading configuration problems

Open the app's console log and look in the `StellarAdmin.Configuration` category. Each problem names the resource, what the panel did about it (for example a view page without fields is hidden, or a default sort on a column that isn't sortable is dropped), and the line that configured it. In Development, the panel also lists problems in a pill on every admin page and shows a diagnostic page directly in the browser for unavailable resources. Fix the configuration and restart the app. For full diagnostics options, see the `stellar-admin` skill's configuration-problems guidance.

## Checking without a browser

```bash
curl -s -o /dev/null -w '%{http_code}\n' http://localhost:5000/stellaradmin/bookings
curl -s http://localhost:5000/stellaradmin/bookings | grep -c '<sa-'   # should print 0
```

With authentication, sign in first and pass the cookie (`-b cookies.txt`). An unauthenticated request to a protected panel returns a redirect to the sign-in page (302) or 401, depending on the scheme.
