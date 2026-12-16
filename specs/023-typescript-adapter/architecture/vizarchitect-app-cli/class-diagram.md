# Class diagram: VizArchitect.App.Cli

The shared modules (CodePort, CodePort.TypeScript, Core) are the same as in the
[desktop class diagram](../vizarchitect-app-desktop/class-diagram.md). Only the CLI's own classes
are shown in full here.

```mermaid
classDiagram
  direction LR
  class Startup { Build() [CHANGED: AddTypeScriptCodeAdapter] }
  class BuildUnitCommands { add; edit; list; -AdapterOf() }
  class CodeCommands { generate; refresh-all; kinds }
  class CliText { AdapterOption [CHANGED: csharp or typescript] }
  class ServiceCollectionExtensions { [NEW] AddTypeScriptCodeAdapter() }
  class IOpenSystem { <<interface>> LanguageAdapters; AddBuildUnit(); EditBuildUnit(); GenerateCode() }
  class TypeScriptPlanningHelp { [NEW] }

  Startup ..> ServiceCollectionExtensions
  BuildUnitCommands --> IOpenSystem
  CodeCommands --> IOpenSystem
  BuildUnitCommands ..> CliText
  ServiceCollectionExtensions ..> TypeScriptPlanningHelp
```

The CLI's reference docs (`docs/cli/`) change too. See [doc-changes](../doc-changes.md) and
[flow 9](flows/9-reference.md).
