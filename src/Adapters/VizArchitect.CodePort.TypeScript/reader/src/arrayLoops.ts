import * as ts from "typescript";

/**
 * Array iterating methods given a callback, such as `items.map(item => <Row … />)`: each is a loop
 * over the array holding the callback's steps, everywhere, not only in JSX.
 */

/** A call to an array iterating method: the array, its callback and the call's other arguments. */
export interface ArrayLoop {
  array: ts.Expression;
  callback: ts.ArrowFunction | ts.FunctionExpression;
  otherArguments: ts.Expression[];
}

const iteratingMethods = new Set<string>([
  "map",
  "forEach",
  "filter",
  "reduce",
  "reduceRight",
  "some",
  "every",
  "find",
  "findIndex",
  "findLast",
  "findLastIndex",
  "flatMap",
]);

const arrayTypeNames = new Set<string>(["Array", "ReadonlyArray"]);

/** The array loop this call is, or null when it isn't one. */
export function arrayLoopOf(call: ts.CallExpression, checker: ts.TypeChecker): ArrayLoop | null {
  const callee = call.expression;
  if (!ts.isPropertyAccessExpression(callee) || !iteratingMethods.has(callee.name.text)) {
    return null;
  }

  const callback = call.arguments[0];
  if (callback === undefined || (!ts.isArrowFunction(callback) && !ts.isFunctionExpression(callback))) {
    return null;
  }

  if (!isArrayMethod(call, checker)) {
    return null;
  }

  return { array: callee.expression, callback: callback, otherArguments: call.arguments.slice(1) };
}

/** The loop's text: the callback's parameters and the array, such as `item of items`. */
export function loopTextOf(loop: ArrayLoop, textOf: (node: ts.Node) => string): string {
  const parameters = loop.callback.parameters.map(parameter => textOf(parameter.name)).join(", ");
  return parameters + " of " + textOf(loop.array);
}

// Whether the method called is the language's own array method, not one of the same name.
function isArrayMethod(call: ts.CallExpression, checker: ts.TypeChecker): boolean {
  const declaration = checker.getResolvedSignature(call)?.declaration;
  if (declaration === undefined || ts.isJSDocSignature(declaration)) {
    return false;
  }

  const owner = declaration.parent;
  return ts.isInterfaceDeclaration(owner) && arrayTypeNames.has(owner.name.text);
}
