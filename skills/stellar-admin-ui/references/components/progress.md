---
component: Progress
tags: [sa-progress, sa-progress-label, sa-progress-value]
generated: true
---

# Progress

Renders a progress bar that shows how far a task has progressed, or an indeterminate bar while progress is unknown.

## Tags

| Tag | Description |
|-----|-------------|
| `<sa-progress>` | Renders a progress bar that shows how far a task has progressed, or an indeterminate bar while progress is unknown. |
| `<sa-progress-label>` | Renders a label for a progress bar. |
| `<sa-progress-value>` | Renders the value of a progress bar. |

## Attributes

### `<sa-progress>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `locale` | `string` | — | — |
| `max` | `double` | `100` | — |
| `min` | `double` | `0` | — |
| `value` | `double` | `null` | — |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

## Examples

*From `Pages/Progress/_Intro.cshtml`*

```razor
<div class="flex w-full flex-col gap-4">
    <sa-progress value="0"/>
    <sa-progress value="25"/>
    <sa-progress value="50"/>
    <sa-progress value="75"/>
    <sa-progress value="100"/>
</div>
```

*From `Pages/Progress/_Indeterminate.cshtml`*

```razor
<sa-progress>
    <sa-progress-label>Syncing flight itinerary</sa-progress-label>
</sa-progress>
```

*From `Pages/Progress/_WithLabel.cshtml`*

```razor
<sa-progress value="56">
    <sa-progress-label>Upload progress</sa-progress-label>
    <sa-progress-value/>
</sa-progress>
```

*From `Pages/Progress/_LiveUpdate.cshtml`*

```razor
<sa-progress id="upload-progress" value="20">
    <sa-progress-label>Uploading travel photos</sa-progress-label>
    <sa-progress-value />
</sa-progress>

<div class="flex items-center gap-2">
    <sa-button id="upload-advance" type="button" variant="ButtonVariant.Outline" size="ButtonSize.Small">
        Upload next
    </sa-button>
    <sa-button id="upload-indeterminate" type="button" variant="ButtonVariant.Outline" size="ButtonSize.Small">
        Indeterminate
    </sa-button>
    <sa-button id="upload-reset" type="button" variant="ButtonVariant.Ghost" size="ButtonSize.Small">
        Reset
    </sa-button>
</div>

<script>
    (() => {
        const progress = document.getElementById("upload-progress");
        document.getElementById("upload-advance")?.addEventListener("click", () => {
            const current = progress.value ?? 0;
            progress.value = Math.min(100, current + 20);
        });
        document.getElementById("upload-indeterminate")?.addEventListener("click", () => {
            progress.value = null;
        });
        document.getElementById("upload-reset")?.addEventListener("click", () => {
            progress.value = 0;
        });
    })();
</script>
```
