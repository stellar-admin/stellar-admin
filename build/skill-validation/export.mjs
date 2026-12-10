import {
  copyFileSync,
  existsSync,
  mkdirSync,
  mkdtempSync,
  readdirSync,
  readFileSync,
  rmSync,
  statSync,
  writeFileSync,
} from "node:fs";
import { tmpdir } from "node:os";
import { dirname, join, resolve } from "node:path";
import { fileURLToPath } from "node:url";
import { isMap, parseDocument } from "yaml";
import { check } from "./check.mjs";

const defaultSourceRoot = resolve(dirname(fileURLToPath(import.meta.url)), "../../skills");

export function stripInternalFrontmatter(text, { version } = {}) {
  const bom = text.startsWith("\uFEFF") ? "\uFEFF" : "";
  const content = bom ? text.slice(1) : text;
  const match = content.match(/^---(\r?\n)([\s\S]*?)\r?\n---(\r?\n|$)/);
  if (!match) {
    throw new Error("SKILL.md is missing YAML frontmatter.");
  }

  const newline = match[1];
  const doc = parseDocument(match[2]);
  if (doc.errors.length) {
    throw new Error(`Invalid YAML frontmatter: ${doc.errors.map((e) => e.message).join("; ")}`);
  }

  doc.deleteIn(["metadata", "internal"]);
  if (version) {
    doc.setIn(["metadata", "version"], String(version));
  }

  const metadata = doc.get("metadata", true);
  if (isMap(metadata) && metadata.items.length === 0) {
    doc.delete("metadata");
  }

  const serialized = doc.toString({ lineWidth: 0 }).trimEnd().replace(/\r?\n/g, newline);
  const rest = content.slice(match[0].length);
  return `${bom}---${newline}${serialized}${newline}---${match[3]}${rest}`;
}

function rewriteLinkTarget(url, { skillsDirName, sourceRepo, sourceRef }) {
  if (!url || /^(?:[a-z][a-z0-9+.-]*:|\/\/|#)/i.test(url)) {
    return url;
  }

  if (url.startsWith("../")) {
    const repoRelative = url.slice(3);
    return `https://github.com/${sourceRepo}/blob/${sourceRef}/${repoRelative}`;
  }

  const normalized = url.startsWith("./") ? url.slice(2) : url;
  return `${skillsDirName}/${normalized}`;
}

export function rewriteReadmeForMirror(
  text,
  { skillsDirName = "skills", sourceRepo = "stellar-admin/stellar-admin", sourceRef = "master" } = {},
) {
  const lines = text.split(/\r?\n/);
  const newline = text.includes("\r\n") ? "\r\n" : "\n";
  let fence = null;

  const rewritten = lines.map((line) => {
    const fenceMatch = line.match(/^\s*(`{3,}|~{3,})/);
    if (fenceMatch) {
      const marker = fenceMatch[1][0];
      if (!fence) fence = { marker, length: fenceMatch[1].length };
      else if (fence.marker === marker && fenceMatch[1].length >= fence.length) fence = null;
      return line;
    }

    if (fence) return line;

    // Rewrite reference-style link definitions: [id]: target
    const refDef = line.match(/^(\s*\[[^\]]+\]:\s*)(\S+)([\s\S]*)$/);
    if (refDef) {
      const next = rewriteLinkTarget(refDef[2], { skillsDirName, sourceRepo, sourceRef });
      return `${refDef[1]}${next}${refDef[3]}`;
    }

    // Rewrite inline Markdown links and images outside inline code spans.
    let result = "";
    let index = 0;
    while (index < line.length) {
      if (line[index] === "`") {
        let ticks = 0;
        while (line[index + ticks] === "`") ticks++;
        const close = line.indexOf("`".repeat(ticks), index + ticks);
        if (close === -1) {
          result += line.slice(index);
          break;
        }
        result += line.slice(index, close + ticks);
        index = close + ticks;
        continue;
      }

      const slice = line.slice(index);
      const linkMatch = slice.match(/^(!?\[[^\]]*\]\()([^)\s]+)([^)]*\))/);
      if (linkMatch) {
        const next = rewriteLinkTarget(linkMatch[2], { skillsDirName, sourceRepo, sourceRef });
        result += `${linkMatch[1]}${next}${linkMatch[3]}`;
        index += linkMatch[0].length;
        continue;
      }

      result += line[index];
      index++;
    }
    return result;
  });

  return rewritten.join(newline);
}

