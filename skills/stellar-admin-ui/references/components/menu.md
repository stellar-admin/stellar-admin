---
component: Menu
tags: [sa-menu, sa-menu-checkbox-item, sa-menu-content, sa-menu-context-trigger, sa-menu-group, sa-menu-item, sa-menu-label, sa-menu-radio-group, sa-menu-radio-item, sa-menu-separator, sa-menu-sub, sa-menu-sub-content, sa-menu-sub-trigger, sa-menu-trigger]
generated: true
---

# Menu

Renders a menu, which pairs a trigger with its content.

## Tags

| Tag | Description |
|-----|-------------|
| `<sa-menu>` | Renders a menu, which pairs a trigger with its content. |
| `<sa-menu-checkbox-item>` | Renders a menu item that can be checked and unchecked. |
| `<sa-menu-content>` | Renders the panel that holds a menu's items. |
| `<sa-menu-context-trigger>` | Renders an area that opens a menu at the pointer when it's right-clicked or long-pressed. |
| `<sa-menu-group>` | Groups related items in a menu. |
| `<sa-menu-item>` | Renders a menu item that performs an action. |
| `<sa-menu-label>` | Renders a label for a section of menu items. |
| `<sa-menu-radio-group>` | Groups `sa-menu-radio-item` elements so that only one can be selected. |
| `<sa-menu-radio-item>` | Renders an option in an `sa-menu-radio-group`. |
| `<sa-menu-separator>` | Renders a line between groups of menu items. |
| `<sa-menu-sub>` | Renders a submenu, which pairs an `sa-menu-sub-trigger` with its `sa-menu-sub-content`. |
| `<sa-menu-sub-content>` | Renders the panel that holds a submenu's items. |
| `<sa-menu-sub-trigger>` | Renders the menu item that opens a submenu. |
| `<sa-menu-trigger>` | Renders the button that opens and closes a menu. |

## Attributes

### `<sa-menu>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `delay` | `int` | — | — |
| `dismissible` | `bool` | `true` | `true`, `false` |
| `loop` | `bool` | `true` | `true`, `false` |
| `modal` | `MenuModal` | `Pointer` | `Pointer`, `Modal`, `NonModal` |
| `presentation` | `MenuPresentation` | `Popover` | `Popover`, `Sheet`, `Auto` |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

> In Razor, enum values are written fully-qualified, e.g. `variant="ButtonVariant.Outline"`.

### `<sa-menu-checkbox-item>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `checked` | `bool` | `false` | `true`, `false` |
| `close-on-select` | `bool` | `false` | `true`, `false` |
| `disabled` | `bool` | `false` | `true`, `false` |
| `inset` | `bool` | `false` | `true`, `false` |
| `label` | `string` | — | — |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

### `<sa-menu-content>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `align` | `MenuAlign` | `Start` | `Start`, `Center`, `End` |
| `align-offset` | `int` | — | — |
| `collision-padding` | `int` | — | — |
| `final-focus` | `string` | — | — |
| `side` | `MenuSide` | `Bottom` | `Top`, `Right`, `Bottom`, `Left` |
| `side-offset` | `int` | — | — |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

### `<sa-menu-context-trigger>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `disabled` | `bool` | `false` | `true`, `false` |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

### `<sa-menu-item>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `as-child` | `bool` | `false` | `true`, `false` |
| `close-on-select` | `bool` | `true` | `true`, `false` |
| `disabled` | `bool` | `false` | `true`, `false` |
| `inset` | `bool` | `false` | `true`, `false` |
| `label` | `string` | — | — |
| `shortcut` | `string` | — | — |
| `value` | `string` | — | — |
| `variant` | `MenuItemVariant` | `Default` | `Default`, `Destructive` |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

### `<sa-menu-label>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `inset` | `bool` | `false` | `true`, `false` |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

### `<sa-menu-radio-group>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `value` | `string` | — | — |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

### `<sa-menu-radio-item>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `close-on-select` | `bool` | `false` | `true`, `false` |
| `disabled` | `bool` | `false` | `true`, `false` |
| `label` | `string` | — | — |
| `value` | `string` | — | — |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

### `<sa-menu-sub>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `delay` | `int` | — | — |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

### `<sa-menu-sub-content>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `align` | `MenuAlign` | `Start` | `Start`, `Center`, `End` |
| `side` | `MenuSide` | `Right` | `Top`, `Right`, `Bottom`, `Left` |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

### `<sa-menu-sub-trigger>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `inset` | `bool` | `false` | `true`, `false` |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

### `<sa-menu-trigger>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `disabled` | `bool` | `false` | `true`, `false` |
| `for` | `string` | — | — |
| `shortcut` | `string` | — | — |
| `size` | `ButtonSize` | `Default` | `Default`, `ExtraSmall`, `Small`, `Large`, `Icon`, `IconExtraSmall`, `IconSmall`, `IconLarge` |
| `variant` | `ButtonVariant` | `Outline` | `Default`, `Destructive`, `Outline`, `Secondary`, `Ghost`, `Link`, `OutlineDestructive` |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

