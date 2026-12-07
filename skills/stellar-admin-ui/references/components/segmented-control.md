---
component: SegmentedControl
tags: [sa-segmented-control, sa-segmented-control-item]
generated: true
---

# SegmentedControl

Renders a single-choice segmented control with a sliding selection indicator.

<!-- structure:begin -->
## Composition and behavior

Bind `<sa-segmented-control>` with `asp-for`, set `name` (and optional `value`) for an unbound form control, or omit both for a client-only control. Add options as `<sa-segmented-control-item value="...">` children. Each item requires a `value` and may set `selected="true"` or `selected="false"`, though a posted `ModelState` value takes precedence when bound.

The component renders the `<ui-segmented-control>` web component (`@ui-sdk/web/segmented-control`) with `role="radiogroup"`, a sliding selection indicator, and `<ui-segmented-control-item>` children, and loads `segmented-control.js` automatically. Supply `aria-label` or `aria-labelledby` when there is no rendered field label. Binding or setting `label`, `description`, or `error` renders an implicit field wrapper unless nested inside `<sa-field>` or `wrap-in-field="false"` is set.

Listen for the `valuechange` event on `<sa-segmented-control>` and read `event.detail.value`.

The control supports horizontal (default) and vertical (`orientation="SegmentedControlOrientation.Vertical"`) layouts, `loop` (default `true`, arrow-key wrapping), `readonly` (focusable, keeps appearance, and posts its value), `disabled` (on the parent or an individual item), `required` (defaults to bound model metadata), and `form` (associates the control with a form by `id` when placed outside the `<form>`).
<!-- structure:end -->

## Tags

| Tag | Description |
|-----|-------------|
| `<sa-segmented-control>` | Renders a single-choice segmented control with a sliding selection indicator. |
| `<sa-segmented-control-item>` | Renders an option in a segmented control. |

## Attributes

### `<sa-segmented-control>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `disabled` | `bool` | `false` | `true`, `false` |
| `form` | `string` | — | — |
| `loop` | `bool` | `true` | `true`, `false` |
| `orientation` | `SegmentedControlOrientation` | `Horizontal` | `Horizontal`, `Vertical` |
| `readonly` | `bool` | `false` | `true`, `false` |
| `required` | `bool` | — | `true`, `false` |
| `value` | `string` | — | — |
| `class-names` | `SegmentedControlClassNames` | — | — |

Also accepts `<sa-grid>` placement attributes (`column-span[-sm|-md|-lg]`, `column-start[-sm|-md|-lg]`).

Also accepts implicit field attributes (`asp-for`, `label`, `description`, `error`, `name`, `wrap-in-field`). See [forms](../forms.md).

> In Razor, enum values are written fully-qualified, e.g. `variant="ButtonVariant.Outline"`.

### `<sa-segmented-control-item>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `disabled` | `bool` | `false` | `true`, `false` |
| `selected` | `bool` | `null` | `true`, `false` |
| `value` | `string` | — | — |

## Examples

*From `Pages/SegmentedControl/_Intro.cshtml`*

```razor
<sa-segmented-control name="travel-mode" value="Flights" aria-label="Travel mode">
    <sa-segmented-control-item value="Flights">Flights</sa-segmented-control-item>
    <sa-segmented-control-item value="Stays">Stays</sa-segmented-control-item>
    <sa-segmented-control-item value="Cars">Cars</sa-segmented-control-item>
</sa-segmented-control>
```

*From `Pages/SegmentedControl/_Icons.cshtml`*

```razor
<sa-segmented-control name="travel-mode-icons" value="Flights" aria-label="Travel mode">
    <sa-segmented-control-item value="Flights">
        <sa-icon name="plane" aria-hidden="true" />
        Flights
    </sa-segmented-control-item>
    <sa-segmented-control-item value="Stays">
        <sa-icon name="bed-double" aria-hidden="true" />
        Stays
    </sa-segmented-control-item>
    <sa-segmented-control-item value="Cars">
        <sa-icon name="car-front" aria-hidden="true" />
        Cars
    </sa-segmented-control-item>
</sa-segmented-control>
```

*From `Pages/SegmentedControl/_Vertical.cshtml`*

```razor
<sa-segmented-control orientation="SegmentedControlOrientation.Vertical" value="Middle" aria-label="Vertical alignment">
    <sa-segmented-control-item value="Top">Top</sa-segmented-control-item>
    <sa-segmented-control-item value="Middle">Middle</sa-segmented-control-item>
    <sa-segmented-control-item value="Bottom">Bottom</sa-segmented-control-item>
</sa-segmented-control>
```

*From `Pages/SegmentedControl/_ModelBinding.cshtml`*

```razor
<sa-segmented-control asp-for="Cabin">
    <sa-segmented-control-item value="Economy">Economy</sa-segmented-control-item>
    <sa-segmented-control-item value="Business">Business</sa-segmented-control-item>
    <sa-segmented-control-item value="First">First</sa-segmented-control-item>
</sa-segmented-control>
```

*From `Pages/SegmentedControl/_ChangeEvent.cshtml`*

```razor
<sa-stack>
    <sa-segmented-control id="trip-view" value="List" aria-label="Trip view">
        <sa-segmented-control-item value="List">List</sa-segmented-control-item>
        <sa-segmented-control-item value="Map">Map</sa-segmented-control-item>
    </sa-segmented-control>
    <p>Selected view: <output id="trip-view-result" aria-live="polite">List</output></p>
</sa-stack>
<script>
    document.getElementById("trip-view").addEventListener("valuechange", (event) => {
        document.getElementById("trip-view-result").textContent = event.detail.value;
    });
</script>
```
