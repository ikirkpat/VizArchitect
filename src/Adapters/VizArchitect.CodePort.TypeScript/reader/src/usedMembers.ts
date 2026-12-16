import * as ts from "typescript";
import { resolved } from "./visibility";

/**
 * Which spots in code use a member, and which member: a function, method, constructor, property,
 * field, accessor, constant or enum value, as declared. Rendering a component in JSX
 * (`<StudentList />`) uses it; an HTML element (`<div>`) uses nothing. Shared by the "calls" links
 * and method flows, so both count the same uses.
 */

/** Whether this node can name a member it uses. */
export function canUseAMember(node: ts.Node): boolean {
  return ts.isIdentifier(node) || ts.isPrivateIdentifier(node) || ts.isNewExpression(node);
}

/**
 * The declaration of the member this node uses, or null when it uses no member a map can show
 * (a local, a parameter, a type, or a name that is being declared rather than used).
 */
export function usedDeclarationOf(node: ts.Node, checker: ts.TypeChecker): ts.Declaration | null {
  if (ts.isNewExpression(node)) {
    return constructedBy(node, checker);
  }

  if (!isUse(node)) {
    return null;
  }

  const call = callNamedBy(node);
  if (call !== undefined) {
    const signature = checker.getResolvedSignature(call)?.declaration;
    if (signature !== undefined && !ts.isJSDocSignature(signature) && isMemberDeclaration(signature)) {
      return signature;
    }
  }

  const symbol = checker.getSymbolAtLocation(node);
  if (symbol === undefined) {
    return null;
  }

  const declaration = declarationOf(resolved(symbol, checker));
  if (declaration === undefined || !isMemberDeclaration(declaration)) {
    return null;
  }

  return declaration;
}

// `new Store()`: the constructor called, or the class itself when it declares none.
function constructedBy(node: ts.NewExpression, checker: ts.TypeChecker): ts.Declaration | null {
  const signature = checker.getResolvedSignature(node)?.declaration;
  if (signature !== undefined && !ts.isJSDocSignature(signature) && ts.isConstructorDeclaration(signature)) {
    return signature;
  }

  const symbol = checker.getSymbolAtLocation(node.expression);
  if (symbol === undefined) {
    return null;
  }

  const declaration = declarationOf(resolved(symbol, checker));
  if (declaration === undefined || !ts.isClassDeclaration(declaration)) {
    return null;
  }

  return declaration;
}

// Whether this identifier uses something, rather than declaring it, naming a type, or closing a
// JSX element (whose opening already counts), and isn't an HTML element's name.
function isUse(node: ts.Node): boolean {
  if (!ts.isIdentifier(node) && !ts.isPrivateIdentifier(node)) {
    return false;
  }

  // The compiler also names `x.y` as a declaration (for JavaScript's `x.y = …`), but it's a use.
  const parent = node.parent;
  if (!ts.isPropertyAccessExpression(parent) && ts.getNameOfDeclaration(parent as ts.Declaration) === node) {
    return false;
  }

  if (ts.isImportSpecifier(parent) || ts.isExportSpecifier(parent) || ts.isJsxClosingElement(parent)) {
    return false;
  }

  if (ts.isJsxOpeningLikeElement(parent) && parent.tagName === node && isHtmlElementName(node.text)) {
    return false;
  }

  return !isInType(node);
}

// The call this node names the function or method of: `save(…)` or `store.save(…)`.
function callNamedBy(node: ts.Node): ts.CallExpression | undefined {
  let callee: ts.Node = node;
  if (ts.isPropertyAccessExpression(node.parent) && node.parent.name === node) {
    callee = node.parent;
  }

  if (ts.isCallExpression(callee.parent) && callee.parent.expression === callee) {
    return callee.parent;
  }

  return undefined;
}

function isInType(node: ts.Node): boolean {
  let current: ts.Node | undefined = node.parent;
  while (current !== undefined && !ts.isSourceFile(current) && !ts.isBlock(current)) {
    if (ts.isTypeNode(current) && !ts.isExpressionWithTypeArguments(current)) {
      return true;
    }

    current = current.parent;
  }

  return false;
}

// JSX treats a lowercase tag, or one with a dash, as an HTML element.
function isHtmlElementName(name: string): boolean {
  const first = name.charAt(0);
  return first === first.toLowerCase() || name.includes("-");
}

function declarationOf(symbol: ts.Symbol): ts.Declaration | undefined {
  if (symbol.valueDeclaration !== undefined) {
    return symbol.valueDeclaration;
  }

  return symbol.declarations?.[0];
}

// Whether a declaration is something a map shows as a member: a module's or namespace's function
// or constant (not a local), or a member of a type.
function isMemberDeclaration(declaration: ts.Declaration): boolean {
  if (ts.isVariableDeclaration(declaration)) {
    return isTopLevel(declaration);
  }

  return ts.isFunctionDeclaration(declaration)
    || ts.isMethodDeclaration(declaration)
    || ts.isMethodSignature(declaration)
    || ts.isConstructorDeclaration(declaration)
    || ts.isPropertyDeclaration(declaration)
    || ts.isPropertySignature(declaration)
    || ts.isGetAccessorDeclaration(declaration)
    || ts.isSetAccessorDeclaration(declaration)
    || ts.isEnumMember(declaration)
    || ts.isExportAssignment(declaration);
}

// A constant declared at the top of a file or namespace, not inside a function.
function isTopLevel(declaration: ts.VariableDeclaration): boolean {
  const statement = declaration.parent.parent;
  return ts.isVariableStatement(statement) && (ts.isSourceFile(statement.parent) || ts.isModuleBlock(statement.parent));
}
