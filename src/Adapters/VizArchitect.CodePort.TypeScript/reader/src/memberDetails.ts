import * as ts from "typescript";

/**
 * A member's planning details as written in the code, in the form a planner types them, so a member
 * read from the code can be planned from them: its parameters, one per line, such as
 * `page: number = 1`, and its return type, or a property's, field's or constant's type. A member
 * with no parameters has no parameters detail; a constructor, a function returning `void` and an
 * enum value have no return type. A type that isn't written is the one the compiler works out.
 * `TypeScriptPlanningHelp.cs` reads the same field names.
 */

/** The detail holding a member's parameters. */
export const parametersField = "parameters";

/** The detail holding a member's return type or type. */
export const returnTypeField = "returnType";

const lineSeparator = "\n";
const voidType = "void";

/** The member's details; empty for a member with neither parameters nor a type. */
export function detailsOf(declaration: ts.Declaration, checker: ts.TypeChecker): Record<string, string> {
  const details: Record<string, string> = {};
  const signature = signatureOf(declaration);
  if (signature !== null && signature.parameters.length > 0) {
    const lines = signature.parameters.map(parameter => parameterText(parameter, checker));
    details[parametersField] = lines.join(lineSeparator);
  }

  const returnType = returnTypeOf(declaration, signature, checker);
  if (returnType !== null) {
    details[returnTypeField] = returnType;
  }

  return details;
}

// The function-like part of a member: itself, or the function a default export holds.
function signatureOf(declaration: ts.Declaration): ts.SignatureDeclaration | null {
  if (ts.isExportAssignment(declaration)) {
    const expression = declaration.expression;
    if (ts.isArrowFunction(expression) || ts.isFunctionExpression(expression)) {
      return expression;
    }

    return null;
  }

  if (ts.isGetAccessorDeclaration(declaration) || ts.isSetAccessorDeclaration(declaration)) {
    return null;
  }

  if (ts.isFunctionLike(declaration)) {
    return declaration;
  }

  return null;
}

function returnTypeOf(declaration: ts.Declaration, signature: ts.SignatureDeclaration | null, checker: ts.TypeChecker): string | null {
  if (ts.isEnumMember(declaration) || ts.isConstructorDeclaration(declaration)) {
    return null;
  }

  if (signature !== null) {
    const returnType = signatureReturnType(signature, checker);
    if (returnType === voidType) {
      return null;
    }

    return returnType;
  }

  return valueTypeOf(declaration, checker);
}

function signatureReturnType(signature: ts.SignatureDeclaration, checker: ts.TypeChecker): string {
  if (signature.type !== undefined) {
    return signature.type.getText();
  }

  const resolved = checker.getSignatureFromDeclaration(signature);
  if (resolved === undefined) {
    return voidType;
  }

  return checker.typeToString(checker.getReturnTypeOfSignature(resolved));
}

// The type of a property, field, accessor or constant: as written, or as worked out.
function valueTypeOf(declaration: ts.Declaration, checker: ts.TypeChecker): string {
  const written = writtenTypeOf(declaration);
  if (written !== undefined) {
    return written.getText();
  }

  return checker.typeToString(checker.getTypeAtLocation(declaration));
}

function writtenTypeOf(declaration: ts.Declaration): ts.TypeNode | undefined {
  if (ts.isSetAccessorDeclaration(declaration)) {
    return declaration.parameters[0]?.type;
  }

  if (ts.isPropertyDeclaration(declaration)
    || ts.isPropertySignature(declaration)
    || ts.isVariableDeclaration(declaration)
    || ts.isGetAccessorDeclaration(declaration)) {
    return declaration.type;
  }

  return undefined;
}

// One parameter as a planner types it: `...names: string[]`, `page?: number`, `size: number = 20`.
function parameterText(parameter: ts.ParameterDeclaration, checker: ts.TypeChecker): string {
  let text = parameter.name.getText();
  if (parameter.dotDotDotToken !== undefined) {
    text = "..." + text;
  }

  if (parameter.questionToken !== undefined) {
    text += "?";
  }

  text += ": " + parameterType(parameter, checker);
  if (parameter.initializer !== undefined) {
    text += " = " + parameter.initializer.getText();
  }

  return text;
}

function parameterType(parameter: ts.ParameterDeclaration, checker: ts.TypeChecker): string {
  if (parameter.type !== undefined) {
    return parameter.type.getText();
  }

  return checker.typeToString(checker.getTypeAtLocation(parameter));
}
