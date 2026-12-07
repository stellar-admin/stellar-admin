---
component: Button
tags: [sa-button, sa-link-button]
generated: true
---

# Button

## Tags

| Tag | Description |
|-----|-------------|
| `<sa-button>` | Renders a button that triggers an action. |
| `<sa-link-button>` | Renders a link that looks like a button. |

## Attributes

### `<sa-button>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `size` | `ButtonSize` | `Default` | `Default`, `ExtraSmall`, `Small`, `Large`, `Icon`, `IconExtraSmall`, `IconSmall`, `IconLarge` |
| `variant` | `ButtonVariant` | `Default` | `Default`, `Destructive`, `Outline`, `Secondary`, `Ghost`, `Link`, `OutlineDestructive` |

> In Razor, enum values are written fully-qualified, e.g. `variant="ButtonVariant.Outline"`.

### `<sa-link-button>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `size` | `ButtonSize` | `Default` | `Default`, `ExtraSmall`, `Small`, `Large`, `Icon`, `IconExtraSmall`, `IconSmall`, `IconLarge` |
| `variant` | `ButtonVariant` | `Default` | `Default`, `Destructive`, `Outline`, `Secondary`, `Ghost`, `Link`, `OutlineDestructive` |

Also accepts standard ASP.NET Core `asp-*` routing attributes (see [conventions](../conventions.md)).

## Examples

*From `Pages/Button/_Intro.cshtml`*

```razor
<sa-button variant="ButtonVariant.Outline">
    <sa-icon name="undo-2"/>
    Cancel Changes
</sa-button>
<sa-button>Save Changes</sa-button>
```

*From `Pages/LinkButton/_Intro.cshtml`*

```razor
<sa-link-button variant="ButtonVariant.Outline" href="#">
    <sa-icon name="tickets-plane"/>
    View Tickets
</sa-link-button>
<sa-link-button variant="ButtonVariant.Outline" size="ButtonSize.Icon" class="rounded-full" href="#" aria-label="Share">
    <sa-icon name="share"/>
</sa-link-button>
```

*From `Pages/LinkButton/_Url.cshtml`*

```razor
<!-- Specify the URL via the href attribute -->
<sa-link-button variant="ButtonVariant.Outline" href="https://dotnet.microsoft.com/" target="_blank">
    .NET Home Page
</sa-link-button>
<!-- Specify the Razor Page to navigate to -->
<sa-link-button variant="ButtonVariant.Outline" asp-page="/Booking/Confirmation" asp-route-id="123">
    Booking Confirmation
</sa-link-button>
<!-- Specify the MVC Controller Action to navigate to -->
<sa-link-button variant="ButtonVariant.Outline" asp-controller="Booking" asp-action="Confirmation"
               asp-route-id="123">
    Booking Confirmation
</sa-link-button>
```
