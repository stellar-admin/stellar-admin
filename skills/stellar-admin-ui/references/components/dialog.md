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

*From `Pages/Dialog/_TriggerOutside.cshtml`*

```razor
<sa-group justify="GroupJustify.Center">
    <sa-dialog-trigger for="--dialog-trigger-outside">
        <sa-button variant="ButtonVariant.Outline">
            Contact Support
        </sa-button>
    </sa-dialog-trigger>
</sa-group>
<sa-dialog id="--dialog-trigger-outside">
    <sa-dialog-content>
        <sa-dialog-header>
            <sa-dialog-title>Contact support</sa-dialog-title>
            <sa-dialog-description>Our travel desk replies within one business day.</sa-dialog-description>
        </sa-dialog-header>
        <sa-field>
            <sa-label for="--dialog-trigger-outside-message">Message</sa-label>
            <sa-textarea id="--dialog-trigger-outside-message" name="message" placeholder="How can we help with your trip?"/>
        </sa-field>
        <sa-dialog-footer>
            <sa-dialog-close>
                <sa-button variant="ButtonVariant.Outline">
                    Cancel
                </sa-button>
            </sa-dialog-close>
            <sa-dialog-close>
                <sa-button>
                    Send
                </sa-button>
            </sa-dialog-close>
        </sa-dialog-footer>
    </sa-dialog-content>
</sa-dialog>
```

*From `Pages/Dialog/_ReturnValue.cshtml`*

```razor
<sa-stack align="StackAlign.Center" gap="StackGap.Default">
    <sa-dialog id="--dialog-return-value">
        <sa-dialog-trigger>
            <sa-button variant="ButtonVariant.Outline">
                Choose Seat
            </sa-button>
        </sa-dialog-trigger>
        <sa-dialog-content>
            <sa-dialog-header>
                <sa-dialog-title>Choose a seat</sa-dialog-title>
                <sa-dialog-description>
                    Pick a seat for your flight to Lisbon on booking VT-48213.
                </sa-dialog-description>
            </sa-dialog-header>
            <sa-dialog-footer>
                <sa-dialog-close value="window">
                    <sa-button variant="ButtonVariant.Outline">Window</sa-button>
                </sa-dialog-close>
                <sa-dialog-close value="aisle">
                    <sa-button variant="ButtonVariant.Outline">Aisle</sa-button>
                </sa-dialog-close>
            </sa-dialog-footer>
        </sa-dialog-content>
    </sa-dialog>
    <p class="text-muted-foreground text-sm" id="--dialog-return-value-output">
        Return value: none yet
    </p>
</sa-stack>
<script>
    (function () {
        const dialog = document.getElementById("--dialog-return-value");
        const output = document.getElementById("--dialog-return-value-output");

        dialog.addEventListener("openchange", (e) => {
            const { value, returnValue } = e.detail;
            if (value) return;
            output.textContent = `Return value: ${returnValue || "none"}`;
        });
    })();
</script>
```
