import { CallFinder } from "./callFinder";
import { ExternalNodes } from "./externalNodes";
import { FlowReader } from "./flowReader";
import { findInheritance } from "./inheritanceFinder";
import { ProgressJson, ResultJson } from "./output";
import { ProjectLinks } from "./projectLinks";
import { LoadedProject } from "./projectLoader";
import { ReadProgress } from "./readProgress";
import { readSymbols, sourceFilesOf } from "./symbolReader";
import { TargetResolver } from "./targetResolver";

/**
 * Reads a loaded project, stage by stage, reporting each stage with the number of shown members it
 * goes through, and each member as it's reached.
 */
export function readProject(project: LoadedProject, report: (progress: ProgressJson) => void): ResultJson {
  const checker = project.program.getTypeChecker();
  const symbols = readSymbols(project);
  const progress = new ReadProgress(report, symbols.members.length);
  const ownFiles = sourceFilesOf(project);
  const external = new ExternalNodes(ownFiles, checker);
  const links = new ProjectLinks(project);
  links.addImportsOf(ownFiles, checker);
  const targets = new TargetResolver(project, symbols.targets, external, links);

  progress.startStage("ReadingMembers");
  symbols.members.forEach(member => progress.reached(member.progressName));

  progress.startStage("FindingCalls");
  const calls = new CallFinder(checker, targets).find(symbols.members, progress);

  progress.startStageWithoutMembers("FindingInheritance");
  const inheritance = findInheritance(symbols.types, checker, targets);

  progress.startStage("ReadingMethodFlows");
  const flows = new FlowReader(checker, targets).flowsOf(symbols.members, progress);

  return {
    nodes: symbols.nodes,
    links: calls.concat(inheritance),
    projectReferences: links.references(),
    packages: external.packages(),
    flows: flows,
  };
}
