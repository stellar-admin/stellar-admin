---
component: Command
tags: [sa-command, sa-command-dialog, sa-command-empty, sa-command-group, sa-command-input, sa-command-item, sa-command-item-icon, sa-command-item-link, sa-command-item-text, sa-command-list, sa-command-page, sa-command-separator, sa-command-shortcut, sa-command-status]
generated: true
---

# Command

Renders a searchable menu of commands or options that the keyboard navigates from one search input.

<!-- structure:begin -->
## Composition and behavior

Put one `<sa-command-input>` and one `<sa-command-list>` inside `<sa-command>`. The list holds `<sa-command-empty>`, `<sa-command-item>`/`<sa-command-item-link>` entries, optional `<sa-command-group title="...">` sections and `<sa-command-separator>` between groups. Name the menu with `label` (a visually hidden label for the input); a placeholder is not a label. Focus stays in the input: the arrow keys move the highlighted item and Enter runs it. Escape clears the search. Navigation wraps from the last item to the first; `loop="false"` stops at the ends.

With the default `filter="CommandFilter.Fuzzy"`, typing hides items that don't contain the typed letters in order (in their text, `label` or `keywords`) and ranks the best match first; `CommandFilter.Contains` and `CommandFilter.StartsWith` match the typed text itself. Groups and separators left empty are hidden too. Set `label` on an item whose content isn't plain text. Wrap an item's text in `<sa-command-item-text>` to mark what matched, and its icon in `<sa-command-item-icon>` (`mirror="true"` for arrows that flip in right-to-left text). By default the first item, and then the best match, is highlighted; `auto-highlight="false"` waits for an arrow key or the pointer. `default-value`, `default-query` and `default-pages` set the highlighted item, the search text and the open pages when the command loads. Running an item (click, Enter or its shortcut) raises an `action` event on the `<sa-command>` element with the item's `value` in `event.detail.value`. The event doesn't bubble, so listen on the command itself. Set `value` on items whose handler needs to know which one ran; without it the value is generated. Link items also navigate. Use `checked="true"` for a check mark (hidden when the item has a shortcut) and move it yourself in the `action` handler by setting `data-checked="true"` on the item with that `value`.

For nested choices, put `<sa-command-page>` elements in the list: one without `value` holds the first items, and an item with `page="theme"` opens `<sa-command-page value="theme">`. Backspace in the empty search goes back, Escape clears the search and then goes back, and the command raises `pageschange` with the stack of pages in `event.detail.value`; a Go back item can call `api.pop()` on the command element. 
`shortcut="mod+p"` on an item runs it while the command is on the page, even when the search hides it (`mod` is ⌘ on Apple platforms, Ctrl elsewhere); inside a dialog, only while the dialog is open. An empty `<sa-command-shortcut />` in the item shows the keys for the user's platform.

For server-side search set `filter="CommandFilter.None"`: the menu never hides items. Unrecognized attributes on `<sa-command-input>` (e.g. `name="q"`, `hx-get`, `hx-trigger="input changed delay:200ms"`, `hx-sync="this:replace"`) land on the `<input>`; target the list, whose id is the command's `id` + `-list`, and swap its contents with a partial of groups/items. The partial must include `<sa-command-empty>`, since the swap replaces it. New items are picked up and the first result is highlighted. For a loading or failure message, add `<sa-command-status>` outside the list, set its text, and set the command element's `status` attribute to `loading`, `error` or `idle`. While an `action` handler passes a promise to `event.detail.waitUntil()`, the item is pending, and `pending-announcement` sets what screen readers hear after a second.

`<sa-command-dialog id="...">` is a modal dialog around a `<sa-command>`. Open it with `<sa-dialog-trigger for="..." shortcut="mod+k">` around a button, which also opens it with ⌘K/Ctrl+K, and close it in the command's `action` handler by setting the dialog element's `open` to `false`.
<!-- structure:end -->

## Tags

| Tag | Description |
|-----|-------------|
| `<sa-command>` | Renders a searchable menu of commands or options that the keyboard navigates from one search input. |
| `<sa-command-dialog>` | Renders a modal dialog that holds a command menu, such as a command palette. |
| `<sa-command-empty>` | Renders the content that a command menu shows when no items match the search. |
| `<sa-command-group>` | Renders a set of related items in a command menu. |
| `<sa-command-input>` | Renders the search input of a command menu. |
| `<sa-command-item>` | Renders an option in a command menu. |
| `<sa-command-item-icon>` | Renders the icon of a command menu item. |
| `<sa-command-item-link>` | Renders a command menu item as a link. |
| `<sa-command-item-text>` | Renders the text of a command menu item and marks the parts that the search matched. |
| `<sa-command-list>` | Renders the scrollable list that holds the groups and items of a command menu. |
| `<sa-command-page>` | Renders a page of a command menu, which shows its items in place of the others. |
| `<sa-command-separator>` | Renders a divider between groups in a command menu. |
| `<sa-command-shortcut>` | Renders the keyboard shortcut of a command menu item, at the item's end. |
| `<sa-command-status>` | Renders a message that describes loading and failed results in a command menu, such as "Searching…". |

