# System architecture: show progress while code is generated

No new services, projects or data stores. Progress flows in memory, inside each app's process,
from the language adapter, through Core, to the app that started the run.

```mermaid
flowchart LR
  subgraph Desktop["VizArchitect.App.Desktop [CHANGED]"]
    DVM["SystemMapViewModel + GenerationProgressViewModel\nloading screen"]
  end
  subgraph Cli["VizArchitect.App.Cli [CHANGED]"]
    CC["code generate / refresh-all"] --> PL["ProgressLog → stderr"]
  end
  subgraph CoreLib["VizArchitect.Core [CHANGED]"]
    API["IOpenSystem.GenerateCode / RefreshAllCode\n(progress) [CHANGED]"] --> GEN["CodeGeneration → GenerationRun\nadds build unit X of Y"]
  end
  subgraph Port["VizArchitect.CodePort [CHANGED]"]
    ICA["ICodeAdapter.Read(path, progress)"]
  end
  subgraph Net["VizArchitect.CodePort.Net [CHANGED]"]
    CS["CSharpCodeAdapter\nreports stages + members"]
  end
  Code[("The user's code")]

  DVM -- "GenerateCode(units, progress)" --> API
  CC -- "GenerateCode / RefreshAllCode(progress)" --> API
  GEN -- "Read(path, progress)" --> ICA --> CS --> Code
  CS -. "CodeReadProgress" .-> GEN
  GEN -. "GenerationProgressDto" .-> DVM
  GEN -. "GenerationProgressDto" .-> PL
```

Nuances:

- **No rate limit** (D3). Every stage start and every member is reported. The CLI writes every
  one to standard error; the desktop keeps only the latest and posts at most one update to the UI
  thread at a time.
- **Standard output is unchanged.** The CLI writes the log to standard error, so the one JSON (or
  `--text`) answer on standard output stays exactly as it is.
- **The build unit total is the run's total right then:** build units read, plus the one being
  read, plus those still queued. It rises when the run adds a build unit.
- **`GenerationStage`** goes in `VizArchitect.Domain.Common`, since it crosses both the port and
  Core.Api (like `FlowNodeKind`).
- **The CLI's reference docs** (`docs/cli/`) are updated in the same change, as the CLI
  conventions require: `code generate` and `code refresh-all` now write a progress log to
  standard error.

## Decisions

| ID | Question | Write-up | Status |
|---|---|---|---|
| D1 | How does a language adapter report its progress to Core? | [adapter-progress-port](decisions/adapter-progress-port/question.md) | Decided: `IProgress<CodeReadProgress>` parameter |
| D2 | How does generation progress get from Core to the apps? | [progress-to-apps](decisions/progress-to-apps/question.md) | Decided: progress parameter |
| D3 | Where does the "once a second" rule for members live? | [progress-rate-limit](decisions/progress-rate-limit/question.md) | Decided: rule dropped, amended |

## Completion checks

- [x] C1 every action in the `mich-request` outcome has a flow chart, except the actions a
  deferred decision affects.
- [x] C2 every domain concept those actions touch is in a class diagram or ER diagram.
- [x] C3 every endpoint in a flow chart is in its service's API contract, and every endpoint in an
  API contract is in a flow chart. (No endpoints; the Core.Api change is in Core's API contract.)
- [x] C4 every `docs/architecture/` change the design implies is in the architecture doc changes.
- [x] C5 the design follows `docs/conventions/` and `docs/architecture/`, except where a decided
  decision chose otherwise.
- [x] C6 no decision is deferred.

**Fixed while checking:** the CLI's `InvocationConfiguration.Error` points at standard output
today, so the log gets its own writer (`CommandCall.Log`, from `Console.Error`) and doesn't reuse
it. Dropping the rate rule (D3) was carried back into `request.md` (OQ6, breakdown 3.4 and 4.5,
the behavior and the non-functional requirements). Action → flow map: 1 and 2 →
[core/start-and-report](vizarchitect-core/flows/start-and-report-progress.md), 3 →
[desktop/show-progress](vizarchitect-app-desktop/flows/show-progress.md), 4 →
[cli/log-progress](vizarchitect-app-cli/flows/log-progress.md), 5 →
[core/failures](vizarchitect-core/flows/failures.md).
