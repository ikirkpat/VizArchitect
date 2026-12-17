/**
 * What the reader writes to standard output: one JSON object per line. Progress lines come first,
 * in order, then exactly one result or problem line. The shapes mirror the records of
 * VizArchitect.CodePort in camelCase, with enum values as their .NET names, so the .NET side can
 * read them straight into those records.
 */

/** A node's language-neutral kind (`CodeNodeKind`). */
export type NodeKind = "Namespace" | "Folder" | "File" | "Type" | "Member";

/** A link's kind (`CodeLinkKind`). */
export type LinkKind = "Calls" | "Inherits" | "Implements";

/** A flow step's kind (`FlowNodeKind`). */
export type StepKind = "MemberUse" | "Decision" | "Loop" | "TryBlock" | "Exit" | "InnerFunction";

/** A stage of a read (`GenerationStage`). */
export type Stage = "LoadingProject" | "ReadingMembers" | "FindingCalls" | "FindingInheritance" | "ReadingMethodFlows";

/** Where a type or member is written (`CodeSpotInfo`). */
export interface SpotJson {
  filePath: string;
  line: number;
}

/** One node found (`CodeNodeInfo`). */
export interface NodeJson {
  key: string;
  kind: NodeKind;
  kindLabel: string;
  name: string;
  namespaceParent: string | null;
  folderParent: string | null;
  spot: SpotJson | null;
  details: Record<string, string> | null;
}

/** Where a link's far end is (`CodeTargetInfo`). */
export interface TargetJson {
  key: string;
  kind: NodeKind;
  projectPath: string | null;
  packageKey: string | null;
}

/** One link (`CodeLinkInfo`). */
export interface LinkJson {
  kind: LinkKind;
  sourceKey: string;
  target: TargetJson;
}

/** One package used, with only the nodes touched (`CodePackageInfo`). */
export interface PackageJson {
  key: string;
  name: string;
  version: string;
  isPlatform: boolean;
  nodes: NodeJson[];
}

/** One branch of a step (`CodeBranchInfo`). */
export interface BranchJson {
  label: string | null;
  steps: StepJson[];
}

/** One step of a flow (`CodeStepInfo`). */
export interface StepJson {
  key: string;
  kind: StepKind;
  target: TargetJson | null;
  text: string | null;
  name: string | null;
  line: number;
  branches: BranchJson[];
}

/** One member's flow (`CodeFlowInfo`). */
export interface FlowJson {
  member: string;
  steps: StepJson[];
}

/** Everything a read found (`CodeReadResult`, without its problem). */
export interface ResultJson {
  nodes: NodeJson[];
  links: LinkJson[];
  projectReferences: string[];
  packages: PackageJson[];
  flows: FlowJson[];
}

/** One progress report (`CodeReadProgress`). */
export interface ProgressJson {
  stage: Stage;
  memberName: string | null;
  memberNumber: number;
  memberTotal: number;
}

/** Writes one progress line. */
export function writeProgress(progress: ProgressJson): void {
  writeLine({ progress: progress });
}

/** Writes the projects line: the full paths of the linked projects known before reading starts. */
export function writeProjectsFound(projectPaths: string[]): void {
  writeLine({ projects: projectPaths });
}

/** Writes the result line, the last line of a read that worked. */
export function writeResult(result: ResultJson): void {
  writeLine({ result: result });
}

/** Writes the problem line, the last line of a read that didn't work, written for the user. */
export function writeProblem(problem: string): void {
  writeLine({ problem: problem });
}

function writeLine(line: object): void {
  process.stdout.write(JSON.stringify(line) + "\n");
}
