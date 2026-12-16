/**
 * The keys of a TypeScript project's nodes. Paths are relative to the project's folder and use
 * `/`. `TypeScriptCodeKeys.cs` makes the same keys for planned items, so the two must stay in step.
 */

/** A folder: `folder:src/ui`. */
export function folderKey(path: string): string {
  return "folder:" + path;
}

/** A file: `file:src/ui/List.tsx`. */
export function fileKey(path: string): string {
  return "file:" + path;
}

/** A folder's namespace-kind copy, for grouping by namespace: `ns-folder:src/ui`. */
export function namespaceFolderKey(path: string): string {
  return "ns-folder:" + path;
}

/** A file's namespace-kind copy, for grouping by namespace: `ns-file:src/ui/List.tsx`. */
export function namespaceFileKey(path: string): string {
  return "ns-file:" + path;
}

/** A file's module: `module:src/ui/List.tsx`. */
export function moduleKey(filePath: string): string {
  return "module:" + filePath;
}

/**
 * A type in a file's module, by its name inside the module (`Shapes.Circle` for a type in a
 * namespace): `type:src/shapes.ts#Shapes.Circle`.
 */
export function typeKey(filePath: string, qualifiedName: string): string {
  return "type:" + filePath + "#" + qualifiedName;
}

/**
 * A member: `member:src/a.ts#Store.save(Item, number)` in a type, `member:src/a.ts#listStudents()`
 * in the module itself (an empty owner). A function, method or constructor carries its parameter
 * types; anything else passes null.
 */
export function memberKey(filePath: string, ownerName: string, name: string, parameterTypes: string[] | null): string {
  let key = "member:" + filePath + "#";
  if (ownerName !== "") {
    key += ownerName + ".";
  }

  key += name;
  if (parameterTypes !== null) {
    key += "(" + parameterTypes.join(", ") + ")";
  }

  return key;
}
