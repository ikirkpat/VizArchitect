# Module-Level Docs

Documentation for individual code modules. A module is a building block of code, such as a
project/assembly or package, that could be shared by multiple services. Even when only one
service uses it today, a module is written to be decoupled from that service. A project made
specifically for one service, such as that service's startup project or its own feature code,
isn't a module; it's documented in the service's [component-level view](../components/README.md)
instead.

Where the component-level views show how a service's building blocks fit together, a module doc
goes inside one of those blocks: how it is laid out, the patterns its code follows, and the rules
for changing it.

Each module gets one file, named after the module (e.g. `App.Data.Integration.md`).
[module.md.template](module.md.template) is the template each one starts from.

## Contents

- [VizArchitect.CodePort](VizArchitect.CodePort.md) — the language-neutral port Core reads code through: `ICodeAdapter` and the read result records (`src/Core/VizArchitect.CodePort`), used by VizArchitect.Core and implemented by VizArchitect.CodePort.Net.
- [VizArchitect.CodePort.Net](VizArchitect.CodePort.Net.md) — the C# language adapter, reading projects with MSBuild and Roslyn (`src/Adapters/VizArchitect.CodePort.Net`), used by VizArchitect.App.Desktop (for `AddCSharpCodeAdapter` only) and VizArchitect.CodePort.Net.IntegrationTests.
- [VizArchitect.CodePort.TypeScript](VizArchitect.CodePort.TypeScript.md) — the TypeScript language adapter, reading projects through a Node.js reader with a bundled TypeScript compiler (`src/Adapters/VizArchitect.CodePort.TypeScript`), used by VizArchitect.App.Desktop and VizArchitect.App.Cli (for `AddTypeScriptCodeAdapter` only) and VizArchitect.CodePort.TypeScript.IntegrationTests.
- [VizArchitect.Core](VizArchitect.Core.md) — the product logic shared by every front end: systems, components, build units, unsaved changes, the system folder and machine code location settings (`src/Core/VizArchitect.Core`), implementing VizArchitect.Core.Api; used by VizArchitect.App.Desktop only through that Api.
- [VizArchitect.Core.Api](VizArchitect.Core.Api.md) — the interfaces and DTOs front ends use to work with Core (`src/Core/VizArchitect.Core.Api`), used by VizArchitect.App.Desktop and implemented by VizArchitect.Core.
- [VizArchitect.Domain.Common](VizArchitect.Domain.Common.md) — the value types and errors shared across the app–Core boundary (`src/Core/VizArchitect.Domain.Common`), used by VizArchitect.Core, VizArchitect.Core.Api and VizArchitect.App.Desktop.