## Examples

*From `Pages/Menu/_Intro.cshtml`*

```razor
<sa-menu>
    <sa-menu-trigger variant="ButtonVariant.Outline">
        <sa-icon name="circle-user-round" class="text-muted-foreground"/>
        Ibn Battuta
    </sa-menu-trigger>
    <sa-menu-content class="w-56">
        <sa-menu-label>My Account</sa-menu-label>
        <sa-menu-separator/>
        <sa-menu-group>
            <sa-menu-item shortcut="mod+shift+p">
                <sa-icon name="user"/>
                Profile
            </sa-menu-item>
            <sa-menu-item shortcut="mod+b">
                <sa-icon name="luggage"/>
                My Bookings
            </sa-menu-item>
            <sa-menu-item shortcut="mod+,">
                <sa-icon name="settings"/>
                Settings
            </sa-menu-item>
        </sa-menu-group>
        <sa-menu-separator/>
        <sa-menu-item variant="MenuItemVariant.Destructive" shortcut="mod+shift+q">
            <sa-icon name="log-out"/>
            Log out
        </sa-menu-item>
    </sa-menu-content>
</sa-menu>
```

*From `Pages/Menu/_Links.cshtml`*

```razor
<sa-menu>
    <sa-menu-trigger variant="ButtonVariant.Outline">
        <sa-icon name="compass" class="text-muted-foreground"/>
        Quick Links
    </sa-menu-trigger>
    <sa-menu-content class="w-56">
        <sa-menu-label>Navigate</sa-menu-label>
        <sa-menu-separator/>
        <sa-menu-group>
            <!-- Link to a Razor Page with a route value -->
            <sa-menu-item as-child="true">
                <a asp-page="/Booking/Details" asp-route-id="TRP-4821">
                    <sa-icon name="luggage"/>
                    View Booking
                </a>
            </sa-menu-item>
            <!-- Link to an MVC controller action -->
            <sa-menu-item as-child="true">
                <a asp-controller="Search" asp-action="Index">
                    <sa-icon name="search"/>
                    Search Trips
                </a>
            </sa-menu-item>
            <sa-menu-item as-child="true">
                <a asp-controller="User" asp-action="Profile">
                    <sa-icon name="circle-user-round"/>
                    My Profile
                </a>
            </sa-menu-item>
        </sa-menu-group>
        <sa-menu-separator/>
        <!-- External link via a raw href -->
        <sa-menu-item as-child="true">
            <a href="https://help.voyager.travel" target="_blank" rel="noopener noreferrer">
                <sa-icon name="life-buoy"/>
                Help Center
                <sa-icon name="external-link" class="ml-auto size-4"/>
            </a>
        </sa-menu-item>
    </sa-menu-content>
</sa-menu>
```

*From `Pages/Menu/_ActionEvents.cshtml`*

```razor
<sa-stack gap="StackGap.Small" align="StackAlign.Center">
    <sa-menu id="--trip-actions">
        <sa-menu-trigger variant="ButtonVariant.Outline">
            <sa-icon name="ellipsis" class="text-muted-foreground"/>
            Trip Actions
        </sa-menu-trigger>
        <sa-menu-content class="w-56">
            <sa-menu-label>Trip #TRV-987</sa-menu-label>
            <sa-menu-separator/>
            <sa-menu-item value="copy-link">
                <sa-icon name="link"/>
                Copy Trip Link
            </sa-menu-item>
            <sa-menu-item value="duplicate">
                <sa-icon name="copy"/>
                Duplicate Trip
            </sa-menu-item>
            <sa-menu-item value="print">
                <sa-icon name="printer"/>
                Print Itinerary
            </sa-menu-item>
        </sa-menu-content>
    </sa-menu>
    <p class="text-muted-foreground text-sm" id="--trip-action-output">
        Choose an action from the menu.
    </p>
</sa-stack>
<script>
    (() => {
        const messages = {
            'copy-link': 'Trip link copied to clipboard',
            duplicate: 'Trip duplicated',
            print: 'Sending itinerary to the printer...',
        };

        // The menu raises "action" with the chosen item's value, for the mouse and the
        // keyboard alike, and closes once the listener has run.
        document.getElementById('--trip-actions').addEventListener('action', (event) => {
            document.getElementById('--trip-action-output').textContent = messages[event.detail.value];
        });
    })();
</script>
```

*From `Pages/Menu/_Submenu.cshtml`*

