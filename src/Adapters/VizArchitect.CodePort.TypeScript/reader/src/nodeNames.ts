import * as path from "path";
import * as ts from "typescript";

/**
 * The names the map shows: a module is named after its file, a function, method or constructor
 * carries its parameter types so overloads can be told apart, and anything else its own name.
 */

/** A file's module name: its file name without the extension (`StudentList` for `StudentList.tsx`). */
export function moduleNameOf(filePath: string): string {
  const fileName = path.posix.basename(filePath);
  const firstDot = fileName.indexOf(".");
  if (firstDot <= 0) {
    return fileName;
  }

  return fileName.substring(0, firstDot);
}

/** The parameter types of a function-like declaration, as written, or as the checker gives them when not written. */
export function parameterTypesOf(declaration: ts.SignatureDeclaration, checker: ts.TypeChecker): string[] {
  return declaration.parameters.map(parameter => parameterTypeOf(parameter, checker));
}

/** A member's shown name: `listStudents(number)` for a function-like one, its name otherwise. */
export function memberNameOf(name: string, parameterTypes: string[] | null): string {
  if (parameterTypes === null) {
    return name;
  }

  return name + "(" + parameterTypes.join(", ") + ")";
}

/** The name progress shows for a member: its owner's name and its own, such as `students.listStudents`. */
export function progressNameOf(ownerName: string, name: string): string {
  return ownerName + "." + name;
}

function parameterTypeOf(parameter: ts.ParameterDeclaration, checker: ts.TypeChecker): string {
  let typeText: string;
  if (parameter.type !== undefined) {
    typeText = parameter.type.getText();
  } else {
    typeText = checker.typeToString(checker.getTypeAtLocation(parameter));
  }

  if (parameter.dotDotDotToken !== undefined) {
    return "..." + typeText;
  }

  return typeText;
}
