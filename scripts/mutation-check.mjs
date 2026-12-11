#!/usr/bin/env node
// The slice's mutation check (spec-driven kit 3.0.1, pack dotnet-shared): the proof that the slice's tests can fail.
// Installed as <project>/scripts/mutation-check.mjs.
//
//   node scripts/mutation-check.mjs --slice <name> --base <commit> [--feature <FeatureName> | --evidence <folder>] [--files <path>...]
//          [--test-project <csproj>...] [--test-filter <expression>] [--runner vstest|mtp] [--parallel <n>]
//
// Kit 3.27.0 (PortLessons BR-43, from Deskizr's fast gates):
// --parallel <n>: the Stryker.NET runs, one per production project, run n at a time; without it one per project, at most
//   MAX_PARALLEL, when a C# file of a test project names TEST_DATABASE_LANE, and one at a time otherwise (the tests would
//   share their databases; the check says so). With more than one at a time each run works in a copy of its own, artifacts/mutation/<slice>/lane-<k>/
//   (Stryker.NET builds the test projects in place, so two runs in one tree would build under each other): the root's
//   files and the folders that hold the test projects, the changed files and .config, without build output or history;
//   its tests get TEST_DATABASE_LANE=mutation<k>, which the scaffold's ApiFixture adds to its databases' names, so two
//   lanes never share a database. Each run keeps its own report folder; the summary and the evidence are merged as before.
//   One run at a time works in the project itself, as before.
// The Parity tests of a browser-driven port (a test project with a Parity folder) drive applications out of process and
//   can kill no mutant: without --test-filter the check uses --test-filter "FullyQualifiedName!~Parity" and says so; a
//   --test-filter given replaces it.
// A mutant Stryker.NET leaves out for a `// Stryker disable` comment (status Ignored) is neither scored nor listed, like
//   any mutant without a verdict.
//
// --evidence <folder> (kit 3.2.0, PortingPack BR-21): the evidence goes to <folder>/mutation-<slice>.md, the folder relative to
// the project; no spec is looked for and --feature is not needed. For a port --slice takes the roadmap item's id and the folder
// is the item's: --slice P-001 --evidence _port/items/P-001/. Without --evidence the spec is found as below.
//
// The spec is <specs>/<Feature>/spec.md or, a single-file layout, <specs>/<Feature>.md (the folder wins when both exist);
// the evidence goes to <specs>/<Feature>/ in both. --test-project replaces the Pack values' test projects for this run;
// --test-filter (a dotnet test --filter expression, such as the slice gate's FullyQualifiedName~<Class>) limits the tests
// Stryker.NET runs; --runner overrides the runner picked from the test projects (pickRunner, 3.0.1): mtp for testing
// platform applications and for xunit.v3 and TUnit, whose tests run outside the VSTest host where Stryker.NET's VSTest
// runner cannot activate a mutant; vstest otherwise.
//
// 1. The files: the production files the slice changed since --base (git diff and untracked files), under src/ only,
//    without tests, generated code, markup-only .razor files, resources and a Blazor WebAssembly client's Program.cs
//    (PortLessons BR-27, kit 3.22.0: it runs only in the browser, so no in-process test covers it); --files replaces the
//    list, and the same filter applies to it.
//    The lines (2.6.5): per file the line ranges the slice added or modified (git diff -U0 against --base); a file that
//    is untracked counts whole. A listed file without a changed line is not mutated.
// 2. Stryker.NET (the local tool dotnet-stryker, pinned in .config/dotnet-tools.json) runs once per production project,
//    on the runner the test projects need (-t mtp or -t vstest), mutating only those lines, with every test project of
//    CLAUDE.md § Project settings, Pack values **Test projects** (or --test-project); the full JSON and HTML report go to
//    artifacts/mutation/<slice>/ (ignored by git). Each changed range is one --mutate pattern with a Stryker.NET text
//    span, "File.cs{first..last}": Stryker.NET's mutate filter takes the indices of the first and the last character,
//    not line numbers, so each line range is turned into its character span (characterSpans).
// 3. The safety net: only the mutants whose location intersects a changed range count in the score, the printed list and
//    the evidence; the others are counted on one line, "outside the slice: n (not scored)".
// 4. It prints one line, "mutation: score s% (killed k, survived v, no coverage n, timeout t)", the outside line, then
//    each survivor and each mutant without coverage as file:line mutator, and writes the committed evidence
//    <specs>/<Feature>/mutation-<slice>.md: the score line, the files and lines mutated and each survivor with its
//    classification (equivalent or accepted, filled in by the build, kept when the check runs again) and one line why.
//
// Exit codes: 0 green; 1 the score is below Pack values **Mutation threshold** (default 80) or a mutant has no coverage;
// 2 a usage or configuration error; 3 dotnet-stryker not available; 4 Stryker.NET failed or wrote no report.
// MUTATION_CHECK_DOTNET names another dotnet executable (a .mjs or .js file runs with node: the kit's own tests).

