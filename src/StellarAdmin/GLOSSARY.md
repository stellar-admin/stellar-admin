# StellarAdmin

The admin panel application layer mounted inside a **Host Application** to browse, inspect, and manage domain **Resources**, including its Entity Framework Core integration.

## Language

### Core

**Admin Panel**:
The back-office application layer that StellarAdmin mounts inside a **Host Application** to browse and manage **Resources**.
_Avoid_: Dashboard, admin shell

**Host Application**:
The application that installs, configures, and embeds the **Admin Panel**.
_Avoid_: Consumer app, client app

**Resource**:
A domain type registered in the **Admin Panel** together with its routes, screens, and configuration.

**Record**:
A single instance of a **Resource**.
_Avoid_: Resource (for an instance), item, row

**Entity**:
A persistence-backed domain object managed by Entity Framework Core that backs a **Record** in an EF Core **Resource**.

**Slug**:
The lowercase, URL-safe segment identifying a **Resource** in routes and view overrides.
_Avoid_: Route name, resource name

**Key**:
The string identifier for a single **Record** within a **Resource**, used in URLs and operations.
_Avoid_: ID

**Record Title**:
The human-readable text that identifies a **Record** in headings, breadcrumbs, **Record Summaries**, and **References**.
_Avoid_: Display name, record name

### Index & Browsing

**Data Layout**:
A switchable presentation of a **Resource**'s **Records** on an index page, such as a table, cards, or custom partial.
_Avoid_: Layout, view, grid

**Scope**:
A predefined, mutually exclusive subset of a **Resource**'s **Records** selectable on an index page.
_Avoid_: Filter, tab

**Column**:
A vertical data slice in a table **Data Layout** presenting one value per **Record**.
_Avoid_: Field (when referring to a table column)

**Row Detail**:
An expandable panel beneath a **Record**'s row in a table **Data Layout** showing related or supplementary information.

### Forms, Fields & Relationships

**Field**:
A single piece of a **Record**'s data configured on a form, view page, or card, rendered through an **Editor** or a **Display**.
_Avoid_: Property (for UI configuration), input

**Display Field**:
A non-bound **Field** that presents a **Record** value through a **Display** rather than an **Editor**, distinct from an editable **Field** whose input is marked read-only.
_Avoid_: Read-only field, entry

**Display**:
A read-only value renderer used across **Columns**, **Display Fields**, cards, and **Record Summaries**.
_Avoid_: Display type, field display, viewer, formatter, template

**Editor**:
An interactive input renderer for changing a **Record** value on create forms, edit forms, or inline table editing.
_Avoid_: Control, widget, input

**Reference**:
Configuration on a **Resource** defining how its **Records** are titled, presented, and filtered when another **Resource** points to them.

**Choice**:
A finite, upfront-loaded set of selectable options presented to the user, such as a dropdown, radio group, checkbox group, or segmented control.

**Lookup**:
A searchable, server-queried selector for picking a **Record** from a large or dynamic set, optionally supporting inline creation of a new **Record**.
_Avoid_: Autocomplete, combobox, picker

### Screens, Overlays & Diagnostics

**Widget**:
A self-contained, data-loaded panel placed on an **Admin Panel** page alongside its primary content.
_Avoid_: Block, card, editor

**Record Summary**:
A compact strip of key **Record** values displayed under the **Record Title** on view and edit pages.
_Avoid_: Header metadata, infobox

**Remote Sheet**:
A slide-over drawer whose content is loaded on demand from the server without leaving the current page, supporting stacked drawers such as inline creation from a **Lookup**.
_Avoid_: Modal, popup, drawer

**Configuration Problem**:
A detected **Admin Panel** setup or mapping error reported through diagnostics rather than crashing the **Host Application**.
