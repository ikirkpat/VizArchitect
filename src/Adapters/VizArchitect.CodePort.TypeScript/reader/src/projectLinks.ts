import * as fs from "fs";
import * as path from "path";
import * as ts from "typescript";
import { importPathsIn } from "./importPaths";
import { isInside, LoadedProject } from "./projectLoader";

const packagesFolderName = "node_modules";
const projectMarkers = ["package.json", "tsconfig.json"];

/**
 * The other projects this one links to: those its project files reference, and the projects
 * holding code it imports or uses from outside its folder and outside `node_modules` (by real
 * path, so a workspace package counts as its own folder). A file's project is the nearest folder
 * above it holding a `package.json` or `tsconfig.json`.
 */
export class ProjectLinks {
  private readonly folders = new Set<string>();
  private readonly projectsByFolder = new Map<string, string | null>();

  constructor(private readonly project: LoadedProject) {
    for (const folder of project.referencedFolders) {
      this.folders.add(folder);
    }
  }

  /** Notes the projects of the files these files import. */
  addImportsOf(sourceFiles: ts.SourceFile[], checker: ts.TypeChecker): void {
    for (const sourceFile of sourceFiles) {
      for (const specifier of importPathsIn(sourceFile)) {
        const imported = checker.getSymbolAtLocation(specifier)?.declarations?.[0];
        if (imported !== undefined) {
          this.projectOf(imported.getSourceFile());
        }
      }
    }
  }

  /** The folder of the other project holding this file, noted as linked, or null when it's in none. */
  projectOf(sourceFile: ts.SourceFile): string | null {
    const fileName = path.resolve(sourceFile.fileName);
    if (this.project.program.isSourceFileDefaultLibrary(sourceFile) || isInside(fileName, this.project.folder)) {
      return null;
    }

    if (fileName.split(path.sep).includes(packagesFolderName)) {
      return null;
    }

    const folder = this.nearestProjectAbove(path.dirname(fileName));
    if (folder !== null) {
      this.folders.add(folder);
    }

    return folder;
  }

  /** Every linked project's folder, as a full path. */
  references(): string[] {
    return Array.from(this.folders);
  }

  private nearestProjectAbove(start: string): string | null {
    const known = this.projectsByFolder.get(start);
    if (known !== undefined) {
      return known;
    }

    let found: string | null = null;
    if (projectMarkers.some(marker => fs.existsSync(path.join(start, marker)))) {
      found = start;
    } else if (path.dirname(start) !== start) {
      found = this.nearestProjectAbove(path.dirname(start));
    }

    this.projectsByFolder.set(start, found);
    return found;
  }
}
