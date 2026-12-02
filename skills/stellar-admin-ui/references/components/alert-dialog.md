---
component: AlertDialog
tags: [sa-alert-dialog, sa-alert-dialog-close, sa-alert-dialog-content, sa-alert-dialog-description, sa-alert-dialog-footer, sa-alert-dialog-header, sa-alert-dialog-media, sa-alert-dialog-title, sa-alert-dialog-trigger]
generated: true
---

# AlertDialog

Renders a modal dialog that asks the user to confirm an important action.

## Tags

| Tag | Description |
|-----|-------------|
| `<sa-alert-dialog>` | Renders a modal dialog that asks the user to confirm an important action. |
| `<sa-alert-dialog-close>` | Wraps a button inside an alert dialog that closes it. |
| `<sa-alert-dialog-content>` | Renders the window of an alert dialog, which holds its header and footer. |
| `<sa-alert-dialog-description>` | Renders the description of an alert dialog, shown below the title. |
| `<sa-alert-dialog-footer>` | Renders the footer of an alert dialog, which holds the cancel and confirm buttons. |
| `<sa-alert-dialog-header>` | Renders the header of an alert dialog, which holds the title and description. |
| `<sa-alert-dialog-media>` | Renders an area in an alert dialog for media, such as an icon or illustration. |
| `<sa-alert-dialog-title>` | Renders the title of an alert dialog. |
| `<sa-alert-dialog-trigger>` | Wraps the button that opens an alert dialog. |

## Attributes

### `<sa-alert-dialog>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `dismissible` | `bool` | `true` | `true`, `false` |
| `pending-announcement` | `string` | — | — |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

> In Razor, enum values are written fully-qualified, e.g. `variant="ButtonVariant.Outline"`.

### `<sa-alert-dialog-close>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `action` | `bool` | `false` | `true`, `false` |
| `value` | `string` | — | — |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

### `<sa-alert-dialog-content>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `size` | `AlertDialogSize` | `Default` | `Default`, `Small` |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

### `<sa-alert-dialog-trigger>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `for` | `string` | — | — |
| `shortcut` | `string` | — | — |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

## Examples

*From `Pages/AlertDialog/_Intro.cshtml`*

```razor
<div class="flex justify-center">
    <sa-alert-dialog>
        <sa-alert-dialog-trigger>
            <sa-button variant="ButtonVariant.Outline">
                Show Dialog
            </sa-button>
        </sa-alert-dialog-trigger>
        <sa-alert-dialog-content>
            <sa-alert-dialog-header>
                <sa-alert-dialog-title>Discard unsaved changes?</sa-alert-dialog-title>
                <sa-alert-dialog-description>
                    You have unsaved changes to your itinerary for Trip #TRV-987. If you continue, your edits will be lost.
                </sa-alert-dialog-description>
            </sa-alert-dialog-header>
            <sa-alert-dialog-footer>
                <sa-alert-dialog-close>
                    <sa-button variant="ButtonVariant.Outline">Keep editing</sa-button>
                </sa-alert-dialog-close>
                <sa-alert-dialog-close value="confirm">
                    <sa-button>Continue</sa-button>
                </sa-alert-dialog-close>
            </sa-alert-dialog-footer>
        </sa-alert-dialog-content>
    </sa-alert-dialog>
</div>
```

*From `Pages/AlertDialog/_TriggerOutside.cshtml`*

```razor
<div class="flex justify-center">
    <sa-alert-dialog-trigger for="--alert-dialog-trigger-outside">
        <sa-button variant="ButtonVariant.Outline">
            Cancel Booking
        </sa-button>
    </sa-alert-dialog-trigger>
</div>
<sa-alert-dialog id="--alert-dialog-trigger-outside">
    <sa-alert-dialog-content>
        <sa-alert-dialog-header>
            <sa-alert-dialog-title>Cancel this booking?</sa-alert-dialog-title>
            <sa-alert-dialog-description>
                Booking VT-48213 will be cancelled and the reserved seats released. This action cannot be undone.
            </sa-alert-dialog-description>
        </sa-alert-dialog-header>
        <sa-alert-dialog-footer>
            <sa-alert-dialog-close>
                <sa-button variant="ButtonVariant.Outline">Keep booking</sa-button>
            </sa-alert-dialog-close>
            <sa-alert-dialog-close value="confirm">
                <sa-button variant="ButtonVariant.Destructive">Cancel booking</sa-button>
            </sa-alert-dialog-close>
        </sa-alert-dialog-footer>
    </sa-alert-dialog-content>
</sa-alert-dialog>
```

