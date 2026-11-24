# Architecture Documentation

This directory documents the system's architecture — how it is built and fits together, from the
services and how they talk to each other, down to the building blocks inside each service and
the test suites that check them.

For conventions on how code is written and organized *within* a codebase (naming, layering,
code style), see [docs/conventions](../conventions/README.md) instead.

## Contents

- [Service-Level Diagram](service-level-diagram.md) — the system's services, data stores, and
  external integrations, and how they connect. Start here.
- [Services](services.md) — a reference table of every deployable/runnable project: purpose,
  tech stack, source path, and how it's deployed.
- [External Dependencies](external-dependencies.md) — the databases, caches, storage, and
  third-party/external systems the platform depends on.
- [Components](components/README.md) — C4 Component-level views that decompose an individual
  service from the diagram above into its internal building blocks.
- [Modules](modules/README.md) — docs for individual code modules (a single project/assembly or
  package): how each is laid out and the conventions for working in it.
- [Test Suites](test-suites/README.md) — one directory per test suite: what its tests prove, how
  to write and organize them, their framework and infrastructure, and how to run them.
