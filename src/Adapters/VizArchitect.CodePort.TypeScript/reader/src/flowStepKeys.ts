import { BranchJson, StepJson } from "./output";

const separator = ".";

/**
 * Gives each step of a member's flow its key: its place in the flow, as the step's index and the
 * branch and index of every step holding it (`2`, `2.0.1`). The same code gives the same keys.
 */
export function withKeys(steps: StepJson[]): StepJson[] {
  return keyed(steps, "");
}

function keyed(steps: StepJson[], prefix: string): StepJson[] {
  return steps.map((step, index) => {
    const key = prefix + index;
    return { ...step, key: key, branches: keyedBranches(step.branches, key) };
  });
}

function keyedBranches(branches: BranchJson[], key: string): BranchJson[] {
  return branches.map((branch, index) => {
    const prefix = key + separator + index + separator;
    return { ...branch, steps: keyed(branch.steps, prefix) };
  });
}
