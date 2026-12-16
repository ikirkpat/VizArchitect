import * as ts from "typescript";
import { moduleKey } from "./codeKeys";
import { isGlobalBlock, keysAlong, placeOf, shownNameOf } from "./declarationPlace";
import { importPathsIn, isFilePath } from "./importPaths";
import { kindLabels, memberLabelOf, typeLabelOf } from "./kindLabels";
import { NodeJson, NodeKind, PackageJson, TargetJson } from "./output";
import { PackageRef } from "./packageLocation";

/** The module that holds what a package or platform library declares globally. */
export const globalModuleName = "globalThis";

interface PackageNodes {
  ref: PackageRef;
  nodes: Map<string, NodeJson>;
}

/**
 * The nodes of packages and platform libraries that this project's code touches, and only those:
 * each touched type or member, inside the types holding it, inside a module at the package's top
 * named by the path the code imports it by (`clsx`, `react-dom/client`), by the name of the
 * `declare module` holding it (Node's `path`), or `globalThis` for what's declared globally.
 */
export class ExternalNodes {
  private readonly packagesByKey = new Map<string, PackageNodes>();
  private readonly importPaths: Map<ts.SourceFile, string>;

  constructor(ownFiles: ts.SourceFile[], private readonly checker: ts.TypeChecker) {
    this.importPaths = importPathsOf(ownFiles, checker);
  }

  /** Adds this package's type or member, and what holds it; gives where it is, or null when it has no place on a map. */
  locate(declaration: ts.Declaration, ref: PackageRef): TargetJson | null {
    const place = placeOf(declaration);
    if (place === null) {
      return null;
    }

    const nodes = this.nodesOf(ref);
    const moduleName = this.moduleNameOf(declaration, ref);
    let parentKey = moduleKey(moduleName);
    addNode(nodes, parentKey, "Type", kindLabels.module, moduleName, null);
    const declarations = place.holders.concat(place.member ?? []);
    const keys = keysAlong(moduleName, place, this.checker);
    keys.forEach((placed, index) => {
      const placedDeclaration = declarations[index];
      const kindLabel = memberLabelOf(placedDeclaration) ?? typeLabelOf(placedDeclaration)!;
      addNode(nodes, placed.key, placed.kind, kindLabel, shownNameOf(placedDeclaration, this.checker), parentKey);
      parentKey = placed.key;
    });

    const last = keys[keys.length - 1];
    return { key: last.key, kind: last.kind, projectPath: null, packageKey: ref.key };
  }

  /** Every touched package, with its touched nodes. */
  packages(): PackageJson[] {
    return Array.from(this.packagesByKey.values()).map(touched => ({
      key: touched.ref.key,
      name: touched.ref.name,
      version: touched.ref.version,
      isPlatform: touched.ref.isPlatform,
      nodes: Array.from(touched.nodes.values()),
    }));
  }

  private nodesOf(ref: PackageRef): Map<string, NodeJson> {
    let touched = this.packagesByKey.get(ref.key);
    if (touched === undefined) {
      touched = { ref: ref, nodes: new Map<string, NodeJson>() };
      this.packagesByKey.set(ref.key, touched);
    }

    return touched.nodes;
  }

  // The module a declaration is in: the `declare module` holding it, `globalThis` for a global
  // one, or its file's import path (the package's name when the code doesn't import that file).
  private moduleNameOf(declaration: ts.Declaration, ref: PackageRef): string {
    let current: ts.Node | undefined = declaration.parent;
    while (current !== undefined && !ts.isSourceFile(current)) {
      if (ts.isModuleDeclaration(current) && ts.isStringLiteral(current.name)) {
        return current.name.text;
      }

      if (ts.isModuleDeclaration(current) && isGlobalBlock(current)) {
        return globalModuleName;
      }

      current = current.parent;
    }

    const sourceFile = declaration.getSourceFile();
    if (!ts.isExternalModule(sourceFile)) {
      return globalModuleName;
    }

    return this.importPaths.get(sourceFile) ?? ref.name;
  }
}

function addNode(nodes: Map<string, NodeJson>, key: string, kind: NodeKind, kindLabel: string, name: string, parentKey: string | null): void {
  if (nodes.has(key)) {
    return;
  }

  nodes.set(key, {
    key: key,
    kind: kind,
    kindLabel: kindLabel,
    name: name,
    namespaceParent: parentKey,
    folderParent: parentKey,
    spot: null,
    details: null,
  });
}

// The path each package file is imported by in the project's own code (`clsx`, `react-dom/client`),
// the first one written when there are several.
function importPathsOf(ownFiles: ts.SourceFile[], checker: ts.TypeChecker): Map<ts.SourceFile, string> {
  const paths = new Map<ts.SourceFile, string>();
  for (const sourceFile of ownFiles) {
    const packageSpecifiers = importPathsIn(sourceFile).filter(specifier => !isFilePath(specifier.text));
    for (const specifier of packageSpecifiers) {
      const imported = checker.getSymbolAtLocation(specifier)?.declarations?.[0];
      if (imported !== undefined && ts.isSourceFile(imported) && !paths.has(imported)) {
        paths.set(imported, specifier.text);
      }
    }
  }

  return paths;
}
