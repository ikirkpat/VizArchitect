import * as ts from "typescript";
import { kindLabels } from "./kindLabels";
import { parameterTypesOf } from "./nodeNames";
import { isShownMember } from "./visibility";

/** One shown member of a type, as written: what it is called, its label and its parameter types. */
export interface TypeMember {
  declaration: ts.Declaration;
  name: string;
  kindLabel: string;
  parameterTypes: string[] | null;
}

const constructorName = "constructor";

/**
 * The shown members of a class, interface, enum or object-shaped type alias, in the order written:
 * a class's constructors, methods, fields and accessors (a getter and setter of one name come back
 * twice, under one name, for the caller to keep once), an interface's or type literal's properties
 * and methods, and an enum's values. Any other type alias has none.
 */
export function shownMembersOf(declaration: ts.Declaration, checker: ts.TypeChecker): TypeMember[] {
  if (ts.isClassDeclaration(declaration)) {
    return classMembersOf(declaration, checker);
  }

  if (ts.isInterfaceDeclaration(declaration)) {
    return signatureMembersOf(declaration.members, checker);
  }

  if (ts.isTypeAliasDeclaration(declaration) && ts.isTypeLiteralNode(declaration.type)) {
    return signatureMembersOf(declaration.type.members, checker);
  }

  if (ts.isEnumDeclaration(declaration)) {
    return declaration.members.map(member => memberOf(member, member.name.getText(), kindLabels.enumValue, null));
  }

  return [];
}

/**
 * Whether this function-like declaration is the body behind overload signatures, which callers
 * never see: only the signatures are shown.
 */
export function isOverloadBody(declaration: ts.SignatureDeclaration, siblings: readonly ts.Node[]): boolean {
  if (!("body" in declaration) || declaration.body === undefined) {
    return false;
  }

  const name = nameOf(declaration);
  return siblings.some(sibling => sibling !== declaration
    && sibling.kind === declaration.kind
    && nameOf(sibling as ts.SignatureDeclaration) === name);
}

function classMembersOf(declaration: ts.ClassDeclaration, checker: ts.TypeChecker): TypeMember[] {
  const members: TypeMember[] = [];
  for (const member of declaration.members) {
    if (!isShownMember(member)) {
      continue;
    }

    const shown = classMemberOf(member, declaration.members, checker);
    if (shown !== null) {
      members.push(shown);
    }
  }

  return members;
}

function classMemberOf(member: ts.ClassElement, siblings: readonly ts.ClassElement[], checker: ts.TypeChecker): TypeMember | null {
  if (ts.isConstructorDeclaration(member)) {
    if (isOverloadBody(member, siblings)) {
      return null;
    }

    return memberOf(member, constructorName, kindLabels.constructor, parameterTypesOf(member, checker));
  }

  if (ts.isMethodDeclaration(member)) {
    if (isOverloadBody(member, siblings)) {
      return null;
    }

    return memberOf(member, member.name.getText(), kindLabels.method, parameterTypesOf(member, checker));
  }

  if (ts.isPropertyDeclaration(member)) {
    return memberOf(member, member.name.getText(), kindLabels.field, null);
  }

  if (ts.isGetAccessorDeclaration(member) || ts.isSetAccessorDeclaration(member)) {
    return memberOf(member, member.name.getText(), kindLabels.property, null);
  }

  return null;
}

function signatureMembersOf(members: readonly ts.TypeElement[], checker: ts.TypeChecker): TypeMember[] {
  const shown: TypeMember[] = [];
  for (const member of members) {
    if (ts.isPropertySignature(member)) {
      shown.push(memberOf(member, member.name.getText(), kindLabels.property, null));
    } else if (ts.isMethodSignature(member)) {
      shown.push(memberOf(member, member.name.getText(), kindLabels.method, parameterTypesOf(member, checker)));
    }
  }

  return shown;
}

function memberOf(declaration: ts.Declaration, name: string, kindLabel: string, parameterTypes: string[] | null): TypeMember {
  return { declaration: declaration, name: name, kindLabel: kindLabel, parameterTypes: parameterTypes };
}

function nameOf(declaration: ts.SignatureDeclaration): string | undefined {
  if (declaration.name === undefined) {
    return undefined;
  }

  return declaration.name.getText();
}
