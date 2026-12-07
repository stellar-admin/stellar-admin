---
component: TabNav
tags: [sa-tab-nav, sa-tab-nav-link]
generated: true
---

# TabNav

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

> In Razor, enum values are written fully-qualified, e.g. `variant="ButtonVariant.Outline"`.

### `<sa-tab-nav-link>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `disabled` | `bool` | `false` | `true`, `false` |
| `active` | `bool` | — | `true`, `false` |

Also accepts standard ASP.NET Core `asp-*` routing attributes (see [conventions](../conventions.md)).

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
