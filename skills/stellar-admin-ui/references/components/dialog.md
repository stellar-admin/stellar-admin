---
component: Dialog
tags: [sa-dialog, sa-dialog-close, sa-dialog-content, sa-dialog-description, sa-dialog-footer, sa-dialog-header, sa-dialog-title, sa-dialog-trigger]
generated: true
---

# Dialog

Renders a modal window over the page.

## Tags

| Tag | Description |
|-----|-------------|
| `<sa-dialog>` | Renders a modal window over the page. |
| `<sa-dialog-close>` | Wraps a button inside a dialog that closes it. |
| `<sa-dialog-content>` | Renders the window of a dialog, which holds its header, content and footer. |
| `<sa-dialog-description>` | Renders the description of a dialog, below its title. |
| `<sa-dialog-footer>` | Renders the footer of a dialog, which holds its action buttons. |
| `<sa-dialog-header>` | Renders the header of a dialog, which holds the title and description. |
| `<sa-dialog-title>` | Renders the title of a dialog. |
| `<sa-dialog-trigger>` | Wraps the button that opens a dialog. |

## Attributes

### `<sa-dialog>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `close-on-outside-press` | `bool` | `false` | `true`, `false` |
| `dismissible` | `bool` | `true` | `true`, `false` |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

### `<sa-dialog-close>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `value` | `string` | — | — |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

### `<sa-dialog-trigger>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `for` | `string` | — | — |
| `shortcut` | `string` | — | — |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

## Examples

*From `Pages/Dialog/_Intro.cshtml`*

```razor
<div class="flex justify-center">
    <sa-dialog>
        <sa-dialog-trigger>
            <sa-button variant="ButtonVariant.Outline">
                Open
            </sa-button>
        </sa-dialog-trigger>
        <sa-dialog-content>
            <sa-dialog-header>
                <sa-dialog-title>Edit traveller</sa-dialog-title>
                <sa-dialog-description>Update the traveller's details here. Click save when you're done.</sa-dialog-description>
            </sa-dialog-header>
            <sa-field-group>
                <sa-field>
                    <sa-label for="--dialog-intro-name">Name</sa-label>
                    <sa-input id="--dialog-intro-name" name="name" value="Ibn Battuta"/>
                </sa-field>
                <sa-field>
                    <sa-label for="--dialog-intro-username">Username</sa-label>
                    <sa-input id="--dialog-intro-username" name="username" value="@@ibnbattuta"/>
                </sa-field>
            </sa-field-group>
            <sa-dialog-footer>
                <sa-dialog-close>
                    <sa-button variant="ButtonVariant.Outline">
                        Cancel
                    </sa-button>
                </sa-dialog-close>
                <sa-dialog-close>
                    <sa-button>
                        Save Changes
                    </sa-button>
                </sa-dialog-close>
            </sa-dialog-footer>
        </sa-dialog-content>
    </sa-dialog>
</div>
```

*From `Pages/Dialog/_ReturnValue.cshtml`*

```razor
<div class="flex justify-center">
    <sa-dialog id="--dialog-return-value">
        <sa-dialog-trigger>
            <sa-button variant="ButtonVariant.Outline">
                Open Alert Dialog
            </sa-button>
        </sa-dialog-trigger>
        <sa-dialog-content>
            <sa-dialog-header>
                <sa-dialog-title>Are you absolutely sure?</sa-dialog-title>
                <sa-dialog-description>
                    This action cannot be undone. This will permanently cancel booking VT-48213 and release the reserved seats.
                </sa-dialog-description>
            </sa-dialog-header>
            <form method="dialog">
                <sa-dialog-footer>
                    <sa-button variant="ButtonVariant.Outline" type="submit" value="cancel">
                        Cancel
                    </sa-button>
                    <sa-button type="submit" value="confirm" autofocus>
                        Continue
                    </sa-button>
                </sa-dialog-footer>
            </form>
        </sa-dialog-content>
    </sa-dialog>
</div>
<script>
    (function() {
        const dialog = document.getElementById("--dialog-return-value");

        // openchange reports the submit button's value as returnValue; Esc reports none
        dialog.addEventListener("openchange", (e) => {
            const { value, returnValue } = e.detail;
            if (value) return;
            if (returnValue !== "confirm") {
                alert("The action has been cancelled");
                return;
            }

            alert("The action has been confirmed");
        });
    })();
</script>
```