*From `Pages/AlertDialog/_ReturnValue.cshtml`*

```razor
<sa-stack align="StackAlign.Center" gap="StackGap.Default">
    <sa-alert-dialog id="--alert-dialog-return-value">
        <sa-alert-dialog-trigger>
            <sa-button variant="ButtonVariant.Outline">
                Leave Itinerary
            </sa-button>
        </sa-alert-dialog-trigger>
        <sa-alert-dialog-content>
            <sa-alert-dialog-header>
                <sa-alert-dialog-title>Save your changes?</sa-alert-dialog-title>
                <sa-alert-dialog-description>
                    You have unsaved changes to your itinerary for Trip #TRV-987.
                </sa-alert-dialog-description>
            </sa-alert-dialog-header>
            <sa-alert-dialog-footer>
                <sa-alert-dialog-close>
                    <sa-button variant="ButtonVariant.Outline">Keep editing</sa-button>
                </sa-alert-dialog-close>
                <sa-alert-dialog-close value="discard">
                    <sa-button variant="ButtonVariant.Outline">Discard</sa-button>
                </sa-alert-dialog-close>
                <sa-alert-dialog-close value="save">
                    <sa-button>Save</sa-button>
                </sa-alert-dialog-close>
            </sa-alert-dialog-footer>
        </sa-alert-dialog-content>
    </sa-alert-dialog>
    <p class="text-muted-foreground text-sm" id="--alert-dialog-return-value-output">
        Return value: none yet
    </p>
</sa-stack>
<script>
    (function () {
        const dialog = document.getElementById("--alert-dialog-return-value");
        const output = document.getElementById("--alert-dialog-return-value-output");

        dialog.addEventListener("openchange", (e) => {
            const { value, returnValue } = e.detail;
            if (value) return;
            output.textContent = `Return value: ${returnValue || "none"}`;
        });
    })();
</script>
```

*From `Pages/AlertDialog/_JsApi.cshtml`*

```razor
<sa-stack align="StackAlign.Start" class="min-w-md">
    <sa-button variant="ButtonVariant.Destructive" id="--alert-dialog-js-button">
        Remove from Wishlist
    </sa-button>
    <label class="text-sm font-bold">Result:</label>
    <div class="font-mono w-full rounded-md border border-border bg-muted p-3 text-foreground" id="--alert-dialog-js-result">-</div>
</sa-stack>
<sa-alert-dialog id="--alert-dialog-js">
    <sa-alert-dialog-content>
        <sa-alert-dialog-header>
            <sa-alert-dialog-title>Remove from your wishlist?</sa-alert-dialog-title>
            <sa-alert-dialog-description>
                Kyoto will be removed from your saved destinations. You can add it back anytime.
            </sa-alert-dialog-description>
        </sa-alert-dialog-header>
        <sa-alert-dialog-footer>
            <sa-alert-dialog-close>
                <sa-button variant="ButtonVariant.Outline">Keep it</sa-button>
            </sa-alert-dialog-close>
            <sa-alert-dialog-close value="confirm">
                <sa-button variant="ButtonVariant.Destructive">Remove</sa-button>
            </sa-alert-dialog-close>
        </sa-alert-dialog-footer>
    </sa-alert-dialog-content>
</sa-alert-dialog>
<script type="module">
    (function () {
        const alertDialog = window.stellarAdmin.alertDialog(document.getElementById("--alert-dialog-js"));
        const triggerButton = document.getElementById("--alert-dialog-js-button");
        const resultDisplay = document.getElementById("--alert-dialog-js-result");

        triggerButton.addEventListener("click", async () => {
            const confirmed = await alertDialog.confirmAsync();
            resultDisplay.innerHTML = confirmed ? "Removed from wishlist" : "Cancelled";
        });
    })();
</script>
```