import { spawn, spawnSync, execFileSync } from 'node:child_process';
import { cpSync, existsSync, mkdirSync, readdirSync, readFileSync, rmSync, statSync, writeFileSync } from 'node:fs';
import { basename, dirname, isAbsolute, join, relative, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

export const DEFAULT_THRESHOLD = 80;
/** At most this many Stryker.NET runs at a time without --parallel (BR-43). */
export const MAX_PARALLEL = 3;
/** The test filter of a browser-driven port when none is given: every test but the Parity tests (BR-43). */
export const PARITY_EXCLUDED = 'FullyQualifiedName!~Parity';
export const TOOL = 'dotnet-stryker';
const NOT_AVAILABLE = `${TOOL} not available: run dotnet tool restore (the tool comes from nuget.org), see README`;
const EXIT = { green: 0, red: 1, usage: 2, tool: 3, stryker: 4 };
const slash = (path) => path.split('\\').join('/');

/** A folder of a test project: Test or Tests, or a name ending in Tests or Test after a dot (App.Tests, App.IntegrationTests). */
const TEST_FOLDER = /^[Tt]ests?$|\.\w*Tests?$|^\w*Tests$/;
const TEST_FILE = /Tests?\.cs$/;
const GENERATED_NAME = /\.(?:g|g\.i|designer|generated)\.cs$|AssemblyInfo\.cs$/i;
const BUILD_FOLDER = /^(?:obj|bin)$/i;
const AUTO_GENERATED = /<auto-generated/i;
/**
 * PortLessons BR-27 (kit 3.22.0): a Blazor WebAssembly client's composition root, its Program.cs building a
 * WebAssemblyHostBuilder. It runs only in the browser's JavaScript runtime, so no in-process test covers it, and its
 * mutants would all be "no coverage", which is red; it holds no logic of its own and runs in every browser-driven test. It
 * is left out like generated code. An API's Program.cs stays.
 */
const WASM_PROGRAM = /\bWebAssemblyHostBuilder\b/;
/** A Razor file with code of its own: a code or functions block (markup-only Razor has nothing to mutate). */
const RAZOR_CODE = /[@](?:code|functions)\b/;

/**
 * The production files of a list of changed paths (relative to the project, forward slashes), sorted: C# and Razor
 * files under src/, not in a test project or a build folder, not generated (by name or by an auto-generated header), and
 * a .razor file only when it holds a code block. read(path) gives a file's text.
 */
export function productionFiles(paths, read) {
  const kept = new Set();
  for (const path of paths.map(slash)) {
    if (!path.startsWith('src/')) continue;
    const segments = path.split('/');
    const name = segments.at(-1);
    const folders = segments.slice(1, -1);
    if (!/\.(?:cs|razor)$/.test(name)) continue;
    if (folders.some((f) => TEST_FOLDER.test(f) || BUILD_FOLDER.test(f)) || TEST_FILE.test(name) || GENERATED_NAME.test(name)) continue;
    let text = '';
    try {
      text = read(path) ?? '';
    } catch {
      continue; // deleted since the base: nothing to mutate
    }
    if (AUTO_GENERATED.test(text.split(/\r?\n/).slice(0, 5).join('\n'))) continue;
    if (name === 'Program.cs' && WASM_PROGRAM.test(text)) continue;
    if (name.endsWith('.razor') && !RAZOR_CODE.test(text)) continue;
    kept.add(path);
  }
  return [...kept].sort();
}

/** The values of CLAUDE.md § Project settings the check reads: the test projects, the threshold, the specs folder. */
export function readSettings(text) {
  const line = (label) => text.split(/\r?\n/).find((l) => l.startsWith(`- **${label}**`)) ?? '';
  const testProjects = [...line('Test projects').matchAll(/`([^`]+\.csproj)`/g)].map((m) => slash(m[1]));
  const threshold = Number(/(\d+(?:\.\d+)?)/.exec(line('Mutation threshold').replace(/^- \*\*[^*]+\*\*/, ''))?.[1] ?? DEFAULT_THRESHOLD);
  const specsDir = (/`([^`]+)`/.exec(line('Specs folder'))?.[1] ?? '_specs').replace(/\/+$/, '');
  return { testProjects, threshold, specsDir };
}

/** The mutants of Stryker.NET JSON reports (mutation-testing-elements), each { file, line, mutator, status }. */
export function reportMutants(reports) {
  const mutants = [];
  for (const { report, root, projectDir } of reports) {
    for (const [path, file] of Object.entries(report.files ?? {})) {
      const absolute = isAbsolute(path) ? path : resolve(projectDir, path);
      const rel = slash(relative(root, absolute));
      for (const m of file.mutants ?? []) {
        const line = m.location?.start?.line ?? 0;
        mutants.push({ file: rel, line, endLine: m.location?.end?.line ?? line, mutator: m.mutatorName ?? m.mutatorname ?? 'mutation', status: m.status });
      }
    }
  }
  return mutants.sort((a, b) => a.file.localeCompare(b.file) || a.line - b.line);
}

/** A path of a diff header: b/<path>, quoted by git when it holds special characters; null for /dev/null. */
function diffPath(raw) {
  let path = raw.trim();
  if (path.startsWith('"') && path.endsWith('"')) path = JSON.parse(path);
  if (path === '/dev/null') return null;
  return path.startsWith('b/') ? path.slice(2) : path;
}

/**
 * The changed line ranges of a `git diff -U0` (2.6.5): per file (the new path), the lines added or modified, as
 * [first, last] pairs in the new file. A hunk that only deletes lines has none; a deleted file has none.
 */
export function changedRanges(diff) {
  const ranges = new Map();
  let file = null;
  let header = false;
  for (const line of String(diff ?? '').split(/\r?\n/)) {
    if (line.startsWith('diff --git ')) {
      file = null;
      header = true;
    } else if (header && line.startsWith('+++ ')) {
      file = diffPath(line.slice(4));
    } else if (line.startsWith('@@ ')) {
      header = false;
      const hunk = /^@@ -\d+(?:,\d+)? \+(\d+)(?:,(\d+))? @@/.exec(line);
      const count = hunk ? Number(hunk[2] ?? 1) : 0;
      if (!file || count === 0) continue;
      const first = Number(hunk[1]);
      if (!ranges.has(file)) ranges.set(file, []);
      ranges.get(file).push([first, first + count - 1]);
    }
  }
  return ranges;
}

/**
 * The character spans of line ranges in a file's text, as Stryker.NET's mutate filter reads them: [start, end] with
 * start the index of a range's first character and end the index just after its last line's last character (line
 * ends excluded); a UTF-8 byte-order mark is not counted (Roslyn leaves it out of the text); CRLF counts two.
 */
export function characterSpans(text, ranges) {
  const body = String(text ?? '').replace(/^﻿/, '');
  const starts = [0];
  for (let i = 0; i < body.length; i += 1) if (body[i] === '\n') starts.push(i + 1);
  const lineEnd = (n) => {
    const next = n < starts.length ? starts[n] - 1 : body.length; // the \n of line n, or the end of the text
    return next > starts[n - 1] && body[next - 1] === '\r' && n < starts.length ? next - 1 : next;
  };
  const spans = [];
  for (const [first, last] of ranges) {
    if (first > starts.length) continue;
    const end = Math.min(last, starts.length);
    spans.push([starts[first - 1], lineEnd(end)]);
  }
  return spans;
}

/** The --mutate patterns of a file (relative to its project): one per changed range, `File.cs{start..end}`; ranges null: the whole file. */
export function mutatePatterns(path, text, ranges) {
  if (ranges === null) return [path];
  return characterSpans(text, ranges).map(([start, end]) => `${path}{${start}..${end}}`);
}

/**
 * The safety net (2.6.5): the mutants whose location (start to end line) intersects a changed range of their file are
 * inside the slice; the rest, a file without ranges included, are outside. rangesByFile maps a file to its ranges, or
 * to null when the whole file counts.
 */
export function sliceMutants(mutants, rangesByFile) {
  const inside = [];
  const outside = [];
  for (const m of mutants) {
    const ranges = rangesByFile.get(m.file);
    const end = Math.max(m.endLine ?? m.line, m.line);
    const hit = ranges === null || (ranges ?? []).some(([first, last]) => m.line <= last && end >= first);
    (hit ? inside : outside).push(m);
  }
  return { inside, outside };
}

export const outsideLine = (n) => `outside the slice: ${n} (not scored)`;

/** The score: killed and timed-out mutants of all with a verdict (killed, timeout, survived, no coverage), in percent. */
export function score(mutants) {
  const count = (status) => mutants.filter((m) => m.status === status).length;
  const counts = { killed: count('Killed'), survived: count('Survived'), noCoverage: count('NoCoverage'), timeout: count('Timeout') };
  const valid = counts.killed + counts.survived + counts.noCoverage + counts.timeout;
  const value = valid === 0 ? null : ((counts.killed + counts.timeout) * 100) / valid;
  return { ...counts, valid, value };
}

export function scoreLine(s) {
  const value = s.value === null ? 'n/a' : `${Number(s.value.toFixed(1))}%`;
  return `mutation: score ${value} (killed ${s.killed}, survived ${s.survived}, no coverage ${s.noCoverage}, timeout ${s.timeout})`;
}

const key = (m) => `${m.file}:${m.line} ${m.mutator}`;
const STATUS = { Survived: 'survived', NoCoverage: 'no coverage' };
const ROW = /^\| `([^`]+)` \| ([^|]+?) \| ([^|]+?) \| (.*?) \|$/;

/** The classifications already written in an evidence file, by mutant: { classification, why }. */
export function classifications(text) {
  const found = new Map();
  for (const line of String(text ?? '').split(/\r?\n/)) {
    const m = ROW.exec(line);
    if (m && !found.has(m[1])) found.set(m[1], { classification: m[3].trim(), why: m[4].trim() });
  }
  return found;
}

/** The committed evidence of a slice: the score line, the files mutated and each survivor with its classification. */
export function evidence({ slice, base, threshold, files, line, mutants, previous, ranges = new Map(), outside = 0 }) {
  const kept = classifications(previous);
  const lines = (f) => {
    const r = ranges.get(f);
    if (r === undefined) return '';
    if (r === null) return ' (whole file, new in the slice)';
    return ` lines ${r.map(([a, b]) => (a === b ? `${a}` : `${a}-${b}`)).join(', ')}`;
  };
  const rows = mutants.filter((m) => m.status in STATUS).map((m) => {
    const { classification, why } = kept.get(key(m)) ?? { classification: 'unclassified', why: '' };
    return `| \`${key(m)}\` | ${STATUS[m.status]} | ${classification} | ${why.replace(/(?<!\\)\|/g, '\\|')} |`;
  });
  return [
    `# Mutation check: ${slice}`,
    '',
    '<!-- Written by scripts/mutation-check.mjs and committed with the slice. For each survivor the build writes the classification',
    "     ('equivalent' only when no test could ever observe the change; else 'accepted', for the reviewer to approve) and one line why;",
    '     the classifications are kept when the check runs again. -->',
    '',
    line,
    outsideLine(outside),
    '',
    `- Base: \`${base.slice(0, 12)}\``,
    `- Threshold: ${threshold}%`,
    `- Report: \`artifacts/mutation/${slice}/\` (not committed)`,
    '',
    '## Files mutated',
    '',
    '<!-- Only the lines the slice added or modified are mutated and scored; a survivor outside them is never a reason to add a test. -->',
    '',
    ...(files.length ? files.map((f) => `- \`${f}\`${lines(f)}`) : ['None: no production file changed since the base.']),
    '',
    '## Survivors',
    '',
    ...(rows.length ? ['| Mutant | Status | Classification | Why |', '|---|---|---|---|', ...rows] : ['None.']),
    '',
  ].join('\n');
}

