import * as fs from "fs";
import * as path from "path";
import * as ts from "typescript";
import { missingPackages } from "./installedPackages";

/** A loaded project: one program over every file of the build unit, or why it couldn't load. */
export interface LoadedProject {
  /** The project's folder: everything read is inside it. */
  folder: string;
  program: ts.Program;
  /** The folders of the TypeScript projects its project files reference outside its folder. */
  referencedFolders: string[];
}

/** What loading gives: the project, or a problem written for the user. */
export type LoadResult = { project: LoadedProject } | { problem: string };

const projectFileName = "tsconfig.json";
const packageFileName = "package.json";

/**
 * Loads the project a build unit's code path points at (its folder, its `package.json` or a
 * `tsconfig*.json`) as one program: the files of the `tsconfig` given, or the folder's, and of every
 * project it references inside the folder. A folder with only a `package.json` reads every
 * TypeScript and JavaScript file in it. Settings the compiler deprecates are allowed, and the
 * compiler's diagnostics never stop a read, since a read only needs the code, not a clean build.
 */
export function loadProject(codePath: string): LoadResult {
  const folder = folderOf(codePath);
  const missing = missingPackages(folder);
  if (missing.length > 0) {
    return { problem: "These packages in package.json aren't installed: " + missing.join(", ") + "." };
  }

  const rootConfig = rootConfigOf(codePath, folder);
  const configs: ts.ParsedCommandLine[] = [];
  const referencedFolders = new Set<string>();
  if (rootConfig === undefined) {
    configs.push(packageOnlyConfig(folder));
  } else {
    const problem = collectConfigs(rootConfig, folder, configs, referencedFolders, new Set<string>());
    if (problem !== undefined) {
      return { problem: problem };
    }
  }

  const fileNames = unique(configs.flatMap(config => config.fileNames));
  const options = optionsFor(configs);
  const program = ts.createProgram({ rootNames: fileNames, options: options });
  return { project: { folder: folder, program: program, referencedFolders: Array.from(referencedFolders) } };
}

function folderOf(codePath: string): string {
  if (fs.statSync(codePath).isDirectory()) {
    return path.resolve(codePath);
  }

  return path.dirname(path.resolve(codePath));
}

// The tsconfig to start from: the one given, or the folder's; none for a package.json-only folder.
function rootConfigOf(codePath: string, folder: string): string | undefined {
  const fileName = path.basename(codePath);
  if (fileName !== packageFileName && fs.statSync(codePath).isFile()) {
    return path.resolve(codePath);
  }

  const folderConfig = path.join(folder, projectFileName);
  if (fs.existsSync(folderConfig)) {
    return folderConfig;
  }

  return undefined;
}

// Adds this tsconfig and every tsconfig it references inside the folder, each once, and the folder of
// each one it references outside. Gives a problem when a tsconfig can't be read at all.
function collectConfigs(
  configPath: string,
  folder: string,
  configs: ts.ParsedCommandLine[],
  referencedFolders: Set<string>,
  seen: Set<string>): string | undefined {
  if (seen.has(configPath)) {
    return undefined;
  }

  seen.add(configPath);
  const parsed = parseConfig(configPath);
  if (parsed === undefined) {
    return path.basename(configPath) + " couldn't be read as a TypeScript project file.";
  }

  configs.push(parsed);
  for (const reference of parsed.projectReferences ?? []) {
    const referencedConfig = ts.resolveProjectReferencePath(reference);
    if (!isInside(referencedConfig, folder)) {
      referencedFolders.add(path.dirname(referencedConfig));
      continue;
    }

    const problem = collectConfigs(referencedConfig, folder, configs, referencedFolders, seen);
    if (problem !== undefined) {
      return problem;
    }
  }

  return undefined;
}

function parseConfig(configPath: string): ts.ParsedCommandLine | undefined {
  const host: ts.ParseConfigFileHost = {
    ...ts.sys,
    onUnRecoverableConfigFileDiagnostic: () => undefined,
  };
  const overrides: ts.CompilerOptions = { allowJs: true, noEmit: true };
  return ts.getParsedCommandLineOfConfigFile(configPath, overrides, host);
}

// A folder with a package.json and no tsconfig: every TypeScript and JavaScript file in it, as the
// compiler's defaults would find them.
function packageOnlyConfig(folder: string): ts.ParsedCommandLine {
  const json = {
    compilerOptions: { allowJs: true, jsx: "preserve", noEmit: true },
    include: ["**/*"],
  };
  return ts.parseJsonConfigFileContent(json, ts.sys, folder);
}

// One program needs one set of options: those of the project with the most files (the app's
// code, in a tsconfig that only references others), so its settings decide how names resolve.
function optionsFor(configs: ts.ParsedCommandLine[]): ts.CompilerOptions {
  let widest = configs[0];
  for (const config of configs) {
    if (config.fileNames.length > widest.fileNames.length) {
      widest = config;
    }
  }

  return { ...widest.options, allowJs: true, noEmit: true, ignoreDeprecations: "6.0" };
}

/** Whether this path is the folder or inside it. */
export function isInside(filePath: string, folder: string): boolean {
  const relative = path.relative(folder, filePath);
  if (relative === "") {
    return true;
  }

  return !relative.startsWith("..") && !path.isAbsolute(relative);
}

function unique(values: string[]): string[] {
  return Array.from(new Set(values));
}