```razor
<sa-menu>
    <sa-menu-trigger variant="ButtonVariant.Outline">
        <sa-icon name="ellipsis" class="text-muted-foreground"/>
        Trip Actions
    </sa-menu-trigger>
    <sa-menu-content class="w-56">
        <sa-menu-item>
            <sa-icon name="ticket"/>
            View Tickets
        </sa-menu-item>
        <sa-menu-item>
            <sa-icon name="calendar-plus"/>
            Add to Calendar
        </sa-menu-item>
        <sa-menu-separator/>
        <sa-menu-sub>
            <sa-menu-sub-trigger>
                <sa-icon name="map-pin"/>
                Add Destination
            </sa-menu-sub-trigger>
            <sa-menu-sub-content class="w-44">
                <sa-menu-item>Paris</sa-menu-item>
                <sa-menu-item>Bangkok</sa-menu-item>
                <sa-menu-item>Kyoto</sa-menu-item>
                <sa-menu-item>Cape Town</sa-menu-item>
            </sa-menu-sub-content>
        </sa-menu-sub>
        <sa-menu-separator/>
        <sa-menu-item variant="MenuItemVariant.Destructive">
            <sa-icon name="trash"/>
            Cancel Trip
        </sa-menu-item>
    </sa-menu-content>
</sa-menu>
```

*From `Pages/Menu/_TriggersOutside.cshtml`*

```razor
<sa-item-group>
    @foreach (var (id, trip) in new[] { ("TRV-101", "Lisbon city break"), ("TRV-102", "Kyoto in autumn"), ("TRV-103", "Patagonia trek") })
    {
        <sa-item variant="ItemVariant.Outline" size="ItemSize.Small">
            <sa-item-content>
                <sa-item-title>@trip</sa-item-title>
                <sa-item-description>Booking @id</sa-item-description>
            </sa-item-content>
            <sa-item-actions>
                <!-- Each row's trigger opens the one menu below, named by its id -->
                <sa-menu-trigger for="--booking-actions" variant="ButtonVariant.Ghost" size="ButtonSize.IconSmall"
                                 aria-label="Actions for @id" data-booking="@id">
                    <sa-icon name="ellipsis"/>
                </sa-menu-trigger>
            </sa-item-actions>
        </sa-item>
    }
</sa-item-group>
<sa-menu id="--booking-actions">
    <sa-menu-content align="MenuAlign.End" class="w-48">
        <sa-menu-label id="--booking-actions-label">Booking</sa-menu-label>
        <sa-menu-separator/>
        <sa-menu-item value="Viewing">View Booking</sa-menu-item>
        <sa-menu-item value="Rebooking">Change Dates</sa-menu-item>
        <sa-menu-item value="Cancelling" variant="MenuItemVariant.Destructive">Cancel Booking</sa-menu-item>
    </sa-menu-content>
</sa-menu>
<p class="text-muted-foreground mt-3 text-sm" id="--booking-actions-output">Choose an action for a booking.</p>
<script>
    (() => {
        const menu = document.getElementById('--booking-actions');
        const bookingOf = (event) => event.detail.event?.target.closest('[data-booking]')?.dataset.booking;
        let booking;

        // The trigger that opened the menu tells which booking the actions are for
        menu.addEventListener('openchange', (event) => {
            if (event.detail.value) {
                booking = bookingOf(event) ?? booking;
                document.getElementById('--booking-actions-label').textContent = 'Booking ' + booking;
            }
        });
        menu.addEventListener('action', (event) => {
            document.getElementById('--booking-actions-output').textContent = event.detail.value + ' ' + booking + '.';
        });
    })();
</script>
```

*From `Pages/Menu/_ContextMenu.cshtml`*

```razor
<sa-menu id="--itinerary-menu">
    <sa-menu-context-trigger class="flex h-36 w-72 items-center justify-center rounded-lg border border-dashed text-sm">
        Right-click or long-press the itinerary
    </sa-menu-context-trigger>
    <sa-menu-content class="w-52">
        <sa-menu-item value="Added a stop" shortcut="mod+n">Add Stop</sa-menu-item>
        <sa-menu-item value="Duplicated the day" shortcut="mod+d">Duplicate Day</sa-menu-item>
        <sa-menu-item value="Printed" shortcut="mod+p">Print Itinerary</sa-menu-item>
        <sa-menu-separator/>
        <sa-menu-checkbox-item checked="true">Show Travel Times</sa-menu-checkbox-item>
        <sa-menu-separator/>
        <sa-menu-item value="Cleared the day" variant="MenuItemVariant.Destructive">Clear Day</sa-menu-item>
    </sa-menu-content>
</sa-menu>
<p class="text-muted-foreground mt-3 text-sm" id="--itinerary-output">Nothing chosen yet.</p>
<script>
    document.getElementById('--itinerary-menu').addEventListener('action', (event) => {
        document.getElementById('--itinerary-output').textContent = event.detail.value + '.';
    });
</script>
```
