import * as ts from "typescript";

/**
 * The code of a member: a function's, method's, constructor's or accessor's body, a field's or
 * constant's value, or what a default export gives. Undefined for a member with no code, such as
 * an interface method or a field with no value.
 */
export function codeOf(declaration: ts.Declaration): ts.Node | undefined {
  if (ts.isFunctionDeclaration(declaration)
    || ts.isMethodDeclaration(declaration)
    || ts.isConstructorDeclaration(declaration)
    || ts.isGetAccessorDeclaration(declaration)
    || ts.isSetAccessorDeclaration(declaration)) {
    return declaration.body;
  }

  if (ts.isPropertyDeclaration(declaration) || ts.isVariableDeclaration(declaration)) {
    return declaration.initializer;
  }

  if (ts.isExportAssignment(declaration)) {
    return declaration.expression;
  }

  return undefined;
}

/**
 * The code a member's method flow is read from: a function's or method's body, both bodies of a
 * getter and setter, or the body of the function a constant or default export holds. Empty for a
 * member with no flow: a constructor, a field, a plain constant, or a signature with no code.
 */
export function flowBodiesOf(declaration: ts.Declaration): ts.Node[] {
  if (ts.isFunctionDeclaration(declaration) || ts.isMethodDeclaration(declaration)) {
    return bodiesIn([declaration.body]);
  }

  if (ts.isGetAccessorDeclaration(declaration) || ts.isSetAccessorDeclaration(declaration)) {
    return bodiesIn(accessorsLike(declaration).map(accessor => accessor.body));
  }

  let held: ts.Expression | undefined;
  if (ts.isVariableDeclaration(declaration)) {
    held = declaration.initializer;
  } else if (ts.isExportAssignment(declaration)) {
    held = declaration.expression;
  }

  if (held !== undefined && (ts.isArrowFunction(held) || ts.isFunctionExpression(held))) {
    return [held.body];
  }

  return [];
}

// The getter and setter of the same name in the same class, in the order written.
function accessorsLike(declaration: ts.AccessorDeclaration): ts.AccessorDeclaration[] {
  const name = declaration.name.getText();
  let members: readonly ts.Node[] = [declaration];
  if (ts.isClassLike(declaration.parent)) {
    members = declaration.parent.members;
  }

  return members.filter((member): member is ts.AccessorDeclaration =>
    (ts.isGetAccessorDeclaration(member) || ts.isSetAccessorDeclaration(member)) && member.name.getText() === name);
}

function bodiesIn(bodies: (ts.Node | undefined)[]): ts.Node[] {
  return bodies.filter((body): body is ts.Node => body !== undefined);
}
