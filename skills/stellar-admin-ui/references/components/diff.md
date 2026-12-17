---
component: Diff
tags: [sa-diff, sa-diff-after, sa-diff-before, sa-diff-field]
generated: true
---

# Diff

## Tags

| Tag | Description |
|-----|-------------|
| `<sa-diff>` | Renders a field-by-field comparison of a record change, supporting split, unified, and inline layouts as well as single-column create and delete views. |
| `<sa-diff-after>` | Supplies the after value content for an `<sa-diff-field>`. |
| `<sa-diff-before>` | Supplies the before value content for an `<sa-diff-field>`. |
| `<sa-diff-field>` | Renders a single field row inside an `<sa-diff>`. |

## Attributes

### `<sa-diff>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `after-label` | `string` | `"After"` | — |
| `before-label` | `string` | `"Before"` | — |
| `field-label` | `string` | `"Field"` | — |
| `operation` | `DiffOperation` | `Update` | `Update`, `Create`, `Delete` |
| `show-toolbar` | `bool` | `true` | `true`, `false` |
| `show-unchanged` | `bool` | `false` | `true`, `false` |
| `summary` | `string` | — | — |
| `view` | `DiffView` | `Split` | `Split`, `Unified`, `Inline` |

> In Razor, enum values are written fully-qualified, e.g. `variant="ButtonVariant.Outline"`.

### `<sa-diff-field>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `after` | `string` | — | — |
| `before` | `string` | — | — |
| `change` | `DiffChange` | — | `Modified`, `Added`, `Removed`, `Unchanged` |
| `empty-text` | `string` | `"Empty"` | — |
| `label` | `string` | — | — |
| `meta` | `string` | — | — |

## Examples

*From `Pages/Diff/_Intro.cshtml`*

```razor
<sa-diff>
    <sa-diff-field
        label="Title"
        meta="title"
        before="Norwegian Fjords Cruise"
        after="Norwegian Fjords &amp; Arctic Expedition" />
    <sa-diff-field
        label="Base Price"
        meta="basePrice"
        before="$2,490.00"
        after="$2,890.00" />
    <sa-diff-field
        label="Departure Date"
        meta="departureDate"
        before="14 Jun 2026"
        after="21 Jun 2026" />
    <sa-diff-field label="Status" meta="status">
        <sa-diff-before>
            <sa-badge variant="BadgeVariant.Outline">Draft</sa-badge>
        </sa-diff-before>
        <sa-diff-after>
            <sa-badge variant="BadgeVariant.Default">Published</sa-badge>
        </sa-diff-after>
    </sa-diff-field>
    <sa-diff-field label="Promo Code" meta="promoCode" after="ARCTIC26" />
    <sa-diff-field label="Legacy Code" meta="legacyCode" before="FJORD-2024" />
    <sa-diff-field
        label="Destination"
        meta="destination"
        before="Western Norway"
        after="Western Norway" />
    <sa-diff-field
        label="Country"
        meta="country"
        before="Norway"
        after="Norway" />
</sa-diff>
```

*From `Pages/Diff/_RichContent.cshtml`*

```razor
<sa-diff>
    <sa-diff-field label="Status">
        <sa-diff-before>
            <sa-badge variant="BadgeVariant.Outline">Draft</sa-badge>
        </sa-diff-before>
        <sa-diff-after>
            <sa-badge variant="BadgeVariant.Default">Published</sa-badge>
        </sa-diff-after>
    </sa-diff-field>
    <sa-diff-field label="Tags">
        <sa-diff-before>
            <div class="flex flex-wrap gap-1.5">
                <sa-badge variant="BadgeVariant.Secondary">Fjords</sa-badge>
                <sa-badge variant="BadgeVariant.Secondary">Summer</sa-badge>
                <sa-badge variant="BadgeVariant.Secondary">Cruise</sa-badge>
            </div>
        </sa-diff-before>
        <sa-diff-after>
            <div class="flex flex-wrap gap-1.5">
                <sa-badge variant="BadgeVariant.Secondary">Fjords</sa-badge>
                <sa-badge variant="BadgeVariant.Secondary">Arctic</sa-badge>
                <sa-badge variant="BadgeVariant.Secondary">Sailing</sa-badge>
            </div>
        </sa-diff-after>
    </sa-diff-field>
    <sa-diff-field label="Summary">
        <sa-diff-before>
            <p>Seven-day guided coastal cruise through Geirangerfjord and Nærøyfjord with hotel transfers included.</p>
        </sa-diff-before>
        <sa-diff-after>
            <p>Ten-day guided coastal and Arctic expedition through Geirangerfjord, Lofoten, and Tromsø with zodiac landings included.</p>
        </sa-diff-after>
    </sa-diff-field>
</sa-diff>
```

*From `Pages/Diff/_InlineView.cshtml`*

```razor
<sa-diff view="DiffView.Inline">
    <sa-diff-field label="Base Price" before="$2,490.00" after="$2,890.00" />
    <sa-diff-field label="Available Seats" before="24" after="18" />
    <sa-diff-field label="Visibility">
        <sa-diff-before>
            <sa-badge variant="BadgeVariant.Outline">Hidden</sa-badge>
        </sa-diff-before>
        <sa-diff-after>
            <sa-badge variant="BadgeVariant.Default">Visible</sa-badge>
        </sa-diff-after>
    </sa-diff-field>
    <sa-diff-field label="Promo Code" after="SPRING10" />
</sa-diff>
```

*From `Pages/Diff/_Create.cshtml`*

```razor
<sa-diff operation="DiffOperation.Create" summary="New Destination · 4 fields">
    <sa-diff-field label="Name" after="Lofoten Archipelago" />
    <sa-diff-field label="Country" after="Norway" />
    <sa-diff-field label="Base Price" after="$3,150.00" />
    <sa-diff-field label="Status">
        <sa-diff-after>
            <sa-badge variant="BadgeVariant.Default">Published</sa-badge>
        </sa-diff-after>
    </sa-diff-field>
</sa-diff>
```

*From `Pages/Diff/_Delete.cshtml`*

```razor
<sa-diff operation="DiffOperation.Delete" summary="Delete Destination #108 · 4 fields">
    <sa-diff-field label="Name" before="Atacama Stargazing Weekend" />
    <sa-diff-field label="Country" before="Chile" />
    <sa-diff-field label="Base Price" before="$1,290.00" />
    <sa-diff-field label="Active Bookings" before="0" />
</sa-diff>
```

*From `Pages/Diff/_WithoutToolbar.cshtml`*

```razor
<sa-diff view="DiffView.Unified" show-toolbar="false">
    <sa-diff-field
        label="Email"
        before="alex@old-domain.com"
        after="alex@voyagertravel.com" />
    <sa-diff-field label="Role" before="Editor" after="Admin" />
</sa-diff>
```
