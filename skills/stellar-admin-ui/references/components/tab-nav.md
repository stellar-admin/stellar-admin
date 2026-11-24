---
component: TabNav
tags: [sa-tab-nav, sa-tab-nav-link]
generated: true
---

# TabNav

Renders navigation links that look like tabs.

## Tags

| Tag | Description |
|-----|-------------|
| `<sa-tab-nav>` | Renders navigation links that look like tabs. |
| `<sa-tab-nav-link>` | Renders a link in a `<sa-tab-nav>`. |

## Attributes

### `<sa-tab-nav>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `orientation` | `TabNavOrientation` | `Horizontal` | `Horizontal`, `Vertical` |
| `variant` | `TabNavVariant` | `Default` | `Default`, `Line` |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

> In Razor, enum values are written fully-qualified, e.g. `variant="ButtonVariant.Outline"`.

### `<sa-tab-nav-link>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `disabled` | `bool` | `false` | `true`, `false` |
| `active` | `bool` | — | `true`, `false` |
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

## Examples

*From `Pages/TabNav/_Intro.cshtml`*

```razor
<sa-tab-nav>
    <sa-tab-nav-link href="#">Flights</sa-tab-nav-link>
    <sa-tab-nav-link href="#">Accommodation</sa-tab-nav-link>
    <sa-tab-nav-link href="#">Car Rental</sa-tab-nav-link>
</sa-tab-nav>
```

*From `Pages/TabNav/_Icons.cshtml`*

```razor
<sa-tab-nav>
    <sa-tab-nav-link href="#">
        <sa-icon name="plane"/>
        Flights
    </sa-tab-nav-link>
    <sa-tab-nav-link href="#">
        <sa-icon name="bed-double"/>
        Accommodation
    </sa-tab-nav-link>
    <sa-tab-nav-link href="#">
        <sa-icon name="car-front"/>
        Car Rental
    </sa-tab-nav-link>
</sa-tab-nav>
```

*From `Pages/TabNav/_Url.cshtml`*

```razor
<sa-tab-nav>
    <sa-tab-nav-link asp-controller="Search" asp-route-category="flights">
        Flights
    </sa-tab-nav-link>
    <sa-tab-nav-link asp-controller="Search" asp-route-category="accommodation">
        Accommodation
    </sa-tab-nav-link>
    <sa-tab-nav-link asp-controller="Search" asp-route-category="carrental">
        Car Rental
    </sa-tab-nav-link>
</sa-tab-nav>
```
