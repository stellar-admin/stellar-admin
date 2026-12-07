import { test } from "node:test";
import assert from "node:assert/strict";
import { mkdtempSync, mkdirSync, writeFileSync, rmSync, symlinkSync } from "node:fs";
import { tmpdir } from "node:os";
import { dirname, join } from "node:path";
import { check, isInsideRelative } from "./check.mjs";

function fixture(run) {
  const repoRoot = mkdtempSync(join(tmpdir(), "consumer-skills-"));
  const root = join(repoRoot, "skills");
  const write = (path, text) => {
    const file = join(root, path);
    mkdirSync(dirname(file), { recursive: true });
    writeFileSync(file, text);
  };
  const writeRepo = (path, text) => {
    const file = join(repoRoot, path);
    mkdirSync(dirname(file), { recursive: true });
    writeFileSync(file, text);
  };
  write(
    "sample/SKILL.md",
    "---\nname: sample\ndescription: >-\n  A multiline\n  description.\n---\n# Sample\n[Guide](references/guide.md#setup-1)\n",
  );
  write("sample/LICENSE", "MIT License");
  write(
    "sample/references/guide.md",
    "# Setup\n# Setup\n[Home][home]\n\n[home]: ../SKILL.md#sample\n\n```md\n[Not a link](missing.md)\n# Not a heading\n```\n",
  );
  try {
    run({ repoRoot, root, write, writeRepo, verify: () => check(root) });
  } finally {
    rmSync(repoRoot, { recursive: true, force: true });
  }
}

test("valid bundle supports folded YAML, duplicate headings and reference links while ignoring code blocks", () => {
  fixture(({ verify }) => assert.deepEqual(verify(), { errors: [], skills: 1, documents: 2 }));
});

test("isInsideRelative catches POSIX and Windows parent escapes", () => {
  assert.equal(isInsideRelative("", "/"), true);
  assert.equal(isInsideRelative("references/guide.md", "/"), true);
  assert.equal(isInsideRelative("references\\guide.md", "\\"), true);
  assert.equal(isInsideRelative("..guide.md", "/"), true);
  assert.equal(isInsideRelative("..guide.md", "\\"), true);
  assert.equal(isInsideRelative("..", "/"), false);
  assert.equal(isInsideRelative("..", "\\"), false);
  assert.equal(isInsideRelative("../other", "/"), false);
  assert.equal(isInsideRelative("..\\other", "\\"), false);
  assert.equal(isInsideRelative("/abs/path", "/"), false);
  assert.equal(isInsideRelative("D:\\other\\file.md", "\\"), false);
});

test("rejects malformed YAML and missing descriptions", () => {
  fixture(({ write, verify }) => {
    write("sample/SKILL.md", "---\nname: sample\nname: duplicate\n---\n");
    assert.match(verify().errors.join("\n"), /invalid YAML/);
    write("sample/SKILL.md", "---\nname: sample\ndescription: []\n---\n");
    assert.match(verify().errors.join("\n"), /description must be a nonempty string/);
  });
});

test("enforces description length limit of 1024 characters", () => {
  fixture(({ write, verify }) => {
    write(
      "sample/SKILL.md",
      `---\nname: sample\ndescription: "${"a".repeat(1024)}"\n---\n# Sample\n[Guide](references/guide.md)\n`,
    );
    assert.deepEqual(verify().errors, []);
    write(
      "sample/SKILL.md",
      `---\nname: sample\ndescription: "${"a".repeat(1025)}"\n---\n# Sample\n[Guide](references/guide.md)\n`,
    );
    assert.match(verify().errors.join("\n"), /description must be at most 1024 characters/);
  });
});

test("rejects missing entry metadata and mismatched names", () => {
  fixture(({ write, verify }) => {
    write("sample/SKILL.md", "# No frontmatter");
    assert.match(verify().errors.join("\n"), /missing YAML/);
    write("sample/SKILL.md", "---\nname: different\ndescription: Sample\n---\n");
    assert.match(verify().errors.join("\n"), /name must match/);
  });
});

test("rejects metadata.internal: true on consumer skills", () => {
  fixture(({ write, verify }) => {
    write(
      "sample/SKILL.md",
      "---\nname: sample\ndescription: Sample\nmetadata:\n  internal: true\n---\n# Sample\n[Guide](references/guide.md)\n",
    );
    assert.match(verify().errors.join("\n"), /consumer skill must not set metadata\.internal: true/);
  });
});

test("rejects subdirectories under skills/ that lack SKILL.md", () => {
  fixture(({ write, verify }) => {
    write("unfinished/references/notes.md", "# Draft\n");
    assert.match(verify().errors.join("\n"), /unfinished: missing SKILL\.md/);
  });
});

