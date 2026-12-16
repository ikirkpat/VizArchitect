import * as ts from "typescript";

/**
 * The «kind» labels the map shows above TypeScript nodes' names. `TypeScriptKindLabels.cs` holds
 * the same ones for planning, so the two must stay in step.
 */
export const kindLabels = {
  folder: "«folder»",
  file: "«file»",
  module: "«module»",
  class: "«class»",
  abstractClass: "«abstract class»",
  interface: "«interface»",
  enum: "«enum»",
  typeAlias: "«type»",
  namespace: "«namespace»",
  function: "«function»",
  constant: "«constant»",
  method: "«method»",
  property: "«property»",
  field: "«field»",
  constructor: "«constructor»",
  enumValue: "«enum value»",
} as const;

/** The label of a class, interface, enum, type alias or namespace declaration, or null for anything else. */
export function typeLabelOf(declaration: ts.Declaration): string | null {
  if (ts.isClassDeclaration(declaration)) {
    const flags = ts.getCombinedModifierFlags(declaration);
    if ((flags & ts.ModifierFlags.Abstract) !== 0) {
      return kindLabels.abstractClass;
    }

    return kindLabels.class;
  }

  if (ts.isInterfaceDeclaration(declaration)) {
    return kindLabels.interface;
  }

  if (ts.isEnumDeclaration(declaration)) {
    return kindLabels.enum;
  }

  if (ts.isTypeAliasDeclaration(declaration)) {
    return kindLabels.typeAlias;
  }

  if (ts.isModuleDeclaration(declaration)) {
    return kindLabels.namespace;
  }

  return null;
}

/** The label of a member's declaration, or null for a declaration that isn't a member. */
export function memberLabelOf(declaration: ts.Declaration): string | null {
  if (ts.isFunctionDeclaration(declaration)) {
    return kindLabels.function;
  }

  if (ts.isVariableDeclaration(declaration)) {
    return kindLabels.constant;
  }

  if (ts.isMethodDeclaration(declaration) || ts.isMethodSignature(declaration)) {
    return kindLabels.method;
  }

  if (ts.isConstructorDeclaration(declaration)) {
    return kindLabels.constructor;
  }

  if (ts.isPropertyDeclaration(declaration)) {
    return kindLabels.field;
  }

  if (ts.isPropertySignature(declaration) || ts.isGetAccessorDeclaration(declaration) || ts.isSetAccessorDeclaration(declaration)) {
    return kindLabels.property;
  }

  if (ts.isEnumMember(declaration)) {
    return kindLabels.enumValue;
  }

  return null;
}
