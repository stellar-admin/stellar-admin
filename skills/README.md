# StellarAdmin consumer skills

StellarAdmin has two products, each with its own consumer skills, plus a theme skill shared by both:

| Product | Skill directory | Status |
| --- | --- | --- |
| StellarAdmin.UI — UI library for ASP.NET Core MVC and Razor Pages | [stellar-admin-ui](stellar-admin-ui/SKILL.md) | Available: setup, components, forms, layout, and theming. |
| Themes — theme variable files for either product | [stellar-admin-theme](stellar-admin-theme/SKILL.md) | Available: writing a theme from a description or brand colours, the theme variable reference, worked examples, and theme builder links. |
| StellarAdmin — integrated admin panel | [stellar-admin-setup](stellar-admin-setup/SKILL.md) | Available: installing the admin panel (packages, registration, routes, protection, theme) and checking that it works. |
| StellarAdmin — integrated admin panel | [stellar-admin](stellar-admin/SKILL.md) | Available: resources, index pages, cards, switchable data layouts, columns, forms, inline editing, fields, editors, relationships, view pages, actions, widgets, sidebar, authorization, MCP server, customization, and configuration problems. |

## Install the skills

With Node.js/npm and Git available, run this from your application's project directory:

```bash
npx skills add stellar-admin/skills
```

The installer lists the four skills above. Choose the ones for the product you use, then your agent. Installation is project-scoped by default.

To target a specific agent, append `--agent claude-code`, `--agent codex`, or another supported agent identifier. Add `--global` only if you want the skills available across projects. See [Vercel's installer documentation](https://github.com/vercel-labs/skills#readme) for supported agents and options.

This installs agent guidance and its bundled references. Install and configure the NuGet packages separately: the [UI setup guide](stellar-admin-ui/references/setup.md) covers StellarAdmin.UI, and the stellar-admin-setup skill installs the admin panel.

## Install the UI skill

To install one skill without choosing in the installer, name it with `--skill`:

```bash
npx skills add stellar-admin/skills --skill stellar-admin-ui
```

## Install the theme skill

The theme skill creates and changes themes: ask for a look ("warm, editorial, dense, green accent") or invoke it by name. Install it the same way, alongside the UI skill or on its own:

```bash
npx skills add stellar-admin/skills --skill stellar-admin-theme
```

## Install the admin panel skills

Install both admin panel skills to add StellarAdmin to an application and build with it:

```bash
npx skills add stellar-admin/skills --skill stellar-admin-setup
npx skills add stellar-admin/skills --skill stellar-admin
```

`stellar-admin-setup` is needed only while installing. `stellar-admin` covers day-to-day work. Pages that use `sa-*` components directly, such as host pages and view overrides, also benefit from the UI skill.

## Install a specific version

Published skills are tagged with the matching NuGet release (`v<version>`), including prereleases. Pin a release by appending `#v<version>`:

```bash
npx skills add stellar-admin/skills#v0.107.0
```

## Install from a local checkout

Consumer skills in the product repository (`stellar-admin/stellar-admin`) set `metadata.internal: true` so `npx skills add stellar-admin/stellar-admin` does not install unreleased work. To test unreleased skills from a local checkout of the product repository, set `INSTALL_INTERNAL_SKILLS=1` and pass its path instead of the GitHub source:

```bash
INSTALL_INTERNAL_SKILLS=1 npx skills add /path/to/stellar-admin
INSTALL_INTERNAL_SKILLS=1 npx skills add /path/to/stellar-admin --skill stellar-admin-ui
```

## Version compatibility

Published skills live in `stellar-admin/skills`. Its `master` branch tracks the latest stable NuGet release, and every published NuGet release (including prereleases) gets a matching `v<version>` tag. Each skill includes a `## Version compatibility` section instructing the agent to check your installed NuGet version before applying API examples. For an example, see the [UI skill's version compatibility guidance](stellar-admin-ui/SKILL.md#version-compatibility), which travels with the installed references.

The installer does not select guidance based on your installed NuGet version or update your packages.

## Layout and maintenance

Each skill keeps its own `SKILL.md`, license, and supporting references inside its directory. Applications customizing admin panel markup can also use the UI skill. Admin panel guidance does not duplicate the UI library reference.

These consumer skills are authored under `skills/` in `stellar-admin/stellar-admin` with `metadata.internal: true` and published to `stellar-admin/skills` (with `internal` stripped) by the release workflow. Repository development skills live separately in `.agents/skills/` and also set `metadata.internal: true`, so the installer never offers them. See the [maintenance guide](../docs/repos/skills.md) for generation, validation, and release syncing.
