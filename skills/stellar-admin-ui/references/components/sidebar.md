---
component: Sidebar
tags: [sa-sidebar, sa-sidebar-content, sa-sidebar-footer, sa-sidebar-group, sa-sidebar-group-content, sa-sidebar-group-label, sa-sidebar-header, sa-sidebar-inset, sa-sidebar-menu, sa-sidebar-menu-badge, sa-sidebar-menu-button, sa-sidebar-menu-item, sa-sidebar-menu-link, sa-sidebar-menu-sub, sa-sidebar-menu-sub-button, sa-sidebar-menu-sub-item, sa-sidebar-menu-sub-link, sa-sidebar-separator, sa-sidebar-trigger, sa-sidebar-wrapper]
generated: true
---

# Sidebar

Renders a sidebar that holds a header, content and footer.

<!-- structure:begin -->

## Required structure

`<sa-sidebar-wrapper>` is the top-level container and holds **two** children: the `<sa-sidebar>` and a `<sa-sidebar-inset>` for the page content.

```
sa-sidebar-wrapper
├── sa-sidebar
│   ├── sa-sidebar-header
│   ├── sa-sidebar-content
│   │   └── sa-sidebar-group
│   │       ├── sa-sidebar-group-label
│   │       └── sa-sidebar-group-content
│   │           └── sa-sidebar-menu
│   │               └── sa-sidebar-menu-item
│   │                   ├── sa-sidebar-menu-link      (or sa-sidebar-menu-button)
│   │                   ├── sa-sidebar-menu-badge     (optional)
│   │                   └── sa-sidebar-menu-sub       (optional nested menu)
│   │                       └── sa-sidebar-menu-sub-item
│   │                           └── sa-sidebar-menu-sub-link
│   └── sa-sidebar-footer
└── sa-sidebar-inset
    └── ... page content, usually starting with a header containing <sa-sidebar-trigger>
```

<!-- structure:end -->

## Tags

| Tag | Description |
|-----|-------------|
| `<sa-sidebar>` | Renders a sidebar that holds a header, content and footer. |
| `<sa-sidebar-content>` | Renders the scrollable content of a sidebar. |
| `<sa-sidebar-footer>` | Renders the footer of a sidebar, below its content. |
| `<sa-sidebar-group>` | Renders a section of a sidebar that groups related menu items. |
| `<sa-sidebar-group-content>` | Renders the content of a sidebar group, which holds the group's menu. |
| `<sa-sidebar-group-label>` | Renders the label of a sidebar group. |
| `<sa-sidebar-header>` | Renders the header of a sidebar, above its content. |
| `<sa-sidebar-inset>` | Renders the main content area beside a sidebar, as a `<main>` element. |
| `<sa-sidebar-menu>` | Renders a menu in a sidebar, as a list of menu items. |
| `<sa-sidebar-menu-badge>` | Renders a small badge, such as a count, at the end of a sidebar menu item. |
| `<sa-sidebar-menu-button>` | Renders a button in a sidebar menu item. |
| `<sa-sidebar-menu-item>` | Renders an item in a sidebar menu, as a list item. |
| `<sa-sidebar-menu-link>` | Renders a link in a sidebar menu item. |
| `<sa-sidebar-menu-sub>` | Renders a submenu in a sidebar menu item, as a list. |
| `<sa-sidebar-menu-sub-button>` | Renders a button in a sidebar submenu. |
| `<sa-sidebar-menu-sub-item>` | Renders an item in a sidebar submenu, as a list item. |
| `<sa-sidebar-menu-sub-link>` | Renders a link in a sidebar submenu. |
| `<sa-sidebar-separator>` | Renders a horizontal line that divides sections of a sidebar. |
| `<sa-sidebar-trigger>` | Renders a button that expands and collapses the sidebar. |
| `<sa-sidebar-wrapper>` | Renders the container that lays out a sidebar beside its main content. |

## Attributes

### `<sa-sidebar>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `variant` | `SidebarVariant` | `Default` | `Default`, `Floating`, `Inset` |
| `side` | `SidebarSide` | `Left` | `Left`, `Right` |
| `collapsible` | `SidebarCollapsible` | `OffCanvas` | `OffCanvas`, `Icon`, `None` |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

> In Razor, enum values are written fully-qualified, e.g. `variant="ButtonVariant.Outline"`.

### `<sa-sidebar-menu-button>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `size` | `SidebarMenuButtonSize` | `Default` | `Default`, `Small`, `Large` |
| `variant` | `SidebarMenuButtonVariant` | `Default` | `Default`, `Outline` |
| `active` | `bool` | `false` | `true`, `false` |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

