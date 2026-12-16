import * as ts from "typescript";

/**
 * Names the inner functions of a method flow after the member that declares them:
 * `load › lambda 1` for an arrow function or function expression, counted in the order written in
 * that member, and `load › format` for a function written inside it. The same code gives the same
 * names.
 */

/** Joins the declaring member's name and the inner function's own. */
export const innerFunctionSeparator = " › ";

/** What an arrow function or function expression is called, before its number. */
export const lambdaName = "lambda";

const defaultName = "default";

/** The name of an arrow function or function expression. */
export function lambdaNameOf(lambda: ts.ArrowFunction | ts.FunctionExpression): string {
  const declaring = declaringMemberOf(lambda);
  const number = lambdasIn(declaring).indexOf(lambda) + 1;
  return memberNameOf(declaring) + innerFunctionSeparator + lambdaName + " " + number;
}

/** The name of a function written inside another function. */
export function nestedFunctionNameOf(nested: ts.FunctionDeclaration): string {
  const ownName = nested.name?.text ?? lambdaName;
  return memberNameOf(declaringMemberOf(nested)) + innerFunctionSeparator + ownName;
}

/** Whether this is a function written inside another function, read where it's called. */
export function isNestedFunction(declaration: ts.Declaration): declaration is ts.FunctionDeclaration {
  return ts.isFunctionDeclaration(declaration) && !ts.isSourceFile(declaration.parent) && !ts.isModuleBlock(declaration.parent);
}

// The member an inner function is written in, past any functions holding it: a top-level function,
// a method, constructor or accessor, a field, a constant or a default export.
function declaringMemberOf(node: ts.Node): ts.Node {
  let current: ts.Node = node.parent;
  while (!ts.isSourceFile(current)) {
    if (isMember(current)) {
      return current;
    }

    current = current.parent;
  }

  return current;
}

function isMember(node: ts.Node): boolean {
  if (ts.isFunctionDeclaration(node)) {
    return !isNestedFunction(node);
  }

  if (ts.isVariableDeclaration(node)) {
    const statement = node.parent.parent;
    return ts.isVariableStatement(statement) && (ts.isSourceFile(statement.parent) || ts.isModuleBlock(statement.parent));
  }

  return ts.isMethodDeclaration(node)
    || ts.isConstructorDeclaration(node)
    || ts.isGetAccessorDeclaration(node)
    || ts.isSetAccessorDeclaration(node)
    || ts.isPropertyDeclaration(node)
    || ts.isExportAssignment(node);
}

// The arrow functions and function expressions written in a member, in order, leaving out the
// function a constant or default export holds, which is the member's own code.
function lambdasIn(declaring: ts.Node): ts.Node[] {
  const found: ts.Node[] = [];
  const own = ownFunctionOf(declaring);
  const visit = (node: ts.Node): void => {
    if ((ts.isArrowFunction(node) || ts.isFunctionExpression(node)) && node !== own) {
      found.push(node);
    }

    ts.forEachChild(node, visit);
  };
  ts.forEachChild(declaring, visit);
  return found;
}

function ownFunctionOf(declaring: ts.Node): ts.Node | undefined {
  if (ts.isVariableDeclaration(declaring) || ts.isPropertyDeclaration(declaring)) {
    return declaring.initializer;
  }

  if (ts.isExportAssignment(declaring)) {
    return declaring.expression;
  }

  return undefined;
}

function memberNameOf(declaring: ts.Node): string {
  if (ts.isConstructorDeclaration(declaring) && ts.isClassLike(declaring.parent) && declaring.parent.name !== undefined) {
    return declaring.parent.name.text;
  }

  const name = ts.getNameOfDeclaration(declaring as ts.Declaration);
  if (name === undefined) {
    return defaultName;
  }

  return name.getText();
}