function copyTree(sourceDir, targetDir, { version, isSkillRoot }) {
  mkdirSync(targetDir, { recursive: true });
  for (const entry of readdirSync(sourceDir, { withFileTypes: true })) {
    if (entry.isSymbolicLink()) {
      throw new Error(`Symlinks are not supported in skill bundles: ${join(sourceDir, entry.name)}`);
    }
    const sourcePath = join(sourceDir, entry.name);
    const targetPath = join(targetDir, entry.name);
    if (entry.isDirectory()) {
      copyTree(sourcePath, targetPath, { version, isSkillRoot: false });
    } else if (isSkillRoot && entry.name === "SKILL.md") {
      const transformed = stripInternalFrontmatter(readFileSync(sourcePath, "utf8"), { version });
      writeFileSync(targetPath, transformed, "utf8");
    } else {
      copyFileSync(sourcePath, targetPath);
    }
  }
}

export function exportSkills(options = {}) {
  const sourceSkillsRoot = resolve(options.sourceSkillsRoot ?? defaultSourceRoot);
  const repoRoot = resolve(options.repoRoot ?? resolve(sourceSkillsRoot, ".."));
  if (!options.outputDir) {
    throw new Error("outputDir is required.");
  }
  const outputDir = resolve(options.outputDir);
  const version = options.version;
  const sourceRepo = options.sourceRepo ?? "stellar-admin/stellar-admin";
  const sourceRef = options.sourceRef ?? "master";

  const sourceCheck = check(sourceSkillsRoot, { published: false, repoRoot });
  if (sourceCheck.errors.length) {
    throw new Error(`Source skill validation failed:\n${sourceCheck.errors.join("\n")}`);
  }

  mkdirSync(outputDir, { recursive: true });
  const targetSkillsRoot = join(outputDir, "skills");
  rmSync(targetSkillsRoot, { recursive: true, force: true });
  mkdirSync(targetSkillsRoot, { recursive: true });

  for (const entry of readdirSync(sourceSkillsRoot, { withFileTypes: true })) {
    if (!entry.isDirectory()) continue;
    copyTree(join(sourceSkillsRoot, entry.name), join(targetSkillsRoot, entry.name), {
      version,
      isSkillRoot: true,
    });
  }

  const sourceReadme = join(sourceSkillsRoot, "README.md");
  const targetReadme = join(outputDir, "README.md");
  if (existsSync(sourceReadme) && statSync(sourceReadme).isFile()) {
    const rewritten = rewriteReadmeForMirror(readFileSync(sourceReadme, "utf8"), {
      skillsDirName: "skills",
      sourceRepo,
      sourceRef,
    });
    writeFileSync(targetReadme, rewritten, "utf8");
  }

  const sourceLicense = join(repoRoot, "LICENSE");
  if (existsSync(sourceLicense) && statSync(sourceLicense).isFile()) {
    copyFileSync(sourceLicense, join(outputDir, "LICENSE"));
  }

  const publishedCheck = check(targetSkillsRoot, {
    published: true,
    repoRoot: outputDir,
    readmePath: targetReadme,
  });
  if (publishedCheck.errors.length) {
    throw new Error(`Exported skill validation failed:\n${publishedCheck.errors.join("\n")}`);
  }

  return {
    outputDir,
    skills: publishedCheck.skills,
    documents: publishedCheck.documents,
  };
}

function parseArgs(argv) {
  const parsed = { checkOnly: false };
  for (let i = 0; i < argv.length; i++) {
    const arg = argv[i];
    if (arg === "--output") parsed.outputDir = argv[++i];
    else if (arg === "--version") parsed.version = argv[++i];
    else if (arg === "--source") parsed.sourceSkillsRoot = argv[++i];
    else if (arg === "--repo-root") parsed.repoRoot = argv[++i];
    else if (arg === "--source-repo") parsed.sourceRepo = argv[++i];
    else if (arg === "--source-ref") parsed.sourceRef = argv[++i];
    else if (arg === "--check-only") parsed.checkOnly = true;
    else throw new Error(`Unknown option: ${arg}`);
  }
  return parsed;
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  const args = parseArgs(process.argv.slice(2));
  if (args.checkOnly) {
    const tempDir = mkdtempSync(join(tmpdir(), "stellar-admin-skills-export-"));
    try {
      const result = exportSkills({ ...args, outputDir: tempDir });
      console.log(
        `Verified exported bundle: ${result.skills} published skill(s), ${result.documents} Markdown files.`,
      );
    } finally {
      rmSync(tempDir, { recursive: true, force: true });
    }
  } else {
    const result = exportSkills(args);
    console.log(
      `Exported ${result.skills} published skill(s), ${result.documents} Markdown files to ${result.outputDir}.`,
    );
  }
}