test("rejects missing license and references", () => {
  fixture(({ root, verify }) => {
    rmSync(join(root, "sample/LICENSE"));
    rmSync(join(root, "sample/references"), { recursive: true });
    const errors = verify().errors.join("\n");
    assert.match(errors, /missing nonempty license/);
    assert.match(errors, /missing bundled Markdown references/);
  });
});

test("rejects missing link targets and heading anchors", () => {
  fixture(({ write, verify }) => {
    write(
      "sample/references/guide.md",
      "# Setup\n[Missing](no.md)\n[Anchor](../SKILL.md#absent)\n[Code heading](#not-a-heading)\n```\n# Not a heading\n```\n",
    );
    const errors = verify().errors.join("\n");
    assert.match(errors, /missing link target: no.md/);
    assert.match(errors, /missing heading anchor: ..\/SKILL.md#absent/);
    assert.match(errors, /missing heading anchor: #not-a-heading/);
  });
});

test("rejects cross-skill and encoded path escapes even when the target exists", () => {
  fixture(({ write, verify }) => {
    write(
      "other/SKILL.md",
      "---\nname: other\ndescription: Other skill.\n---\n# Other\n[Notes](references/notes.md)\n",
    );
    write("other/LICENSE", "MIT License");
    write("other/references/notes.md", "# Notes\n");
    write(
      "sample/references/guide.md",
      "[External dependency](../../other/references/notes.md)\n[Encoded](%2e%2e/%2e%2e/other/references/notes.md)",
    );
    assert.equal(verify().errors.filter((error) => error.includes("link escapes")).length, 2);
  });
});

test("rejects orphan reference files while allowing transitively linked references", () => {
  fixture(({ write, verify }) => {
    write(
      "sample/references/guide.md",
      "# Setup\n# Setup\n[Detail](nested/detail.md)\n",
    );
    write("sample/references/nested/detail.md", "# Detail\n");
    assert.deepEqual(verify().errors, []);

    write("sample/references/orphan.md", "# Orphan\n[Cycle](cycle.md)\n");
    write("sample/references/cycle.md", "# Cycle\n[Back](orphan.md)\n");
    const errors = verify().errors.join("\n");
    assert.match(errors, /orphan\.md: orphan reference not reachable from SKILL\.md/);
    assert.match(errors, /cycle\.md: orphan reference not reachable from SKILL\.md/);
  });
});

test("validates relative links and heading anchors in skills/README.md", () => {
  fixture(({ write, writeRepo, verify }) => {
    writeRepo("docs/guide.md", "# Guide\n## Details\n");
    write(
      "README.md",
      "# Skills\n[Sample](sample/SKILL.md#sample)\n[Docs](../docs/guide.md#details)\n[External](https://example.com)\n",
    );
    assert.deepEqual(verify(), { errors: [], skills: 1, documents: 3 });

    write(
      "README.md",
      "# Skills\n[Missing](missing/SKILL.md)\n[Bad anchor](sample/SKILL.md#nope)\n[Escape](../../outside.md)\n",
    );
    const errors = verify().errors.join("\n");
    assert.match(errors, /README\.md: missing link target: missing\/SKILL\.md/);
    assert.match(errors, /README\.md: missing heading anchor: sample\/SKILL\.md#nope/);
    assert.match(errors, /README\.md: link escapes the repository: \.\.\/\.\.\/outside\.md/);
  });
});

test("validates that development skills under .agents/skills set metadata.internal: true", () => {
  fixture(({ writeRepo, verify }) => {
    writeRepo(
      ".agents/skills/dev-good/SKILL.md",
      "---\nname: dev-good\ndescription: Internal dev skill.\nmetadata:\n  internal: true\n---\n# Dev\n",
    );
    assert.deepEqual(verify().errors, []);

    writeRepo(
      ".agents/skills/dev-missing-flag/SKILL.md",
      "---\nname: dev-missing-flag\ndescription: Missing internal flag.\n---\n# Dev\n",
    );
    writeRepo(".agents/skills/dev-no-entry/notes.md", "# Notes\n");
    const errors = verify().errors.join("\n");
    assert.match(
      errors,
      /\.agents[/\\]skills[/\\]dev-missing-flag[/\\]SKILL\.md: development skill must set metadata\.internal: true/,
    );
    assert.match(errors, /\.agents[/\\]skills[/\\]dev-no-entry: missing SKILL\.md/);
  });
});

test("rejects symlinked bundle dependencies without walking directory cycles", () => {
  fixture(({ root, verify }) => {
    symlinkSync(join(root, "sample"), join(root, "sample/references/loop"));
    assert.match(verify().errors.join("\n"), /symlinks are not supported/);
  });
});

test("fails rather than succeeding when no skills are discovered", () => {
  fixture(({ root, verify }) => {
    rmSync(join(root, "sample/SKILL.md"));
    assert.match(verify().errors.join("\n"), /No installable consumer skills/);
  });
});
