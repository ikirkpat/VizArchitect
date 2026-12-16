import * as path from "path";
import * as ts from "typescript";
import { fileKey, folderKey, memberKey, moduleKey, namespaceFileKey, namespaceFolderKey, typeKey } from "./codeKeys";
import { kindLabels, typeLabelOf } from "./kindLabels";
import { memberNameOf, moduleNameOf, parameterTypesOf, progressNameOf } from "./nodeNames";
import { detailsOf } from "./memberDetails";
import { NodeJson, NodeKind, SpotJson, TargetJson } from "./output";
import { isInside, LoadedProject } from "./projectLoader";
import { isOverloadBody, shownMembersOf } from "./typeMembers";
import { exportsDeclaredIn, exportsOf, resolved } from "./visibility";

/** A shown member, kept for the later stages: its key, where it's declared, and how progress names it. */
export interface ShownMember {
  key: string;
  declaration: ts.Declaration;
  progressName: string;
}

// What holds a type or member: a file's module, a type or a namespace. A module's qualified name is
// empty, so its own types and members are named on their own.
interface Owner {
  key: string;
  filePath: string;
  qualifiedName: string;
  progressName: string;
}

/** A shown type (or namespace), kept for finding inheritance: its key and declaration. */
export interface ShownType {
  key: string;
  declaration: ts.Declaration;
}

/**
 * What reading the symbols gives: every node, the shown types and members in the order found, and
 * the node each shown declaration became (both of a getter and setter pair, every overload), for
 * placing the far ends of links.
 */
export interface ReadSymbols {
  nodes: NodeJson[];
  types: ShownType[];
  members: ShownMember[];
  targets: Map<ts.Declaration, TargetJson>;
}

const packagesFolderName = "node_modules";
const firstLine = 1;

/**
 * Reads the nodes of a project's own files: each folder and file (with their `ns-` copies for
 * grouping by namespace), a module for each file that exports anything, and the module's shown
 * types and members.
 */
export function readSymbols(project: LoadedProject): ReadSymbols {
  const reader = new SymbolReader(project);
  for (const sourceFile of sourceFilesOf(project)) {
    reader.readFile(sourceFile);
  }

  return { nodes: Array.from(reader.nodes.values()), types: reader.types, members: reader.members, targets: reader.targets };
}

/** The project's own source files, by path: inside its folder, not in `node_modules`. */
export function sourceFilesOf(project: LoadedProject): ts.SourceFile[] {
  const program = project.program;
  const own = program.getSourceFiles().filter(sourceFile => isOwnFile(project, sourceFile));
  return own.sort((left, right) => compareText(left.fileName, right.fileName));
}

/** A file's path relative to the project's folder, with `/`. */
export function relativePathOf(project: LoadedProject, fileName: string): string {
  return path.relative(project.folder, fileName).split(path.sep).join("/");
}

/** Whether this file is one of the project's own: inside its folder, not in `node_modules`. */
export function isOwnFile(project: LoadedProject, sourceFile: ts.SourceFile): boolean {
  if (project.program.isSourceFileDefaultLibrary(sourceFile)) {
    return false;
  }

  if (!isInside(sourceFile.fileName, project.folder)) {
    return false;
  }

  const relative = relativePathOf(project, sourceFile.fileName);
  return !relative.split("/").includes(packagesFolderName);
}

// The name shown for an exported symbol: its own, or for a default export the declaration's name,
// or the file's when it has none.
function shownNameOf(symbol: ts.Symbol, declaration: ts.Declaration, owner: Owner): string {
  if (symbol.escapedName !== ts.InternalSymbolName.Default) {
    return symbol.name;
  }

  const declaredName = ts.getNameOfDeclaration(declaration);
  if (declaredName !== undefined && ts.isIdentifier(declaredName)) {
    return declaredName.text;
  }

  return moduleNameOf(owner.filePath);
}

function qualified(ownerName: string, name: string): string {
  if (ownerName === "") {
    return name;
  }

  return ownerName + "." + name;
}

