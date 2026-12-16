import * as ts from "typescript";
import { withKeys } from "./flowStepKeys";
import { flowBodiesOf } from "./memberCode";
import { FlowJson } from "./output";
import { ReadProgress } from "./readProgress";
import { StatementSteps } from "./statementSteps";
import { ShownMember } from "./symbolReader";
import { TargetResolver } from "./targetResolver";

/**
 * Reads the method flow of every shown member with code: what it does, step by step in the order
 * it's written.
 */
export class FlowReader {
  private readonly steps: StatementSteps;

  constructor(checker: ts.TypeChecker, targets: TargetResolver) {
    this.steps = new StatementSteps(checker, targets);
  }

  /** The flows of these members that have code, telling progress each member as it's reached. */
  flowsOf(members: ShownMember[], progress: ReadProgress): FlowJson[] {
    const flows: FlowJson[] = [];
    for (const member of members) {
      progress.reached(member.progressName);
      const bodies = flowBodiesOf(member.declaration);
      if (bodies.length > 0) {
        flows.push({ member: member.key, steps: withKeys(this.steps.stepsOf(bodies)) });
      }
    }

    return flows;
  }
}
