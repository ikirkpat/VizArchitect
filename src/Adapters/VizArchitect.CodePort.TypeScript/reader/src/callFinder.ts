import * as ts from "typescript";
import { codeOf } from "./memberCode";
import { LinkJson } from "./output";
import { ReadProgress } from "./readProgress";
import { ShownMember } from "./symbolReader";
import { TargetResolver } from "./targetResolver";
import { canUseAMember, usedDeclarationOf } from "./usedMembers";

/**
 * Finds the members each shown member uses: calls, `new`, property and constant reads and writes,
 * and components rendered in JSX. Uses of hidden code of this project are followed through, so
 * what a hidden helper uses is credited to every shown member that reaches it.
 */
export class CallFinder {
  private readonly usesByDeclaration = new Map<ts.Declaration, ts.Declaration[]>();

  constructor(private readonly checker: ts.TypeChecker, private readonly targets: TargetResolver) {
  }

  /** The "calls" links that start at these members, telling progress each member as it's reached. */
  find(members: ShownMember[], progress: ReadProgress): LinkJson[] {
    const links: LinkJson[] = [];
    for (const member of members) {
      progress.reached(member.progressName);
      links.push(...this.linksFrom(member));
    }

    return links;
  }

  private linksFrom(member: ShownMember): LinkJson[] {
    const linksByTarget = new Map<string, LinkJson>();
    for (const used of this.reachedFrom(member.declaration)) {
      const target = this.targets.locate(used);
      if (target !== null && !linksByTarget.has(target.key)) {
        linksByTarget.set(target.key, { kind: "Calls", sourceKey: member.key, target: target });
      }
    }

    return Array.from(linksByTarget.values());
  }

  // Everything the source uses, going through hidden code of this project instead of stopping at
  // it. Each hidden declaration is visited once, so helpers calling each other end.
  private reachedFrom(source: ts.Declaration): ts.Declaration[] {
    const reached: ts.Declaration[] = [];
    const visited = new Set<ts.Declaration>([source]);
    const toVisit: ts.Declaration[] = [source];
    while (toVisit.length > 0) {
      const declaration = toVisit.pop()!;
      for (const used of this.usesOf(declaration)) {
        if (!this.targets.isHiddenHere(used)) {
          reached.push(used);
        } else if (!visited.has(used)) {
          visited.add(used);
          toVisit.push(used);
        }
      }
    }

    return reached;
  }

  private usesOf(declaration: ts.Declaration): ts.Declaration[] {
    const known = this.usesByDeclaration.get(declaration);
    if (known !== undefined) {
      return known;
    }

    const found: ts.Declaration[] = [];
    const code = codeOf(declaration);
    if (code !== undefined) {
      this.collectUses(code, found);
    }

    this.usesByDeclaration.set(declaration, found);
    return found;
  }

  private collectUses(node: ts.Node, found: ts.Declaration[]): void {
    if (canUseAMember(node)) {
      const used = usedDeclarationOf(node, this.checker);
      if (used !== null) {
        found.push(used);
      }
    }

    ts.forEachChild(node, child => this.collectUses(child, found));
  }
}