// Where a type or member is written: its file's full path and the 1-based line of its name (of the
// declaration itself when it has none, such as a constructor).
function spotOf(declaration: ts.Declaration): SpotJson {
  const sourceFile = declaration.getSourceFile();
  let start = declaration.getStart();
  const name = ts.getNameOfDeclaration(declaration);
  if (name !== undefined) {
    start = name.getStart();
  }

  const line = sourceFile.getLineAndCharacterOfPosition(start).line + 1;
  return { filePath: path.resolve(sourceFile.fileName), line: line };
}

function sameProjectTarget(key: string, kind: NodeKind): TargetJson {
  return { key: key, kind: kind, projectPath: null, packageKey: null };
}

function nodeOf(
  key: string,
  kind: NodeKind,
  kindLabel: string,
  name: string,
  namespaceParent: string | null,
  folderParent: string | null): NodeJson {
  return {
    key: key,
    kind: kind,
    kindLabel: kindLabel,
    name: name,
    namespaceParent: namespaceParent,
    folderParent: folderParent,
    spot: null,
    details: null,
  };
}

function compareText(left: string, right: string): number {
  if (left < right) {
    return -1;
  }

  if (left > right) {
    return 1;
  }

  return 0;
}

class SymbolReader {
  readonly nodes = new Map<string, NodeJson>();
  readonly types: ShownType[] = [];
  readonly members: ShownMember[] = [];
  readonly targets = new Map<ts.Declaration, TargetJson>();
  private readonly checker: ts.TypeChecker;

  constructor(private readonly project: LoadedProject) {
    this.checker = project.program.getTypeChecker();
  }

  readFile(sourceFile: ts.SourceFile): void {
    const filePath = relativePathOf(this.project, sourceFile.fileName);
    const folderPath = this.addFolders(filePath);
    this.addFile(filePath, folderPath);
    const exported = exportsDeclaredIn(sourceFile, this.checker);
    if (exported.length === 0) {
      return;
    }

    const moduleName = moduleNameOf(filePath);
    const key = moduleKey(filePath);
    const moduleNode = nodeOf(key, "Type", kindLabels.module, moduleName, namespaceFileKey(filePath), fileKey(filePath));
    moduleNode.spot = { filePath: path.resolve(sourceFile.fileName), line: firstLine };
    this.add(moduleNode);
    const module: Owner = { key: key, filePath: filePath, qualifiedName: "", progressName: moduleName };
    this.readExports(exported, sourceFile, module);
  }

  // Adds the folder chain holding the file; gives the file's folder path, or null at the top.
  private addFolders(filePath: string): string | null {
    const parts = filePath.split("/");
    let parentPath: string | null = null;
    for (let index = 0; index < parts.length - 1; index++) {
      const folderPath: string = parts.slice(0, index + 1).join("/");
      this.addPair(folderKey(folderPath), namespaceFolderKey(folderPath), "Folder", parts[index], parentPath);
      parentPath = folderPath;
    }

    return parentPath;
  }

  private addFile(filePath: string, folderPath: string | null): void {
    const fileName = path.posix.basename(filePath);
    this.addPair(fileKey(filePath), namespaceFileKey(filePath), "File", fileName, folderPath);
  }

  // Adds a folder or file node in its folder, and its namespace-kind copy in the folder's copy (D6).
  private addPair(key: string, namespaceKey: string, kind: "Folder" | "File", name: string, folderPath: string | null): void {
    let kindLabel: string = kindLabels.file;
    if (kind === "Folder") {
      kindLabel = kindLabels.folder;
    }

    let folderParent: string | null = null;
    let namespaceParent: string | null = null;
    if (folderPath !== null) {
      folderParent = folderKey(folderPath);
      namespaceParent = namespaceFolderKey(folderPath);
    }

    this.add(nodeOf(key, kind, kindLabel, name, null, folderParent));
    this.add(nodeOf(namespaceKey, "Namespace", kindLabel, name, namespaceParent, null));
  }

