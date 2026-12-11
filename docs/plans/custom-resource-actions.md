# Custom resource actions

Status: proposed (2026-12-11). Seed overview only. Needs detailed API and UX design before implementation.

Allow applications to register custom actions on a resource that do something to a single record or with the resource as a whole, without being limited to the built-in view, edit and delete operations.

## Core capabilities

- **Record actions and resource (page) actions:** Actions can target an individual record (from index row actions, view page or edit page) or the resource as a whole (from the index page header).
- **Three execution modes:**
  - **Immediate:** Executes on click without a prompt (for example, duplicate a record or resend an invite).
  - **Confirmation:** Shows a confirmation dialog before running (for example, deactivate a rule or cancel an order).
  - **Form input:** Opens a modal form built with standard StellarAdmin fields and validation, then passes the bound model to the action handler (for example, delete or archive a record with a required reason, refund with an amount and note, or reject with a comment).
- **Visibility and styling:** Support icons, labels, destructive styling, ordering, and per-record visibility or authorization predicates.
- **Outcomes:** Support toast notifications, field/summary validation errors re-rendered inside the modal, page refresh, and redirects.

## Motivation

- Replaces ad-hoc workarounds for operations like "archive with reason" or "delete with required notes" (such as the append-only `PricingRule` tombstone workflow in [append-only-versioned-rules.md](append-only-versioned-rules.md)) instead of bolting form inputs onto `AllowDelete`.
- Addresses the custom row and page actions item in [admin-panel-backlog.md](admin-panel-backlog.md).

## Open design questions

- Exact builder API on `ResourceBuilderBase` and `EfCoreResourceBuilder`, and how handlers (`IResourceActionHandler` or similar) receive the record key, input model and services.
- Where actions appear by default (index row menu, edit page header, view page header, index page header) and how placement is configured.
- Whether bulk actions (operating on multiple selected rows) should share the same abstraction or stay a separate follow-up.
- How modal form submission, htmx/partial error rendering, and post-action refresh or redirect work across index, view and edit pages.
