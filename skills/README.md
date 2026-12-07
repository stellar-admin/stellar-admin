# StellarAdmin consumer skills

StellarAdmin has two products, each with its own consumer skills, plus a theme skill shared by both:

| Product | Skill directory | Status |
| --- | --- | --- |
| StellarAdmin.UI — UI library for ASP.NET Core MVC and Razor Pages | [stellar-admin-ui](stellar-admin-ui/SKILL.md) | Available: setup, components, forms, layout, and theming. |
| Themes — theme files of CSS variables, for either product | [stellar-admin-theme](stellar-admin-theme/SKILL.md) | Available: writing a theme from a description or brand colours, the theme variable reference, worked examples, and theme builder links. |
| StellarAdmin — integrated admin panel | [stellar-admin-setup](stellar-admin-setup/SKILL.md) | Available: installing the admin panel (packages, registration, routes, protection, theme) and checking that it works. |
| StellarAdmin — integrated admin panel | [stellar-admin](stellar-admin/SKILL.md) | Available: resources, index pages, cards, switchable data layouts, columns, forms, inline editing, fields, editors, relationships, view pages, widgets, sidebar, authorization, customization, and configuration problems. |

## Install the skills

With Node.js/npm and Git available, run this from your application's project directory:

```bash
npx skills add stellar-admin/stellar-admin
```

The installer lists the four skills above. Choose the ones for the product you use, then your agent. Installation is project-scoped by default.

To target a specific agent, append `--agent claude-code`, `--agent codex`, or another supported agent identifier. Add `--global` only if you want the skills available across projects. See [Vercel's installer documentation](https://github.com/vercel-labs/skills#readme) for supported agents and options.

This installs agent guidance and its bundled references. Install and configure the NuGet packages separately: the [UI setup guide](stellar-admin-ui/references/setup.md) covers StellarAdmin.UI, and the stellar-admin-setup skill installs the admin panel.

## Install the UI skill

To install one skill without choosing in the installer, name it with `--skill`:

```bash
npx skills add stellar-admin/stellar-admin --skill stellar-admin-ui
```

## Install the theme skill

The theme skill creates and changes themes: ask for a look ("warm, editorial, dense, green accent") or invoke it by name. Install it the same way, alongside the UI skill or on its own:

```bash
npx skills add stellar-admin/stellar-admin --skill stellar-admin-theme
```

## Install the admin panel skills

Install both admin panel skills to add StellarAdmin to an application and build with it:

```bash
npx skills add stellar-admin/stellar-admin --skill stellar-admin-setup
npx skills add stellar-admin/stellar-admin --skill stellar-admin
```

`stellar-admin-setup` is needed only while installing. `stellar-admin` covers day-to-day work. Pages that use `sa-*` components directly, such as host pages and view overrides, also benefit from the UI skill.

## Install from a local checkout

For an unpublished local checkout of this repository, pass its path instead of the GitHub source. Append `--skill <name>` to install a single skill without choosing in the installer:

```bash
npx skills add /path/to/stellar-admin
npx skills add /path/to/stellar-admin --skill stellar-admin-ui
```

## Version compatibility

The skills are maintained alongside StellarAdmin. Their references follow the repository's default branch and may include changes newer than your installed NuGet package. Each skill includes its own `## Version compatibility` section instructing the agent to check your installed version before applying API examples. For an example, see the [UI skill's version compatibility guidance](stellar-admin-ui/SKILL.md#version-compatibility), which travels with the installed references.

The installer does not select guidance based on your installed NuGet version or update your packages.

## Layout and maintenance

Each skill keeps its own `SKILL.md`, license, and supporting references inside its directory. Applications customizing admin panel markup can also use the UI skill. Admin panel guidance does not duplicate the UI library reference.

These are consumer skills for applications using StellarAdmin. Repository development skills live separately in `.agents/skills/` and are marked `metadata.internal: true`, so the installer doesn't offer them. Mark any new development skill the same way. See the [maintenance guide](../docs/repos/skills.md) for generation and ownership.