export const RUNNERS = ['vstest', 'mtp'];

export function parseArgs(argv) {
  const options = { files: null, testProjects: null };
  const list = (i) => {
    const values = [];
    while (i + 1 < argv.length && !argv[i + 1].startsWith('--')) values.push(argv[++i]);
    return [values, i];
  };
  for (let i = 0; i < argv.length; i += 1) {
    const arg = argv[i];
    if (arg === '--slice' || arg === '--base' || arg === '--feature' || arg === '--runner') options[arg.slice(2)] = argv[++i];
    else if (arg === '--evidence') {
      options.evidence = argv[++i];
      if (!options.evidence || options.evidence.startsWith('--')) throw new Error('--evidence takes the folder the evidence goes to, relative to the project root');
    }
    else if (arg === '--parallel') {
      options.parallel = Number(argv[++i]);
      if (!Number.isInteger(options.parallel) || options.parallel < 1) throw new Error('--parallel takes a whole number of runs, 1 or more');
    } else if (arg === '--test-filter') {
      options.testFilter = argv[++i];
      if (!options.testFilter) throw new Error('--test-filter takes a dotnet test --filter expression');
    } else if (arg === '--files') {
      // Kit 3.25.0 (PortLessons BR-40): a repeated flag adds to the list, never replaces it.
      let files;
      [files, i] = list(i);
      options.files = [...(options.files ?? []), ...files];
    } else if (arg === '--test-project') {
      let projects;
      [projects, i] = list(i);
      projects = projects.map(slash);
      if (projects.length === 0 || projects.some((p) => !p.endsWith('.csproj'))) {
        throw new Error('--test-project takes one or more .csproj paths, relative to the project root');
      }
      // Kit 3.25.0 (PortLessons BR-40): each --test-project adds its projects; before, the last one alone was kept.
      options.testProjects = [...new Set([...(options.testProjects ?? []), ...projects])];
    } else throw new Error(`unknown option ${arg}`);
  }
  if (!options.slice || !/^[\w.-]+$/.test(options.slice)) throw new Error('--slice <name> is required (letters, digits, _ . - only)');
  if (!options.base) throw new Error('--base <commit> is required: the commit the slice started from');
  if (options.feature !== undefined) options.feature = options.feature.replace(/\.md$/, '');
  if (options.feature !== undefined && !/^[\w.-]+$/.test(options.feature)) throw new Error('--feature takes the name of a spec under the specs folder (<F>/spec.md or <F>.md)');
  if (options.runner !== undefined && !RUNNERS.includes(options.runner)) throw new Error(`--runner takes ${RUNNERS.join(' or ')}`);
  return options;
}

