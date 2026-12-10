import { existsSync, readdirSync, readFileSync, realpathSync, statSync } from "node:fs";
import { dirname, isAbsolute, join, relative, resolve, sep } from "node:path";
import { fileURLToPath } from "node:url";
import MarkdownIt from "markdown-it";
import GithubSlugger from "github-slugger";
import { parseDocument } from "yaml";

const markdown = new MarkdownIt();
const defaultRoot = resolve(dirname(fileURLToPath(import.meta.url)), "../../skills");

export function isInsideRelative(rel, separator = sep) {
  return (
    rel !== ".." &&
    !rel.startsWith(`..${separator}`) &&
    !rel.startsWith("../") &&
    !isAbsolute(rel) &&
    !/^[a-zA-Z]:[\\/]/.test(rel)
  );
}

export const inside = (root, path) => isInsideRelative(relative(root, path));

function body(text) {
  return text.replace(/^\uFEFF/, "").replace(/^---\r?\n[\s\S]*?\r?\n---(?:\r?\n|$)/, "");
}

function anchors(text) {
  const slugger = new GithubSlugger();
  const tokens = markdown.parse(body(text), {});
  const result = new Set();
  for (let i = 0; i < tokens.length; i++) {
    if (tokens[i].type !== "heading_open") continue;
    const title = (tokens[i + 1].children ?? [])
      .map((token) => (["text", "code_inline", "image"].includes(token.type) ? token.content : ""))
      .join("");
    result.add(slugger.slug(title));
  }
  return result;
}

function parseFrontmatter(file, fail) {
  const text = readFileSync(file, "utf8").replace(/^\uFEFF/, "");
  const frontmatter = text.match(/^---\r?\n([\s\S]*?)\r?\n---(?:\r?\n|$)/);
  if (!frontmatter) {
    fail(file, "missing YAML frontmatter");
    return { ok: false, data: null };
  }
  const yaml = parseDocument(frontmatter[1]);
  for (const error of yaml.errors) fail(file, `invalid YAML: ${error.message}`);
  return yaml.errors.length ? { ok: false, data: null } : { ok: true, data: yaml.toJSON() };
}

function checkLinks(file, boundaryRoot, scope, fail) {
  const targets = new Set();
  const tokens = markdown.parse(body(readFileSync(file, "utf8")), {});
  const visit = (tokens) => {
    for (const token of tokens) {
      const url =
        token.type === "link_open"
          ? token.attrGet("href")
          : token.type === "image"
            ? token.attrGet("src")
            : null;
      if (url !== null && !/^(?:[a-z][a-z0-9+.-]*:|\/\/)/i.test(url)) {
        try {
          const hash = url.indexOf("#");
          const path = decodeURIComponent((hash < 0 ? url : url.slice(0, hash)).split("?")[0]);
          const fragment = hash < 0 ? "" : decodeURIComponent(url.slice(hash + 1));
          const target = path ? resolve(dirname(file), path) : file;
          if (!inside(boundaryRoot, target)) fail(file, `link escapes ${scope}: ${url}`);
          else if (!existsSync(target)) fail(file, `missing link target: ${url}`);
          else {
            const realTarget = realpathSync(target);
            if (!inside(boundaryRoot, realTarget))
              fail(file, `link resolves outside ${scope}: ${url}`);
            else {
              if (token.type === "link_open" && realTarget.endsWith(".md")) {
                targets.add(realTarget);
              }
              if (
                fragment &&
                target.endsWith(".md") &&
                !anchors(readFileSync(target, "utf8")).has(fragment)
              ) {
                fail(file, `missing heading anchor: ${url}`);
              }
            }
          }
        } catch (error) {
          fail(file, `invalid local link ${url}: ${error.message}`);
        }
      }
      if (token.children) visit(token.children);
    }
  };
  visit(tokens);
  return targets;
}