## Attributes

### `<sa-command>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `auto-highlight` | `bool` | `true` | `true`, `false` |
| `default-pages` | `string` | — | — |
| `default-query` | `string` | — | — |
| `default-value` | `string` | — | — |
| `filter` | `CommandFilter` | `Fuzzy` | `Fuzzy`, `Contains`, `StartsWith`, `None` |
| `label` | `string` | — | — |
| `loop` | `bool` | `true` | `true`, `false` |
| `pending-announcement` | `string` | — | — |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

> In Razor, enum values are written fully-qualified, e.g. `variant="ButtonVariant.Outline"`.

### `<sa-command-dialog>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `description` | `string` | `Search for a command to run...` | — |
| `show-close-button` | `bool` | `false` | `true`, `false` |
| `title` | `string` | `Command Palette` | — |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

### `<sa-command-group>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `title` | `string` | — | — |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

### `<sa-command-item>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `checked` | `bool` | `false` | `true`, `false` |
| `disabled` | `bool` | `false` | `true`, `false` |
| `keywords` | `string` | — | — |
| `label` | `string` | — | — |
| `page` | `string` | — | — |
| `shortcut` | `string` | — | — |
| `value` | `string` | — | — |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

### `<sa-command-item-icon>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `mirror` | `bool` | `false` | `true`, `false` |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

### `<sa-command-item-link>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `checked` | `bool` | `false` | `true`, `false` |
| `disabled` | `bool` | `false` | `true`, `false` |
| `keywords` | `string` | — | — |
| `label` | `string` | — | — |
| `page` | `string` | — | — |
| `shortcut` | `string` | — | — |
| `value` | `string` | — | — |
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

### `<sa-command-page>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `value` | `string` | — | — |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

## Examples

*From `Pages/Command/_Intro.cshtml`*

```razor
<sa-command label="Search Voyager" class="h-auto w-full max-w-md border shadow-md">
    <sa-command-input placeholder="Type a command or search..." />
    <sa-command-list>
        <sa-command-empty>No results found.</sa-command-empty>
        <sa-command-group title="Suggestions">
            <sa-command-item>
                <sa-icon name="plane" />
                <span>Search flights</span>
            </sa-command-item>
            <sa-command-item keywords="accommodation stay">
                <sa-icon name="bed-double" />
                <span>Find a hotel</span>
            </sa-command-item>
            <sa-command-item disabled="true">
                <sa-icon name="car" />
                <span>Rent a car</span>
            </sa-command-item>
        </sa-command-group>
        <sa-command-separator />
        <sa-command-group title="Account">
            <sa-command-item shortcut="mod+i">
                <sa-icon name="luggage" />
                <span>My trips</span>
                <sa-command-shortcut />
            </sa-command-item>
            <sa-command-item shortcut="mod+p">
                <sa-icon name="credit-card" />
                <span>Payment methods</span>
                <sa-command-shortcut />
            </sa-command-item>
            <sa-command-item shortcut="mod+s">
                <sa-icon name="settings" />
                <span>Settings</span>
                <sa-command-shortcut />
            </sa-command-item>
        </sa-command-group>
    </sa-command-list>
</sa-command>
```

*From `Pages/Command/_Dialog.cshtml`*

```razor
<div class="flex justify-center">
    <sa-dialog-trigger for="--command-dialog">
        <sa-button variant="ButtonVariant.Outline">
            Open command palette
        </sa-button>
    </sa-dialog-trigger>
</div>
<sa-command-dialog id="--command-dialog">
    <sa-command>
        <sa-command-input placeholder="Type a command or search..." />
        <sa-command-list>
            <sa-command-empty>No results found.</sa-command-empty>
            <sa-command-group title="Destinations">
                <sa-command-item value="lisbon" keywords="portugal">
                    <sa-icon name="map-pin" />
                    <span>Lisbon</span>
                </sa-command-item>
                <sa-command-item value="kyoto" keywords="japan">
                    <sa-icon name="map-pin" />
                    <span>Kyoto</span>
                </sa-command-item>
                <sa-command-item value="cape-town" keywords="south africa">
                    <sa-icon name="map-pin" />
                    <span>Cape Town</span>
                </sa-command-item>
            </sa-command-group>
            <sa-command-separator />
            <sa-command-group title="Bookings">
                <sa-command-item-link href="#">
                    <sa-icon name="ticket" />
                    <span>Upcoming bookings</span>
                </sa-command-item-link>
                <sa-command-item-link href="#">
                    <sa-icon name="calendar" />
                    <span>Travel calendar</span>
                </sa-command-item-link>
            </sa-command-group>
        </sa-command-list>
    </sa-command>
</sa-command-dialog>
```

