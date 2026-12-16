import * as path from "path";
import * as ts from "typescript";
import { keysAlong, placeOf } from "./declarationPlace";
import { ExternalNodes } from "./externalNodes";
import { TargetJson } from "./output";
import { PackageLocation } from "./packageLocation";
import { ProjectLinks } from "./projectLinks";
import { LoadedProject } from "./projectLoader";
import { isOwnFile } from "./symbolReader";

/**
 * Places the far end of a link: a shown type or member of this project, by the node it became; a
 * type or member of a package or platform library, added to that package's touched nodes; or one
 * of another project, by that project's own key, with its folder.
 * Anything else of this project is hidden: links go through it, not to it.
 */
export class TargetResolver {
  private readonly packageLocation: PackageLocation;
  private readonly checker: ts.TypeChecker;

  constructor(
    private readonly project: LoadedProject,
    private readonly shown: Map<ts.Declaration, TargetJson>,
    private readonly external: ExternalNodes,
    private readonly links: ProjectLinks) {
    this.packageLocation = new PackageLocation(project.program);
    this.checker = project.program.getTypeChecker();
  }

  /** Where this declaration's node is, or null when a link can't end at it. */
  locate(declaration: ts.Declaration): TargetJson | null {
    const target = this.shown.get(declaration);
    if (target !== undefined) {
      return target;
    }

    const sourceFile = declaration.getSourceFile();
    if (isOwnFile(this.project, sourceFile)) {
      return null;
    }

    const ref = this.packageLocation.packageOf(sourceFile);
    if (ref !== null) {
      return this.external.locate(declaration, ref);
    }

    const projectFolder = this.links.projectOf(sourceFile);
    if (projectFolder === null) {
      return null;
    }

    return this.inOtherProject(declaration, projectFolder);
  }

  // A type or member of another project, by the key that project's own read gives it.
  private inOtherProject(declaration: ts.Declaration, projectFolder: string): TargetJson | null {
    const place = placeOf(declaration);
    if (place === null) {
      return null;
    }

    const filePath = path.relative(projectFolder, declaration.getSourceFile().fileName).split(path.sep).join("/");
    const keys = keysAlong(filePath, place, this.checker);
    const last = keys[keys.length - 1];
    return { key: last.key, kind: last.kind, projectPath: projectFolder, packageKey: null };
  }

  /** Whether this declaration is in this project's own code but not shown, so links go through it. */
  isHiddenHere(declaration: ts.Declaration): boolean {
    if (this.shown.has(declaration)) {
      return false;
    }

    return isOwnFile(this.project, declaration.getSourceFile());
  }
}
