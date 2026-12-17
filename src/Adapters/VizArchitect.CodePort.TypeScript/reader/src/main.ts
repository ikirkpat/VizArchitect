import { writeProblem, writeProgress, writeProjectsFound, writeResult } from "./output";
import { loadProject } from "./projectLoader";
import { readProject } from "./projectReader";

/** Reads the project at the path given as the only argument and writes what it found. */
function run(codePath: string): void {
  const loaded = loadProject(codePath);
  if ("problem" in loaded) {
    writeProblem(loaded.problem);
    return;
  }

  const result = readProject(loaded.project, writeProgress, writeProjectsFound);
  writeResult(result);
}

run(process.argv[2]);