*From `Pages/Command/_KeyboardShortcut.cshtml`*

```razor
<div class="flex justify-center">
    <sa-dialog-trigger for="--command-shortcut-dialog" shortcut="mod+k">
        <sa-button variant="ButtonVariant.Outline">
            Search Voyager
        </sa-button>
    </sa-dialog-trigger>
</div>
<p class="text-muted-foreground mt-4 text-center text-sm">
    Press
    <sa-kbd-group>
        <sa-kbd>⌘</sa-kbd>
        <sa-kbd>K</sa-kbd>
    </sa-kbd-group>
    or
    <sa-kbd-group>
        <sa-kbd>Ctrl</sa-kbd>
        <sa-kbd>K</sa-kbd>
    </sa-kbd-group>
    to search Voyager
</p>
<sa-command-dialog id="--command-shortcut-dialog">
    <sa-command id="--command-shortcut-command">
        <sa-command-input placeholder="Type a command or search..." />
        <sa-command-list>
            <sa-command-empty>No results found.</sa-command-empty>
            <sa-command-group title="Suggestions">
                <sa-command-item>
                    <sa-icon name="plane" />
                    <span>Search flights</span>
                </sa-command-item>
                <sa-command-item keywords="accommodation stay">
                    <sa-icon name="bed-double" />
                    <span>Find a hotel</span>
                </sa-command-item>
                <sa-command-item>
                    <sa-icon name="car" />
                    <span>Rent a car</span>
                </sa-command-item>
            </sa-command-group>
            <sa-command-separator />
            <sa-command-group title="Account">
                <sa-command-item shortcut="mod+i">
                    <sa-icon name="luggage" />
                    <span>My trips</span>
                    <sa-command-shortcut />
                </sa-command-item>
                <sa-command-item shortcut="mod+s">
                    <sa-icon name="settings" />
                    <span>Settings</span>
                    <sa-command-shortcut />
                </sa-command-item>
            </sa-command-group>
        </sa-command-list>
    </sa-command>
</sa-command-dialog>
<script>
    (() => {
        const dialog = document.getElementById('--command-shortcut-dialog');
        const command = document.getElementById('--command-shortcut-command');

        // Close the palette once an item runs.
        command.addEventListener('action', () => (dialog.open = false));
    })();
</script>
```

*From `Pages/Command/_Checked.cshtml`*

```razor
<sa-command id="--currency-command" label="Display currency" class="h-auto w-full max-w-sm border shadow-md">
    <sa-command-input placeholder="Search currencies..." />
    <sa-command-list>
        <sa-command-empty>No currency found.</sa-command-empty>
        <sa-command-group title="Display prices in">
            <sa-command-item value="USD" keywords="us dollar united states">
                <span>US dollar</span>
                <span class="text-muted-foreground">USD</span>
            </sa-command-item>
            <sa-command-item value="EUR" keywords="euro europe" checked="true">
                <span>Euro</span>
                <span class="text-muted-foreground">EUR</span>
            </sa-command-item>
            <sa-command-item value="GBP" keywords="pound sterling united kingdom">
                <span>British pound</span>
                <span class="text-muted-foreground">GBP</span>
            </sa-command-item>
            <sa-command-item value="JPY" keywords="yen japan">
                <span>Japanese yen</span>
                <span class="text-muted-foreground">JPY</span>
            </sa-command-item>
            <sa-command-item value="ZAR" keywords="rand south africa">
                <span>South African rand</span>
                <span class="text-muted-foreground">ZAR</span>
            </sa-command-item>
        </sa-command-group>
    </sa-command-list>
</sa-command>
<p class="text-muted-foreground text-sm" id="--currency-output">Prices are shown in EUR.</p>
<script>
    (() => {
        const command = document.getElementById('--currency-command');
        const output = document.getElementById('--currency-output');

        // "action" reports the chosen item's value; move the check mark to that item.
        command.addEventListener('action', (event) => {
            const { value } = event.detail;
            command.querySelectorAll('[data-checked]').forEach((item) => item.removeAttribute('data-checked'));
            command.querySelector(`[value="${value}"]`).setAttribute('data-checked', 'true');
            output.textContent = `Prices are shown in ${value}.`;
        });
    })();
</script>
```
