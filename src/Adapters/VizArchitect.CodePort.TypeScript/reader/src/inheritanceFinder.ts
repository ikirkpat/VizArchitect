import * as ts from "typescript";
import { LinkJson, LinkKind } from "./output";
import { ShownType } from "./symbolReader";
import { TargetResolver } from "./targetResolver";
import { resolved } from "./visibility";

/**
 * Finds the "inherits" and "implements" links of shown types: a class that `extends` another
 * inherits it, an interface that `extends` another inherits it, and a class that `implements` an
 * interface implements it.
 */
export function findInheritance(types: ShownType[], checker: ts.TypeChecker, targets: TargetResolver): LinkJson[] {
  const links: LinkJson[] = [];
  for (const type of types) {
    const declaration = type.declaration;
    if (!ts.isClassDeclaration(declaration) && !ts.isInterfaceDeclaration(declaration)) {
      continue;
    }

    for (const clause of declaration.heritageClauses ?? []) {
      const kind = linkKindOf(clause);
      for (const written of clause.types) {
        const link = linkTo(written, kind, type.key, checker, targets);
        if (link !== null) {
          links.push(link);
        }
      }
    }
  }

  return links;
}

function linkKindOf(clause: ts.HeritageClause): LinkKind {
  if (clause.token === ts.SyntaxKind.ImplementsKeyword) {
    return "Implements";
  }

  return "Inherits";
}

function linkTo(
  written: ts.ExpressionWithTypeArguments,
  kind: LinkKind,
  sourceKey: string,
  checker: ts.TypeChecker,
  targets: TargetResolver): LinkJson | null {
  const symbol = checker.getSymbolAtLocation(written.expression);
  if (symbol === undefined) {
    return null;
  }

  const declaration = resolved(symbol, checker).declarations?.find(isClassOrInterface);
  if (declaration === undefined) {
    return null;
  }

  const target = targets.locate(declaration);
  if (target === null) {
    return null;
  }

  return { kind: kind, sourceKey: sourceKey, target: target };
}

function isClassOrInterface(declaration: ts.Declaration): boolean {
  return ts.isClassDeclaration(declaration) || ts.isInterfaceDeclaration(declaration);
}
