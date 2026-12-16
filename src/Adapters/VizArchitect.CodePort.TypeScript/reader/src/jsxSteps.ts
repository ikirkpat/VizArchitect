import * as ts from "typescript";

/**
 * JSX's decisions: inside a JSX expression, `{loading && <Spinner />}` renders the right side only
 * when the left holds, and `{error || <Fallback />}` only when it doesn't. Anywhere else `&&` and
 * `||` aren't decisions. A rendered component (`<StudentList />`) is a member use like any other.
 */

/** Whether this `&&` or `||` is written straight inside a JSX expression. */
export function isJsxDecision(node: ts.BinaryExpression): boolean {
  const operator = node.operatorToken.kind;
  if (operator !== ts.SyntaxKind.AmpersandAmpersandToken && operator !== ts.SyntaxKind.BarBarToken) {
    return false;
  }

  let parent = node.parent;
  while (ts.isParenthesizedExpression(parent)) {
    parent = parent.parent;
  }

  return ts.isJsxExpression(parent);
}

/** Whether the right side runs when the left doesn't hold (`||`), rather than when it does (`&&`). */
export function runsWhenFalse(node: ts.BinaryExpression): boolean {
  return node.operatorToken.kind === ts.SyntaxKind.BarBarToken;
}
