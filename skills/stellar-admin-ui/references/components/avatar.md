---
component: Avatar
tags: [sa-avatar, sa-avatar-badge, sa-avatar-group, sa-avatar-group-count]
generated: true
---

# Avatar

Renders a user's image, or their initials when there's no image or while it loads or fails.

## Tags

| Tag | Description |
|-----|-------------|
| `<sa-avatar>` | Renders a user's image, or their initials when there's no image or while it loads or fails. |
| `<sa-avatar-badge>` | Renders a small badge on the corner of an avatar, such as a status indicator or icon. |
| `<sa-avatar-group>` | Renders a set of avatars as an overlapping stack. |
| `<sa-avatar-group-count>` | Renders the number of avatars that an avatar group doesn't show, at the end of the group. |

## Attributes

### `<sa-avatar>`

| Attribute | Type | Default | Values |
|-----------|------|---------|--------|
| `fallback-delay` | `int` | `null` | — |
| `initials` | `string` | — | — |
| `name` | `string` | — | — |
| `size` | `AvatarSize` | `Default` | `Default`, `Small`, `Large` |
| `src` | `string` | `null` | — |
| `class` | `string` | — | Extra Tailwind utilities; merged last, so it overrides defaults. |

> In Razor, enum values are written fully-qualified, e.g. `variant="ButtonVariant.Outline"`.

## Examples

*From `Pages/Avatar/_Intro.cshtml`*

```razor
<sa-avatar src="/avatars/avatar-1.jpg"/>
<sa-avatar-group>
    <sa-avatar src="/avatars/avatar-1.jpg"/>
    <sa-avatar src="/avatars/avatar-2.jpg"/>
    <sa-avatar src="/avatars/avatar-3.jpg"/>
</sa-avatar-group>
```

*From `Pages/Avatar/_Fallback.cshtml`*

```razor
<sa-avatar src="/avatars/missing.jpg" name="Ada Lovelace"/>
<sa-avatar src="/avatars/missing.jpg" initials="IB"/>
<sa-avatar src="/avatars/avatar-1.jpg" name="Priya Raman" fallback-delay="300"/>
```

*From `Pages/Avatar/_Badge.cshtml`*

```razor
<div class="flex flex-wrap items-center gap-2">
    <sa-avatar src="/avatars/avatar-2.jpg" size="AvatarSize.Small">
        <sa-avatar-badge/>
    </sa-avatar>
    <sa-avatar src="/avatars/avatar-2.jpg">
        <sa-avatar-badge/>
    </sa-avatar>
    <sa-avatar src="/avatars/avatar-2.jpg" size="AvatarSize.Large">
        <sa-avatar-badge/>
    </sa-avatar>
</div>
<div class="flex flex-wrap items-center gap-2">
    <sa-avatar initials="IB" size="AvatarSize.Small">
        <sa-avatar-badge/>
    </sa-avatar>
    <sa-avatar initials="IB">
        <sa-avatar-badge/>
    </sa-avatar>
    <sa-avatar initials="IB" size="AvatarSize.Large">
        <sa-avatar-badge/>
    </sa-avatar>
</div>
```

*From `Pages/Avatar/_Group.cshtml`*

```razor
<sa-avatar-group>
    <sa-avatar src="/avatars/avatar-1.jpg" size="AvatarSize.Small"/>
    <sa-avatar src="/avatars/avatar-2.jpg" size="AvatarSize.Small"/>
    <sa-avatar src="/avatars/avatar-3.jpg" size="AvatarSize.Small"/>
</sa-avatar-group>
<sa-avatar-group>
    <sa-avatar src="/avatars/avatar-1.jpg"/>
    <sa-avatar src="/avatars/avatar-2.jpg"/>
    <sa-avatar src="/avatars/avatar-3.jpg"/>
</sa-avatar-group>
<sa-avatar-group>
    <sa-avatar src="/avatars/avatar-1.jpg" size="AvatarSize.Large"/>
    <sa-avatar src="/avatars/avatar-2.jpg" size="AvatarSize.Large"/>
    <sa-avatar src="/avatars/avatar-3.jpg" size="AvatarSize.Large"/>
</sa-avatar-group>
```