export function check(skillsRoot = defaultRoot, options = {}) {
  const errors = [];
  let skills = 0;
  let documents = 0;
  const names = new Set();
  const published = options.published ?? false;
  const repoRoot = options.repoRoot ?? resolve(skillsRoot, "..");
  const fail = (file, message) => errors.push(`${relative(skillsRoot, file)}: ${message}`);
  const failRepo = (file, message) => errors.push(`${relative(repoRoot, file)}: ${message}`);
  for (const entry of readdirSync(skillsRoot, { withFileTypes: true })) {
    const directory = join(skillsRoot, entry.name);
    if (entry.isSymbolicLink()) {
      fail(directory, "symlinks are not supported in skill bundles");
      continue;
    }
    if (!entry.isDirectory()) continue;
    const entryPoint = join(directory, "SKILL.md");
    if (!existsSync(entryPoint)) {
      fail(directory, "missing SKILL.md");
      continue;
    }
    skills++;
    const root = realpathSync(directory);
    const files = [];
    function walk(path) {
      if (!inside(root, realpathSync(path))) {
        fail(path, "symlink escapes the skill bundle");
        return;
      }
      const stats = statSync(path);
      if (stats.isDirectory()) {
        for (const child of readdirSync(path, { withFileTypes: true })) {
          // Directory symlinks can cycle and are not portable installation inputs.
          if (child.isSymbolicLink()) {
            fail(join(path, child.name), "symlinks are not supported in skill bundles");
          } else {
            walk(join(path, child.name));
          }
        }
      } else if (path.endsWith(".md")) files.push(path);
    }
    walk(directory);
    const frontmatter = parseFrontmatter(entryPoint, fail);
    if (frontmatter.ok) {
      const metadata = frontmatter.data;
      for (const key of ["name", "description"]) {
        if (typeof metadata?.[key] !== "string" || !metadata[key].trim()) {
          fail(entryPoint, `${key} must be a nonempty string`);
        }
      }
      if (typeof metadata?.description === "string" && metadata.description.length > 1024) {
        fail(entryPoint, "description must be at most 1024 characters");
      }
      if (typeof metadata?.name === "string") {
        if (!/^[a-z0-9]+(?:-[a-z0-9]+)*$/.test(metadata.name) || metadata.name.length > 64) {
          fail(
            entryPoint,
            "name must use lowercase letters, numbers and single hyphens (max 64 characters)",
          );
        }
        if (metadata.name !== entry.name) fail(entryPoint, "name must match the skill directory");
        if (names.has(metadata.name)) fail(entryPoint, "duplicate skill name");
        names.add(metadata.name);
      }
      if (published) {
        if (metadata?.metadata?.internal === true) {
          fail(entryPoint, "published skill must not set metadata.internal: true");
        }
      } else if (metadata?.metadata?.internal !== true) {
        fail(entryPoint, "consumer skill must set metadata.internal: true in the source repository");
      }
    }
    const license = ["LICENSE", "LICENSE.md", "LICENSE.txt"].find((name) => {
      const path = join(directory, name);
      return existsSync(path) && statSync(path).isFile() && readFileSync(path, "utf8").trim();
    });
    if (!license) fail(entryPoint, "missing nonempty license");
    if (!files.some((file) => inside(join(directory, "references"), file))) {
      fail(entryPoint, "missing bundled Markdown references");
    }
    const linksFrom = new Map();
    for (const file of files) {
      documents++;
      linksFrom.set(realpathSync(file), checkLinks(file, root, "the skill bundle", fail));
    }
    const referencesDir = join(directory, "references");
    if (existsSync(referencesDir) && statSync(referencesDir).isDirectory()) {
      const referencesRoot = realpathSync(referencesDir);
      const reachable = new Set();
      const queue = [realpathSync(entryPoint)];
      while (queue.length) {
        const current = queue.shift();
        if (reachable.has(current)) continue;
        reachable.add(current);
        for (const next of linksFrom.get(current) ?? []) {
          if (!reachable.has(next)) queue.push(next);
        }
      }
      for (const file of files) {
        const realFile = realpathSync(file);
        if (inside(referencesRoot, realFile) && !reachable.has(realFile)) {
          fail(file, "orphan reference not reachable from SKILL.md");
        }
      }
    }
  }
  const readme =
    options.readmePath ?? (published ? join(repoRoot, "README.md") : join(skillsRoot, "README.md"));
  if (existsSync(readme) && statSync(readme).isFile()) {
    documents++;
    const failReadme = inside(skillsRoot, readme) ? fail : failRepo;
    checkLinks(readme, realpathSync(repoRoot), "the repository", failReadme);
  }
  if (!published) {
    const internalSkillsRoot = join(repoRoot, ".agents", "skills");
    if (existsSync(internalSkillsRoot) && statSync(internalSkillsRoot).isDirectory()) {
      for (const entry of readdirSync(internalSkillsRoot, { withFileTypes: true })) {
        if (!entry.isDirectory()) continue;
        const directory = join(internalSkillsRoot, entry.name);
        const entryPoint = join(directory, "SKILL.md");
        if (!existsSync(entryPoint)) {
          failRepo(directory, "missing SKILL.md");
          continue;
        }
        const frontmatter = parseFrontmatter(entryPoint, failRepo);
        if (frontmatter.ok && frontmatter.data?.metadata?.internal !== true) {
          failRepo(entryPoint, "development skill must set metadata.internal: true");
        }
      }
    }
  }
  if (!skills) errors.push("No installable consumer skills found.");
  return { errors, skills, documents };
}

function parseArgs(argv) {
  let skillsRoot = defaultRoot;
  let published = false;
  let readmePath;
  let repoRoot;
  for (let i = 0; i < argv.length; i++) {
    const arg = argv[i];
    if (arg === "--published") published = true;
    else if (arg === "--readme") readmePath = resolve(argv[++i]);
    else if (arg === "--repo-root") repoRoot = resolve(argv[++i]);
    else if (!arg.startsWith("-")) skillsRoot = resolve(arg);
    else throw new Error(`Unknown option: ${arg}`);
  }
  return { skillsRoot, options: { published, readmePath, repoRoot } };
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  const { skillsRoot, options } = parseArgs(process.argv.slice(2));
  const result = check(skillsRoot, options);
  if (result.errors.length) {
    console.error(result.errors.join("\n"));
    process.exitCode = 1;
  } else
    console.log(
      `Validated ${result.skills} ${options.published ? "published" : "source"} consumer skill(s), ${result.documents} Markdown files.`,
    );
}
