import * as ts from "typescript";

/** Every import path written in a file: `import`, `export … from` and `import x = require(…)`. */
export function importPathsIn(sourceFile: ts.SourceFile): ts.StringLiteral[] {
  const specifiers: ts.StringLiteral[] = [];
  for (const statement of sourceFile.statements) {
    let specifier: ts.Expression | undefined;
    if (ts.isImportDeclaration(statement) || ts.isExportDeclaration(statement)) {
      specifier = statement.moduleSpecifier;
    } else if (ts.isImportEqualsDeclaration(statement) && ts.isExternalModuleReference(statement.moduleReference)) {
      specifier = statement.moduleReference.expression;
    }

    if (specifier !== undefined && ts.isStringLiteral(specifier)) {
      specifiers.push(specifier);
    }
  }

  return specifiers;
}

/** Whether an import path names a file (`./store`, `/abs/x`) rather than a package (`clsx`). */
export function isFilePath(importPath: string): boolean {
  return importPath.startsWith(".") || importPath.startsWith("/");
}
