import * as ts from "typescript";

/**
 * What the map shows of a TypeScript project: what a file exports, when it's declared in that
 * file (not a re-export), and inside a class or interface whatever isn't `private`, `protected` or
 * a `#name`.
 */

/** The symbols this file exports and declares itself, with re-exports left out. */
export function exportsDeclaredIn(sourceFile: ts.SourceFile, checker: ts.TypeChecker): ts.Symbol[] {
  const fileSymbol = checker.getSymbolAtLocation(sourceFile);
  if (fileSymbol === undefined) {
    return [];
  }

  return exportsOf(fileSymbol, sourceFile, checker);
}

/**
 * The symbols a file or namespace exports that are declared in this file, with re-exports left
 * out.
 */
export function exportsOf(container: ts.Symbol, sourceFile: ts.SourceFile, checker: ts.TypeChecker): ts.Symbol[] {
  const declared: ts.Symbol[] = [];
  for (const exported of checker.getExportsOfModule(container)) {
    const symbol = resolved(exported, checker);
    if (isDeclaredIn(symbol, sourceFile)) {
      declared.push(exported);
    }
  }

  return declared;
}

/** Whether a member of a class or interface is shown: not `private`, `protected` or `#name`. */
export function isShownMember(declaration: ts.Declaration): boolean {
  const name = ts.getNameOfDeclaration(declaration);
  if (name !== undefined && ts.isPrivateIdentifier(name)) {
    return false;
  }

  const flags = ts.getCombinedModifierFlags(declaration);
  const hidden = ts.ModifierFlags.Private | ts.ModifierFlags.Protected;
  return (flags & hidden) === 0;
}

/** The symbol itself, or for an alias (`export { x }`) the one it names. */
export function resolved(symbol: ts.Symbol, checker: ts.TypeChecker): ts.Symbol {
  if ((symbol.flags & ts.SymbolFlags.Alias) === 0) {
    return symbol;
  }

  return checker.getAliasedSymbol(symbol);
}

function isDeclaredIn(symbol: ts.Symbol, sourceFile: ts.SourceFile): boolean {
  const declarations = symbol.declarations ?? [];
  return declarations.some(declaration => declaration.getSourceFile() === sourceFile);
}
