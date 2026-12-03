---
component: Slider
tags: [sa-slider, sa-slider-mark, sa-slider-marks, sa-slider-value]
generated: true
---

# Slider

Renders an input that selects a number, or a range of numbers, by dragging thumbs along a track.

## Tags

| Tag | Description |
|-----|-------------|
| `<sa-slider>` | Renders an input that selects a number, or a range of numbers, by dragging thumbs along a track. |
| `<sa-slider-mark>` | Renders a mark at one value of a slider. |
| `<sa-slider-marks>` | Renders marks along a slider. |
| `<sa-slider-value>` | Renders the current value of a slider, which updates as the slider moves. |

## Attributes

### `<sa-slider>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `min` | `double` | `0` | — |
| `max` | `double` | `100` | — |
| `step` | `double` | `1` | — |
| `large-step` | `double` | — | — |
| `min-steps-between-thumbs` | `int` | `0` | — |
| `orientation` | `SliderOrientation` | `Horizontal` | `Horizontal`, `Vertical` |
| `disabled` | `bool` | `false` | `true`, `false` |
| `readonly` | `bool` | `false` | `true`, `false` |
| `value` | `string` | — | — |
| `locale` | `string` | — | — |
| `thumb-labels` | `string` | — | — |
| `form` | `string` | — | — |
| `class-names` | `SliderClassNames` | — | — |
| `column-span` | `string` | `1` | — |
| `column-span-lg` | `string` | — | — |
| `column-span-md` | `string` | — | — |
| `column-span-sm` | `string` | — | — |
| `column-start` | `string` | `auto` | — |
| `column-start-lg` | `string` | — | — |
| `column-start-md` | `string` | — | — |
| `column-start-sm` | `string` | — | — |
| `description` | `string` | — | — |
| `error` | `string` | — | — |
| `asp-for` | `ModelExpression` | — | — |
| `label` | `string` | — | — |
| `name` | `string` | — | — |
| `wrap-in-field` | `bool` | — | `true`, `false` |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

> In Razor, enum values are written fully-qualified, e.g. `variant="ButtonVariant.Outline"`.

### `<sa-slider-mark>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `value` | `double` | — | — |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

### `<sa-slider-marks>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `interval` | `double` | — | — |
| `labels` | `SliderMarkLabels` | `None` | `None`, `Ends`, `All` |
| `show-ticks` | `bool` | `true` | `true`, `false` |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

## Examples

*From `Pages/Slider/_Range.cshtml`*

```razor
<sa-slider value="20/80" min="0" max="100" min-steps-between-thumbs="10"/>
```

*From `Pages/Slider/_ModelBinding.cshtml`*

```razor
<sa-slider asp-for="MaximumDistanceFromCenter" max="100"/>
<sa-slider asp-for="PricePerNight" min="0" max="1000" step="50"/>
<sa-slider asp-for="GuestRatingBands" min="0" max="100" min-steps-between-thumbs="5"/>
```

*From `Pages/Slider/_Value.cshtml`*

```razor
<sa-field>
    <sa-slider id="--price-slider" asp-for="PricePerNight" max="1000" step="50"
               thumb-labels="Minimum price,Maximum price" aria-labelledby="--price-label">
        <div class="flex items-center justify-between gap-2">
            <sa-field-label id="--price-label" asp-for="PricePerNight"/>
            <sa-slider-value/>
        </div>
    </sa-slider>
    <sa-field-description asp-for="PricePerNight"/>
</sa-field>
<sa-field>
    <sa-slider id="--distance-slider" asp-for="MaximumDistanceFromCenter" max="50"
               aria-labelledby="--distance-label">
        <div class="flex items-center justify-between gap-2">
            <sa-field-label id="--distance-label" asp-for="MaximumDistanceFromCenter"/>
            <sa-slider-value/>
        </div>
    </sa-slider>
</sa-field>
<script>
    // format takes Intl.NumberFormat options, or a function of the value
    customElements.whenDefined('ui-slider').then(() => {
        document.getElementById('--price-slider').format = { style: 'currency', currency: 'USD', maximumFractionDigits: 0 };
        document.getElementById('--distance-slider').format = { style: 'unit', unit: 'kilometer' };
    });
</script>
```

*From `Pages/Slider/_CustomMarks.cshtml`*

```razor
<sa-slider label="Minimum guest rating" value="4" min="1" max="5">
    <sa-slider-marks>
        <sa-slider-mark value="1">Poor</sa-slider-mark>
        <sa-slider-mark value="3">Good</sa-slider-mark>
        <sa-slider-mark value="5">Excellent</sa-slider-mark>
    </sa-slider-marks>
</sa-slider>
```
