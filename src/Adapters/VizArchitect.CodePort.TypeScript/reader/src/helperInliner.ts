import * as ts from "typescript";
import { codeOf, flowBodiesOf } from "./memberCode";

/**
 * Puts what a hidden helper of the project does in line, where it's called, as if written there.
 * A helper already being put in line further up the same path is skipped, so helpers calling
 * themselves or each other end.
 */
export class HelperInliner {
  private readonly onPath = new Set<ts.Declaration>();

  /** Walks the helper's code with `walk`, unless it has none or is already on the path; gives whether it did. */
  inline(helper: ts.Declaration, walk: (code: ts.Node) => void): boolean {
    const code = codeToInline(helper);
    if (code.length === 0 || this.onPath.has(helper)) {
      return false;
    }

    this.onPath.add(helper);
    try {
      code.forEach(walk);
    } finally {
      this.onPath.delete(helper);
    }

    return true;
  }
}

// A helper's flow bodies, or for one with no flow (such as a constructor) its code.
function codeToInline(helper: ts.Declaration): ts.Node[] {
  const bodies = flowBodiesOf(helper);
  if (bodies.length > 0) {
    return bodies;
  }

  const code = codeOf(helper);
  if (code === undefined) {
    return [];
  }

  return [code];
}