### `<sa-sidebar-menu-link>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `size` | `SidebarMenuLinkSize` | `Default` | `Default`, `Small`, `Large` |
| `variant` | `SidebarMenuLinkVariant` | `Default` | `Default`, `Outline` |
| `asp-action` | `string` | — | — |
| `asp-area` | `string` | — | — |
| `asp-controller` | `string` | — | — |
| `asp-fragment` | `string` | — | — |
| `asp-host` | `string` | — | — |
| `asp-page` | `string` | — | — |
| `asp-page-handler` | `string` | — | — |
| `asp-protocol` | `string` | — | — |
| `asp-route` | `string` | — | — |
| `asp-all-route-data` | `IDictionary<string, string?>` | — | — |
| `asp-route-*` | `IDictionary<string, string?>` | — | — |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

### `<sa-sidebar-menu-sub-button>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `size` | `SidebarMenuSubButtonSize` | `Default` | `Default`, `Small` |
| `active` | `bool` | `false` | `true`, `false` |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

### `<sa-sidebar-menu-sub-link>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `size` | `SidebarMenuSubLinkSize` | `Default` | `Default`, `Small` |
| `asp-action` | `string` | — | — |
| `asp-area` | `string` | — | — |
| `asp-controller` | `string` | — | — |
| `asp-fragment` | `string` | — | — |
| `asp-host` | `string` | — | — |
| `asp-page` | `string` | — | — |
| `asp-page-handler` | `string` | — | — |
| `asp-protocol` | `string` | — | — |
| `asp-route` | `string` | — | — |
| `asp-all-route-data` | `IDictionary<string, string?>` | — | — |
| `asp-route-*` | `IDictionary<string, string?>` | — | — |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

### `<sa-sidebar-trigger>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `for` | `string` | `null` | — |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

### `<sa-sidebar-wrapper>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `open` | `bool` | `true` | `true`, `false` |
| `cookie` | `string` | `null` | — |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

## Example

*From `Pages/Sidebar/_Intro.cshtml`*

