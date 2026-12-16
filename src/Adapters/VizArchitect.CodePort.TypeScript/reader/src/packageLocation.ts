import * as fs from "fs";
import * as path from "path";
import * as ts from "typescript";

/** A package a file belongs to: its key (`name@version`), name, version and whether it's a platform library. */
export interface PackageRef {
  key: string;
  name: string;
  version: string;
  isPlatform: boolean;
}

/** The platform library of the language's built-in types, from the compiler's `lib.es*.d.ts`. */
export const ecmaScriptLibrary = "ECMAScript";

/** The platform library of the browser's types, from the compiler's `lib.dom*.d.ts`. */
export const domLibrary = "DOM";

/** The platform library of Node's built-in modules and globals, from `@types/node`. */
export const nodeLibrary = "Node";

const packagesFolderName = "node_modules";
const packageFileName = "package.json";
const typesScope = "@types/";
const nodeTypesName = "@types/node";
const scopedTypesSeparator = "__";
const domLibraryPrefix = "lib.dom";

interface PackageManifest {
  name?: string;
  version?: string;
}

/**
 * Which package a file of the program belongs to: a platform library for the compiler's own
 * `lib.*.d.ts` files and `@types/node`, or the Node package installed in the `node_modules` folder
 * holding it, one per name and installed version, with `@types/x` counted as `x` (at `x`'s
 * installed version when there is one). Null for a file in no package.
 */
export class PackageLocation {
  private readonly packagesByFolder = new Map<string, PackageRef>();

  constructor(private readonly program: ts.Program) {
  }

  /** The package holding this file, or null when it's in none. */
  packageOf(sourceFile: ts.SourceFile): PackageRef | null {
    if (this.program.isSourceFileDefaultLibrary(sourceFile)) {
      return libraryOf(sourceFile);
    }

    const folder = packageFolderOf(sourceFile.fileName);
    if (folder === null) {
      return null;
    }

    let found = this.packagesByFolder.get(folder);
    if (found === undefined) {
      found = packageIn(folder);
      this.packagesByFolder.set(folder, found);
    }

    return found;
  }
}

function libraryOf(sourceFile: ts.SourceFile): PackageRef {
  const fileName = path.basename(sourceFile.fileName);
  if (fileName.startsWith(domLibraryPrefix)) {
    return platformLibrary(domLibrary, ts.version);
  }

  return platformLibrary(ecmaScriptLibrary, ts.version);
}

// The folder of the package holding a file: `…/node_modules/name` or `…/node_modules/@scope/name`,
// for the last `node_modules` in its path; null when it's in none.
function packageFolderOf(fileName: string): string | null {
  const parts = path.resolve(fileName).split(path.sep);
  const index = parts.lastIndexOf(packagesFolderName);
  if (index < 0 || index + 1 >= parts.length - 1) {
    return null;
  }

  let end = index + 2;
  if (parts[index + 1].startsWith("@")) {
    end = index + 3;
  }

  return parts.slice(0, end).join(path.sep);
}

function packageIn(folder: string): PackageRef {
  const manifest = manifestIn(folder);
  const name = manifest.name ?? path.basename(folder);
  const version = manifest.version ?? "";
  if (name === nodeTypesName) {
    return platformLibrary(nodeLibrary, version);
  }

  if (!name.startsWith(typesScope)) {
    return packageRef(name, version);
  }

  const typedName = typedPackageName(name);
  const typedFolder = path.join(path.dirname(path.dirname(folder)), ...typedName.split("/"));
  const typedVersion = manifestIn(typedFolder).version ?? version;
  return packageRef(typedName, typedVersion);
}

// The package an `@types/` package gives types for: `@types/x` is `x`, `@types/scope__x` is `@scope/x`.
function typedPackageName(typesName: string): string {
  const typed = typesName.substring(typesScope.length);
  if (!typed.includes(scopedTypesSeparator)) {
    return typed;
  }

  return "@" + typed.replace(scopedTypesSeparator, "/");
}

function manifestIn(folder: string): PackageManifest {
  const manifestPath = path.join(folder, packageFileName);
  if (!fs.existsSync(manifestPath)) {
    return {};
  }

  return JSON.parse(fs.readFileSync(manifestPath, "utf8")) as PackageManifest;
}

function packageRef(name: string, version: string): PackageRef {
  return { key: name + "@" + version, name: name, version: version, isPlatform: false };
}

function platformLibrary(name: string, version: string): PackageRef {
  return { key: name + "@" + version, name: name, version: version, isPlatform: true };
}