/**
 * Where a feature's spec is (3.0.1): the folder layout <specs>/<F>/spec.md, or the single-file layout <specs>/<F>.md (the
 * folder layout wins when both exist). The evidence goes to <specs>/<F>/ in both. exists(path) checks a path relative to the root.
 */
export function specLocation(specsDir, feature, exists) {
  const folder = `${specsDir}/${feature}/spec.md`;
  const single = `${specsDir}/${feature}.md`;
  const evidenceDir = `${specsDir}/${feature}`;
  if (exists(folder)) return { spec: folder, evidenceDir };
  if (exists(single)) return { spec: single, evidenceDir };
  return null;
}

/**
 * Test frameworks whose tests run inside the test executable itself, never inside the VSTest host: Stryker.NET's VSTest runner
 * activates a mutant and captures coverage by setting a static field in the VSTest host process, so with these it reports every
 * mutant as surviving (and "test coverage capture failed"); their executables speak the testing platform protocol, so mtp works.
 */
const OUT_OF_HOST = /^(?:xunit\.v3(?:\..+)?|TUnit(?:\..+)?)$/i;

/**
 * The Stryker.NET test runner (3.0.1): the --runner option, else the one that can drive the test projects: mtp for a project
 * that is a testing platform application (IsTestingPlatformApplication true) or uses a framework that runs outside the VSTest
 * host (xunit.v3, TUnit), vstest for the others; a mix is an error (one Stryker run takes one runner).
 * projects: [{ isTestingPlatform: the evaluated property, packages: the PackageReference names }].
 */