  // Reads what a module or namespace exports: its functions and constants as members, and its
  // types, each with its own members (a namespace holding its own exports, like a module).
  private readExports(exported: ts.Symbol[], sourceFile: ts.SourceFile, owner: Owner): void {
    for (const symbol of exported) {
      const declarations = resolved(symbol, this.checker).declarations ?? [];
      for (const declaration of declarations) {
        if (declaration.getSourceFile() === sourceFile) {
          const name = shownNameOf(symbol, declaration, owner);
          this.readDeclaration(declaration, declarations, name, owner);
        }
      }
    }
  }

  // Reads one declaration of an exported symbol; its other declarations are the overloads of a
  // function, or the parts of a merged one.
  private readDeclaration(declaration: ts.Declaration, declarations: readonly ts.Declaration[], name: string, owner: Owner): void {
    if (ts.isFunctionDeclaration(declaration)) {
      if (!isOverloadBody(declaration, declarations)) {
        this.addMember(owner, declaration, name, kindLabels.function, parameterTypesOf(declaration, this.checker));
      }

      return;
    }

    if (ts.isVariableDeclaration(declaration)) {
      this.addMember(owner, declaration, name, kindLabels.constant, null);
      return;
    }

    if (ts.isExportAssignment(declaration)) {
      this.readDefaultExpression(declaration, name, owner);
      return;
    }

    if (ts.isModuleDeclaration(declaration)) {
      this.readNamespace(declaration, name, owner);
      return;
    }

    const kindLabel = typeLabelOf(declaration);
    if (kindLabel === null) {
      return;
    }

    const type = this.addType(owner, declaration, name, kindLabel);
    for (const member of shownMembersOf(declaration, this.checker)) {
      this.addMember(type, member.declaration, member.name, member.kindLabel, member.parameterTypes);
    }
  }

  // `export default <expression>`: a function when it's an arrow function or function
  // expression, a constant otherwise.
  private readDefaultExpression(declaration: ts.ExportAssignment, name: string, owner: Owner): void {
    const expression = declaration.expression;
    if (ts.isArrowFunction(expression) || ts.isFunctionExpression(expression)) {
      this.addMember(owner, declaration, name, kindLabels.function, parameterTypesOf(expression, this.checker));
      return;
    }

    this.addMember(owner, declaration, name, kindLabels.constant, null);
  }

  private readNamespace(declaration: ts.ModuleDeclaration, name: string, owner: Owner): void {
    const namespace = this.addType(owner, declaration, name, kindLabels.namespace);
    const symbol = this.checker.getSymbolAtLocation(declaration.name);
    if (symbol === undefined) {
      return;
    }

    const sourceFile = declaration.getSourceFile();
    this.readExports(exportsOf(symbol, sourceFile, this.checker), sourceFile, namespace);
  }

  // Adds a type inside its module, type or namespace; gives it as the owner of its own members.
  private addType(owner: Owner, declaration: ts.Declaration, name: string, kindLabel: string): Owner {
    const qualifiedName = qualified(owner.qualifiedName, name);
    const key = typeKey(owner.filePath, qualifiedName);
    const type = nodeOf(key, "Type", kindLabel, name, owner.key, owner.key);
    type.spot = spotOf(declaration);
    this.add(type);
    this.types.push({ key: key, declaration: declaration });
    this.targets.set(declaration, sameProjectTarget(key, "Type"));
    return { key: key, filePath: owner.filePath, qualifiedName: qualifiedName, progressName: name };
  }

  private addMember(owner: Owner, declaration: ts.Declaration, name: string, kindLabel: string, parameterTypes: string[] | null): void {
    const key = memberKey(owner.filePath, owner.qualifiedName, name, parameterTypes);
    this.targets.set(declaration, sameProjectTarget(key, "Member"));
    if (this.nodes.has(key)) {
      return;
    }

    const shownName = memberNameOf(name, parameterTypes);
    const member = nodeOf(key, "Member", kindLabel, shownName, owner.key, owner.key);
    member.spot = spotOf(declaration);
    member.details = detailsOf(declaration, this.checker);
    this.add(member);
    const progressName = progressNameOf(owner.progressName, name);
    this.members.push({ key: key, declaration: declaration, progressName: progressName });
  }

  private add(node: NodeJson): void {
    if (!this.nodes.has(node.key)) {
      this.nodes.set(node.key, node);
    }
  }
}
