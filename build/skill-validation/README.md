# Consumer skill validation

Run from the product repository root:

```bash
npm ci --prefix build/skill-validation --ignore-scripts --no-audit --no-fund
npm test --prefix build/skill-validation
npm run check --prefix build/skill-validation
```

CI runs these commands on every pull request and push to master. Dependencies are pinned in `package-lock.json`. The checker performs no network requests. The separate `stellar skills check` drift check still verifies generated component references.

Each immediate directory under `skills/` is expected to be an installable bundle containing `SKILL.md`. Any subdirectory under `skills/` that lacks `SKILL.md` fails validation, and the check fails if no installable skills are found.

Validation requires YAML frontmatter with a nonempty name and description (at most 1024 characters), a lowercase hyphenated name matching the directory, a nonempty license, and bundled Markdown references. Consumer skills must not set `metadata.internal: true`. All Markdown files in each bundle are checked for local link/image targets and Markdown heading anchors, including reference-style links, same-file anchors and duplicate headings, and every `.md` file under `references/` must be reachable by traversing relative Markdown links from `SKILL.md`. Code examples are excluded. Local targets must stay inside the bundle using platform-aware path checks, and symlinks are rejected to keep installations self-contained and portable.

When `skills/README.md` is present, its relative Markdown links and heading anchors are validated against the repository root. When `.agents/skills/` is present relative to the repository root, every subdirectory there must contain a `SKILL.md` whose YAML frontmatter sets `metadata.internal: true` so `npx skills add` never offers repository development skills to consumers.

External URLs are not fetched. The checker validates Markdown headings rather than custom HTML anchors, and only Markdown links/images, not arbitrary paths in prose or executable examples. Installation and agent behavior remain manual checks when packaging or setup instructions change. This tool does not install skills or invoke agents.
