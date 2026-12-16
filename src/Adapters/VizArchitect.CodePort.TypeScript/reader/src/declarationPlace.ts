import * as ts from "typescript";
import { memberKey, typeKey } from "./codeKeys";
import { memberLabelOf, typeLabelOf } from "./kindLabels";
import { memberNameOf, parameterTypesOf } from "./nodeNames";
import { NodeKind } from "./output";

/**
 * Where a type or member written outside this project sits in its own module: the types and
 * namespaces holding it, outermost first (a type is the last of its own holders), and for a
 * member the member itself. Gives the same keys and names the reader writes when it reads that
 * code as a project of its own.
 */
export interface DeclarationPlace {
  holders: ts.Declaration[];
  member: ts.Declaration | null;
}

/** A node's key and kind in its module. */
export interface PlacedKey {
  key: string;
  kind: NodeKind;
}

const constructorName = "constructor";

/** Where a declaration sits, or null when it's neither a type nor a member a map can show. */
export function placeOf(declaration: ts.Declaration): DeclarationPlace | null {
  if (memberLabelOf(declaration) !== null) {
    const holders = holdersOf(declaration.parent);
    if (holders === null) {
      return null;
    }

    return { holders: holders, member: declaration };
  }

  if (typeLabelOf(declaration) === null) {
    return null;
  }

  const holders = holdersOf(declaration);
  if (holders === null) {
    return null;
  }

  return { holders: holders, member: null };
}

/**
 * The key of each holder, outermost first, then of the member (or of the type, which is the last
 * holder), in the module at this path or name.
 */
export function keysAlong(modulePath: string, place: DeclarationPlace, checker: ts.TypeChecker): PlacedKey[] {
  const keys: PlacedKey[] = [];
  let ownerName = "";
  for (const holder of place.holders) {
    ownerName = qualified(ownerName, nameOf(holder));
    keys.push({ key: typeKey(modulePath, ownerName), kind: "Type" });
  }

  if (place.member !== null) {
    const name = memberNameIn(place.member);
    const parameterTypes = parameterTypesIf(place.member, checker);
    keys.push({ key: memberKey(modulePath, ownerName, name, parameterTypes), kind: "Member" });
  }

  return keys;
}

/** A holder's or member's shown name: a function-like member with its parameter types. */
export function shownNameOf(declaration: ts.Declaration, checker: ts.TypeChecker): string {
  if (memberLabelOf(declaration) === null) {
    return nameOf(declaration);
  }

  return memberNameOf(memberNameIn(declaration), parameterTypesIf(declaration, checker));
}

// The types and namespaces holding a declaration, outermost first, from this node up to its
// module; null when something else holds it (such as an object type written in a parameter).
function holdersOf(start: ts.Node): ts.Declaration[] | null {
  const holders: ts.Declaration[] = [];
  let current: ts.Node = start;
  while (!ts.isSourceFile(current)) {
    if (ts.isModuleDeclaration(current) && (ts.isStringLiteral(current.name) || isGlobalBlock(current))) {
      break;
    }

    if (isPassedThrough(current)) {
      current = current.parent;
      continue;
    }

    if (typeLabelOf(current as ts.Declaration) === null) {
      return null;
    }

    holders.unshift(current as ts.Declaration);
    current = current.parent;
  }

  return holders;
}

/** Whether this is a `declare global { … }` block. */
export function isGlobalBlock(declaration: ts.ModuleDeclaration): boolean {
  return (declaration.flags & ts.NodeFlags.GlobalAugmentation) !== 0;
}

// What sits between a declaration and what holds it: a namespace's block, the statement around a
// constant, or the object type of a type alias.
function isPassedThrough(node: ts.Node): boolean {
  if (ts.isTypeLiteralNode(node)) {
    return ts.isTypeAliasDeclaration(node.parent);
  }

  return ts.isModuleBlock(node) || ts.isVariableDeclarationList(node) || ts.isVariableStatement(node);
}

function nameOf(declaration: ts.Declaration): string {
  const name = ts.getNameOfDeclaration(declaration);
  if (name === undefined) {
    return "";
  }

  return name.getText();
}

function memberNameIn(declaration: ts.Declaration): string {
  if (ts.isConstructorDeclaration(declaration)) {
    return constructorName;
  }

  return nameOf(declaration);
}

function parameterTypesIf(declaration: ts.Declaration, checker: ts.TypeChecker): string[] | null {
  if (ts.isFunctionDeclaration(declaration)
    || ts.isMethodDeclaration(declaration)
    || ts.isMethodSignature(declaration)
    || ts.isConstructorDeclaration(declaration)) {
    return parameterTypesOf(declaration, checker);
  }

  return null;
}

function qualified(ownerName: string, name: string): string {
  if (ownerName === "") {
    return name;
  }

  return ownerName + "." + name;
}
