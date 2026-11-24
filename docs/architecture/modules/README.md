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

- [VizArchitect.Core](VizArchitect.Core.md) — the product logic shared by every front end: systems, components, unsaved changes, the system folder and machine code location settings (`src/Core/VizArchitect.Core`), used by VizArchitect.App.Desktop.