```razor
<sa-sidebar-wrapper>
    <sa-sidebar>
        <sa-sidebar-header>
            <sa-sidebar-menu>
                <sa-sidebar-menu-item>
                    <sa-sidebar-menu-link href="#" size="SidebarMenuLinkSize.Large">
                        <div
                            class="flex aspect-square size-8 items-center justify-center rounded-lg bg-primary text-primary-foreground">
                            <sa-icon name="compass"/>
                        </div>
                        <div class="grid flex-1 text-left text-sm leading-tight">
                            <span class="truncate font-semibold">Voyager Travel</span>
                            <span class="truncate text-xs text-muted-foreground">Admin Console</span>
                        </div>
                    </sa-sidebar-menu-link>
                </sa-sidebar-menu-item>
            </sa-sidebar-menu>
        </sa-sidebar-header>

        <sa-sidebar-content>
            <sa-sidebar-group>
                <sa-sidebar-group-label>Platform</sa-sidebar-group-label>
                <sa-sidebar-group-content>
                    <sa-sidebar-menu>
                        @* Active item — points back at this page so it resolves as the active route. *@
                        <sa-sidebar-menu-item>
                            <sa-sidebar-menu-link href="#">
                                <sa-icon name="layout-dashboard"/>
                                <span>Dashboard</span>
                            </sa-sidebar-menu-link>
                        </sa-sidebar-menu-item>
                        <sa-sidebar-menu-item>
                            <sa-sidebar-menu-link href="#">
                                <sa-icon name="ticket"/>
                                <span>Bookings</span>
                            </sa-sidebar-menu-link>
                            <sa-sidebar-menu-badge>12</sa-sidebar-menu-badge>
                        </sa-sidebar-menu-item>
                        @* Menu item with a nested sub-menu. *@
                        <sa-sidebar-menu-item>
                            <sa-sidebar-menu-link href="#">
                                <sa-icon name="map-pinned"/>
                                <span>Destinations</span>
                            </sa-sidebar-menu-link>
                            <sa-sidebar-menu-sub>
                                <sa-sidebar-menu-sub-item>
                                    <sa-sidebar-menu-sub-link href="#"><span>Europe</span>
                                    </sa-sidebar-menu-sub-link>
                                </sa-sidebar-menu-sub-item>
                                <sa-sidebar-menu-sub-item>
                                    <sa-sidebar-menu-sub-link href="#"><span>Asia Pacific</span>
                                    </sa-sidebar-menu-sub-link>
                                </sa-sidebar-menu-sub-item>
                                <sa-sidebar-menu-sub-item>
                                    <sa-sidebar-menu-sub-link href="#"><span>The Americas</span>
                                    </sa-sidebar-menu-sub-link>
                                </sa-sidebar-menu-sub-item>
                            </sa-sidebar-menu-sub>
                        </sa-sidebar-menu-item>
                        <sa-sidebar-menu-item>
                            <sa-sidebar-menu-link href="#">
                                <sa-icon name="users"/>
                                <span>Customers</span>
                            </sa-sidebar-menu-link>
                        </sa-sidebar-menu-item>
                    </sa-sidebar-menu>
                </sa-sidebar-group-content>
            </sa-sidebar-group>

            <sa-sidebar-group>
                <sa-sidebar-group-label>Operations</sa-sidebar-group-label>
                <sa-sidebar-group-content>
                    <sa-sidebar-menu>
                        <sa-sidebar-menu-item>
                            <sa-sidebar-menu-link href="#">
                                <sa-icon name="plane-takeoff"/>
                                <span>Flights</span>
                            </sa-sidebar-menu-link>
                            <sa-sidebar-menu-badge>3</sa-sidebar-menu-badge>
                        </sa-sidebar-menu-item>
                        <sa-sidebar-menu-item>
                            <sa-sidebar-menu-link href="#">
                                <sa-icon name="hotel"/>
                                <span>Hotels</span>
                            </sa-sidebar-menu-link>
                        </sa-sidebar-menu-item>
                        <sa-sidebar-menu-item>
                            <sa-sidebar-menu-link href="#">
                                <sa-icon name="calendar-days"/>
                                <span>Itineraries</span>
                            </sa-sidebar-menu-link>
                        </sa-sidebar-menu-item>
                    </sa-sidebar-menu>
                </sa-sidebar-group-content>
            </sa-sidebar-group>

            <sa-sidebar-separator/>

            <sa-sidebar-group>
                <sa-sidebar-group-label>Insights</sa-sidebar-group-label>
                <sa-sidebar-group-content>
                    <sa-sidebar-menu>
                        <sa-sidebar-menu-item>
                            <sa-sidebar-menu-link href="#">
                                <sa-icon name="chart-line"/>
                                <span>Reports</span>
                            </sa-sidebar-menu-link>
                        </sa-sidebar-menu-item>
                        <sa-sidebar-menu-item>
                            <sa-sidebar-menu-link href="#">
                                <sa-icon name="file-text"/>
                                <span>Invoices</span>
                            </sa-sidebar-menu-link>
                        </sa-sidebar-menu-item>
                    </sa-sidebar-menu>
                </sa-sidebar-group-content>
            </sa-sidebar-group>
        </sa-sidebar-content>

        <sa-sidebar-footer>
            <sa-sidebar-menu>
                <sa-sidebar-menu-item>
                    <sa-menu id="nav-user-menu">
                        <ui-menu-trigger>
                            <sa-sidebar-menu-button size="SidebarMenuButtonSize.Large">
                                <div
                                    class="flex aspect-square size-8 items-center justify-center rounded-lg bg-muted text-foreground">
                                    <sa-icon name="user"/>
                                </div>
                                <div class="grid flex-1 text-left text-sm leading-tight">
                                    <span class="truncate font-semibold">Amelia Hart</span>
                                    <span class="truncate text-xs text-muted-foreground">amelia@voyager.travel</span>
                                </div>
                                <sa-icon name="chevrons-up-down" class="ml-auto"/>
                            </sa-sidebar-menu-button>
                        </ui-menu-trigger>
                        <sa-menu-content class="w-56" side="MenuSide.Right" align="MenuAlign.End">
                            <sa-menu-label class="p-0 font-normal">
                                <div class="flex items-center gap-2 px-1 py-1.5 text-left text-sm">
                                    <div
                                        class="flex aspect-square size-8 items-center justify-center rounded-lg bg-muted text-foreground">
                                        <sa-icon name="user"/>
                                    </div>
                                    <div class="grid flex-1 text-left text-sm leading-tight">
                                        <span class="truncate font-semibold">Amelia Hart</span>
                                        <span class="truncate text-xs text-muted-foreground">amelia@voyager.travel</span>
                                    </div>
                                </div>
                            </sa-menu-label>
                            <sa-menu-separator/>
                            <sa-menu-group>
                                <sa-menu-item>
                                    <sa-icon name="badge-check"/>
                                    Account
                                </sa-menu-item>
                                <sa-menu-item>
                                    <sa-icon name="credit-card"/>
                                    Billing
                                </sa-menu-item>
                                <sa-menu-item>
                                    <sa-icon name="bell"/>
                                    Notifications
                                </sa-menu-item>
                            </sa-menu-group>
                            <sa-menu-separator/>
                            <sa-menu-item variant="MenuItemVariant.Destructive">
                                <sa-icon name="log-out"/>
                                Log out
                            </sa-menu-item>
                        </sa-menu-content>
                    </sa-menu>
                </sa-sidebar-menu-item>
            </sa-sidebar-menu>
        </sa-sidebar-footer>
    </sa-sidebar>

    <sa-sidebar-inset>
        <sa-app-header>
            <sa-sidebar-trigger></sa-sidebar-trigger>
            <sa-app-header-separator/>
            <span class="text-sm font-medium">Dashboard</span>
        </sa-app-header>
        <div class="p-4">
            <p class="text-sm text-muted-foreground">
                A full-featured sidebar — header, grouped navigation with labels, an active
                item, badges, a nested sub-menu, a separator, and a user footer. Toggle it
                with the trigger (Ctrl/⌘ + B).
            </p>
        </div>
    </sa-sidebar-inset>
</sa-sidebar-wrapper>
```