export function pickRunner(option, projects) {
  if (option) return { runner: option };
  const mtp = projects.map((p) => String(p.isTestingPlatform ?? '').trim().toLowerCase() === 'true' || (p.packages ?? []).some((n) => OUT_OF_HOST.test(n)));
  if (mtp.length && mtp.every(Boolean)) return { runner: 'mtp' };
  if (!mtp.some(Boolean)) return { runner: 'vstest' };
  return { error: 'the test projects need different test runners: choose one with --runner vstest|mtp and the matching --test-project' };
}

/** A test project's runner facts from `dotnet msbuild -getProperty:IsTestingPlatformApplication -getItem:PackageReference` (JSON after any restore lines); null without JSON. */
export function projectProbe(output) {
  const text = String(output ?? '');
  const start = text.search(/^\{/m);
  if (start < 0) return null;
  try {
    const json = JSON.parse(text.slice(start, text.lastIndexOf('}') + 1));
    return { isTestingPlatform: json.Properties?.IsTestingPlatformApplication ?? '', packages: (json.Items?.PackageReference ?? []).map((i) => i.Identity) };
  } catch {
    return null;
  }
}

/** The Stryker.NET config file the check writes for options the command line does not take. */
export function strykerConfig({ testFilter }) {
  return { 'stryker-config': { 'test-case-filter': testFilter } };
}

function git(root, args) {
  return execFileSync('git', args, { cwd: root, encoding: 'utf8', maxBuffer: 256 * 1024 * 1024, stdio: ['ignore', 'pipe', 'pipe'] });
}

/** The paths changed since the base: committed, staged, unstaged and untracked, deleted ones left out. */
function changedPaths(root, base) {
  const diff = git(root, ['diff', '--name-only', '--no-renames', '--diff-filter=d', '--relative', base, '--']);
  const untracked = git(root, ['ls-files', '--others', '--exclude-standard']);
  return [...new Set([...diff.split('\n'), ...untracked.split('\n')].map((p) => p.trim()).filter(Boolean))];
}

/** The changed line ranges of the files since the base (2.6.5): from git diff -U0; an untracked file is whole (null). */
function lineRanges(root, base, files) {
  const untracked = new Set(git(root, ['ls-files', '--others', '--exclude-standard', '--', ...files]).split('\n').map((p) => p.trim()).filter(Boolean));
  const tracked = files.filter((f) => !untracked.has(f));
  const diff = tracked.length ? changedRanges(git(root, ['diff', '-U0', '--no-color', '--no-ext-diff', '--no-renames', '--relative', base, '--', ...tracked])) : new Map();
  const ranges = new Map();
  for (const f of files) {
    if (untracked.has(f)) ranges.set(f, null);
    else if (diff.has(f)) ranges.set(f, diff.get(f));
  }
  return ranges;
}

/** The feature whose spec names the current branch, when exactly one does. */
function featureOfBranch(root, specsDir) {
  let branch = '';
  try {
    branch = git(root, ['rev-parse', '--abbrev-ref', 'HEAD']).trim();
  } catch {
    return null;
  }
  const dir = join(root, specsDir);
  if (!branch || branch === 'HEAD' || !existsSync(dir)) return null;
  const names = new Set(readdirSync(dir).map((name) => name.replace(/\.md$/, '')));
  const named = [...names].filter((name) => {
    const found = specLocation(slash(specsDir), name, (p) => existsSync(join(root, p)) && statSync(join(root, p)).isFile());
    return found && readFileSync(join(root, found.spec), 'utf8').split(/^## /m).find((s) => s.startsWith('Status'))?.includes(branch);
  });
  return named.length === 1 ? named[0] : null;
}

/** The folder of the nearest .csproj above a file, up to the project root; null without one. */
function projectOf(root, file) {
  for (let dir = dirname(join(root, file)); relative(root, dir) && !relative(root, dir).startsWith('..'); dir = dirname(dir)) {
    const csproj = readdirSync(dir).find((n) => n.endsWith('.csproj'));
    if (csproj) return { dir, csproj };
  }
  return null;
}

function dotnet(args, cwd) {
  const command = process.env.MUTATION_CHECK_DOTNET || 'dotnet';
  const [exe, all] = /\.m?js$/.test(command) ? [process.execPath, [command, ...args]] : [command, args];
  const run = spawnSync(exe, all, { cwd, encoding: 'utf8', maxBuffer: 256 * 1024 * 1024 });
  return { status: run.error ? -1 : run.status, output: `${run.stdout ?? ''}${run.stderr ?? ''}${run.error ? run.error.message : ''}` };
}

/** dotnet without blocking: the Stryker.NET runs of the lanes run at the same time (BR-43). */
function dotnetAsync(args, cwd, env) {
  const command = process.env.MUTATION_CHECK_DOTNET || 'dotnet';
  const [exe, all] = /\.m?js$/.test(command) ? [process.execPath, [command, ...args]] : [command, args];
  return new Promise((done) => {
    let output = '';
    const child = spawn(exe, all, { cwd, env, windowsHide: true });
    child.stdout.on('data', (d) => { output += d; });
    child.stderr.on('data', (d) => { output += d; });
    child.on('error', (error) => done({ status: -1, output: `${output}${error.message}` }));
    child.on('close', (status) => done({ status, output }));
  });
}

/**
 * The number of Stryker.NET runs at a time: --parallel, else one per production project up to MAX_PARALLEL when the tests
 * read their lane (laneAware), and one when they do not (two runs would share their databases); never more than the
 * projects, never none.
 */
export function lanesFor(parallel, projects, laneAware) {
  return Math.max(1, Math.min(parallel ?? (laneAware ? MAX_PARALLEL : 1), projects));
}

/** True when a C# file of a test project's folder names TEST_DATABASE_LANE: its tests name their databases after the lane. */
function readsLane(root, testProjects) {
  const found = (dir) => existsSync(dir) && readdirSync(dir, { withFileTypes: true }).some((entry) => {
    if (entry.isDirectory()) return !NOT_COPIED.has(entry.name) && found(join(dir, entry.name));
    return entry.name.endsWith('.cs') && readFileSync(join(dir, entry.name), 'utf8').includes('TEST_DATABASE_LANE');
  });
  return testProjects.some((p) => found(join(root, dirname(p))));
}

/** Runs work(job, lane) for every job, at most `lanes` at a time, lane 0 to lanes-1; the results in the jobs' order. */
export async function pool(jobs, lanes, work) {
  const results = new Array(jobs.length);
  let next = 0;
  await Promise.all(Array.from({ length: lanes }, async (_, lane) => {
    while (next < jobs.length) {
      const index = next;
      next += 1;
      results[index] = await work(jobs[index], lane);
    }
  }));
  return results;
}

/** What a lane's copy never holds: build output, history, the test and run output, the browser tool's folder. */
const NOT_COPIED = new Set(['.git', 'artifacts', 'bin', 'obj', '.vs', 'node_modules', 'TestResults', 'StrykerOutput', '.playwright-mcp']);

/**
 * A copy of the project for one lane: the root's files (the solution, the build files, global.json, .editorconfig) and the
 * top folders named (those of the test projects, of the changed files, and .config), without NOT_COPIED; each lane builds
 * its own. The lanes stand under artifacts/, which is never copied, so no folder is copied into itself.
 */
function copyTree(root, target, folders) {
  rmSync(target, { recursive: true, force: true });
  mkdirSync(target, { recursive: true });
  for (const entry of readdirSync(root, { withFileTypes: true })) {
    if (NOT_COPIED.has(entry.name) || (entry.isDirectory() && !folders.has(entry.name))) continue;
    cpSync(join(root, entry.name), join(target, entry.name), { recursive: true, filter: (source) => !NOT_COPIED.has(basename(source)) });
  }
  return target;
}

function findReport(dir) {
  if (!existsSync(dir)) return null;
  for (const name of readdirSync(dir)) {
    const path = join(dir, name);
    if (statSync(path).isDirectory()) {
      const found = findReport(path);
      if (found) return found;
    } else if (name === 'mutation-report.json') return path;
  }
  return null;
}

const tail = (text, n = 20) => text.trimEnd().split(/\r?\n/).slice(-n).join('\n');

function fail(code, message) {
  console.error(message);
  process.exit(code);
}

async function main() {
  const root = resolve(dirname(fileURLToPath(import.meta.url)), '..');
  let options;
  try {
    options = parseArgs(process.argv.slice(2));
  } catch (error) {
    fail(EXIT.usage, `mutation-check: ${error.message}\nUsage: node scripts/mutation-check.mjs --slice <name> --base <commit> [--feature <FeatureName> | --evidence <folder>] [--files <path>...] [--test-project <csproj>...] [--test-filter <expression>] [--runner vstest|mtp] [--parallel <n>]`);
  }
  const claude = join(root, 'CLAUDE.md');
  const settings = readSettings(existsSync(claude) ? readFileSync(claude, 'utf8') : '');
  try {
    git(root, ['rev-parse', '--verify', '-q', `${options.base}^{commit}`]);
  } catch {
    fail(EXIT.usage, `mutation-check: --base ${options.base} is not a commit of this repository`);
  }
  const isFile = (p) => existsSync(join(root, p)) && statSync(join(root, p)).isFile();
  // BR-21: with --evidence no spec is looked for; the evidence goes to the folder it names.
  const feature = options.evidence === undefined ? options.feature ?? featureOfBranch(root, settings.specsDir) : null;
  const location = options.evidence !== undefined ? { spec: null, evidenceDir: slash(options.evidence).replace(/\/+$/, '') }
    : feature ? specLocation(settings.specsDir, feature, isFile) : null;
  if (!location) {
    fail(EXIT.usage, `mutation-check: name the feature whose spec the slice builds: --feature <FeatureName> (${settings.specsDir}/<FeatureName>/spec.md or ${settings.specsDir}/<FeatureName>.md must exist)`);
  }
  mkdirSync(join(root, location.evidenceDir), { recursive: true });
  const evidenceFile = join(root, location.evidenceDir, `mutation-${options.slice}.md`);
  const previous = existsSync(evidenceFile) ? readFileSync(evidenceFile, 'utf8') : '';
  const read = (path) => readFileSync(join(root, path), 'utf8');
  const candidates = productionFiles(options.files ?? changedPaths(root, options.base), read);
  const ranges = lineRanges(root, options.base, candidates);
  const files = candidates.filter((f) => ranges.has(f));
  const write = (line, mutants, outside = 0) => {
    writeFileSync(evidenceFile, evidence({ slice: options.slice, base: options.base, threshold: settings.threshold, files, line, mutants, previous, ranges, outside }));
    console.log(`Evidence: ${slash(relative(root, evidenceFile))} (commit it with the slice; classify each survivor there).`);
  };

  if (files.length === 0) {
    const line = 'mutation: no production file or line changed since the base; nothing to mutate';
    console.log(line);
    write(line, []);
    process.exit(EXIT.green);
  }
  const testProjects = options.testProjects ?? settings.testProjects;
  if (testProjects.length === 0) {
    fail(EXIT.usage, 'mutation-check: no test project: pass --test-project, or list them in CLAUDE.md § Project settings, Pack values **Test projects** (each .csproj in backticks)');
  }
  const missing = testProjects.filter((p) => !isFile(p));
  if (missing.length) fail(EXIT.usage, `mutation-check: test project not found: ${missing.join(', ')}`);
  const toolsFile = join(root, '.config/dotnet-tools.json');
  let listed = false;
  try {
    listed = Boolean(JSON.parse(readFileSync(toolsFile, 'utf8')).tools?.[TOOL]);
  } catch {
    listed = false;
  }
  if (!listed) fail(EXIT.tool, `${NOT_AVAILABLE} (it is not in .config/dotnet-tools.json; the kit's installer pins it there)`);
  const restore = dotnet(['tool', 'restore'], root);
  if (restore.status !== 0) fail(EXIT.tool, `${NOT_AVAILABLE}\n${tail(restore.output)}`);

  // The runner that can drive the test projects (pickRunner): evaluated from each project, unless --runner names it.
  // A project that cannot be evaluated keeps the former default, mtp, with a warning.
  let unevaluated = false;
  const probes = options.runner ? [] : testProjects.map((p) => {
    const probe = dotnet(['msbuild', p, '-restore', '-nologo', '-getProperty:IsTestingPlatformApplication', '-getItem:PackageReference'], root);
    const facts = probe.status === 0 ? projectProbe(probe.output) : null;
    if (!facts) {
      unevaluated = true;
      console.error(`mutation-check: cannot evaluate ${p} with dotnet msbuild -getProperty; runner mtp assumed (pass --runner vstest|mtp)`);
    }
    return facts ?? { isTestingPlatform: 'true', packages: [] };
  });
  // BR-43: a browser-driven port's Parity tests (a Parity folder in a test project) drive applications out of process, so
  // they can kill no mutant and only slow every run; they are left out unless --test-filter says otherwise.
  if (!options.testFilter && testProjects.some((p) => existsSync(join(root, dirname(p), 'Parity')))) {
    options.testFilter = PARITY_EXCLUDED;
    console.error(`mutation-check: the Parity tests are left out (--test-filter ${PARITY_EXCLUDED}; pass --test-filter to choose)`);
  }
  const picked = pickRunner(options.runner, probes);
  if (picked.error) fail(EXIT.usage, `mutation-check: ${picked.error}`);
  const why = options.runner ? '--runner' : unevaluated ? 'assumed' : 'from the test projects';
  console.error(`mutation-check: runner ${picked.runner} (${why}); test projects ${testProjects.join(', ')}${options.testFilter ? `; tests ${options.testFilter}` : ''}`);

  const groups = new Map();
  for (const file of files) {
    const owner = projectOf(root, file);
    if (!owner) fail(EXIT.usage, `mutation-check: no .csproj above ${file}`);
    const id = join(owner.dir, owner.csproj);
    if (!groups.has(id)) groups.set(id, { ...owner, files: [] });
    groups.get(id).files.push(file);
  }
  const out = join(root, 'artifacts', 'mutation', options.slice);
  rmSync(out, { recursive: true, force: true });
  // BR-43: the runs of the production projects, `lanes` at a time. One at a time works in the project itself, as before;
  // more each in a copy of its own (lane-<k>/), since Stryker.NET builds the test projects in place, with its tests'
  // databases named after the lane (TEST_DATABASE_LANE), so two lanes never share one.
  const jobs = [...groups.values()];
  const laneAware = options.parallel !== undefined || jobs.length < 2 || readsLane(root, testProjects);
  const lanes = lanesFor(options.parallel, jobs.length, laneAware);
  if (!laneAware) console.error('mutation-check: no test project reads TEST_DATABASE_LANE, so its databases are shared: one run at a time (pass --parallel <n> to run more)');
  console.error(`mutation-check: ${jobs.length} production project${jobs.length === 1 ? '' : 's'}, ${lanes} run${lanes === 1 ? '' : 's'} at a time`);
  const top = (p) => slash(p).split('/')[0];
  const folders = new Set(['.config', ...testProjects.map(top), ...files.map(top)]);
  const laneRoots = Array.from({ length: lanes }, (_, k) => (lanes === 1 ? root : copyTree(root, join(out, `lane-${k + 1}`), folders)));
  const runOne = async ({ dir, csproj, files: mutate }, lane) => {
    const work = laneRoots[lane];
    const workDir = join(work, relative(root, dir));
    const output = join(out, basename(csproj, '.csproj'));
    mkdirSync(output, { recursive: true });
    const config = [];
    if (options.testFilter) {
      // The filter goes through a config file of the run's own (test-case-filter), proven with the mtp runner on Stryker.NET 5.1.0.
      const file = join(output, 'stryker-config.json');
      writeFileSync(file, JSON.stringify(strykerConfig({ testFilter: options.testFilter }), null, 2));
      config.push('--config-file', slash(relative(workDir, file)));
    }
    const args = ['tool', 'run', TOOL, '-t', picked.runner, '--project', csproj, ...config,
      ...testProjects.flatMap((p) => ['--test-project', slash(relative(workDir, join(work, p)))]),
      ...mutate.flatMap((f) => mutatePatterns(slash(relative(dir, join(root, f))), read(f), ranges.get(f)).flatMap((p) => ['--mutate', p])),
      '--reporter', 'json', '--reporter', 'html', '--output', output];
    const env = { ...process.env };
    if (lanes > 1) env.TEST_DATABASE_LANE = `mutation${lane + 1}`;
    const run = await dotnetAsync(args, workDir, env);
    writeFileSync(join(output, 'stryker-output.txt'), run.output);
    const reportFile = findReport(output);
    if (run.status !== 0 || !reportFile) {
      return { error: `mutation-check: Stryker.NET failed for ${csproj} (exit ${run.status}${reportFile ? '' : ', no report'}); its output is in ${slash(relative(root, output))}/stryker-output.txt\n${tail(run.output)}` };
    }
    return { report: JSON.parse(readFileSync(reportFile, 'utf8')), root: work, projectDir: workDir };
  };
  const reports = await pool(jobs, lanes, runOne);
  const failed = reports.find((r) => r.error);
  if (failed) fail(EXIT.stryker, failed.error);

  const { inside: mutants, outside } = sliceMutants(reportMutants(reports), ranges);
  const s = score(mutants);
  const line = scoreLine(s);
  console.log(line);
  console.log(outsideLine(outside.length));
  for (const m of mutants.filter((x) => x.status in STATUS)) console.log(`  ${key(m)} (${STATUS[m.status]})`);
  console.log(`Report: ${slash(relative(root, out))}/ (JSON and HTML)`);
  write(line, mutants, outside.length);
  const reasons = [];
  if (s.value !== null && s.value < settings.threshold) reasons.push(`the score is below the threshold ${settings.threshold}%`);
  if (s.noCoverage > 0) reasons.push(`${s.noCoverage} mutant${s.noCoverage === 1 ? ' has' : 's have'} no coverage`);
  if (reasons.length) {
    console.log(`Mutation check red: ${reasons.join('; ')}. Add or strengthen a test (seen red first); never weaken code or delete a line to raise the score.`);
    process.exit(EXIT.red);
  }
  console.log('Mutation check green.');
  process.exit(EXIT.green);
}

const isMain = process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url);
if (isMain) await main();
