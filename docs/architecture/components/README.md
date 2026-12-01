# Component-Level Views

Component-level ([C4](https://c4model.com/) "Component" diagrams) documentation for individual
services from the [service-level view](../service-level-diagram.md) — one level deeper than
treating a service as a single box, showing the internal building blocks that collaborate inside
it and how they're wired together.

Each subdirectory covers one service/container, or a tightly-coupled pair/pipeline of them where
splitting the two wouldn't make sense on its own. [component.template](component.template/) is
the template each one starts from (see the `mich-docs-init-component-architecture` skill).

- [vizarchitect-app-cli](vizarchitect-app-cli/README.md) — the VizArchitect command-line app for AI agents (`src/Apps/VizArchitect.App.Cli`).
- [vizarchitect-app-desktop](vizarchitect-app-desktop/README.md) — the VizArchitect desktop app (`src/Apps/VizArchitect.App.Desktop`).
