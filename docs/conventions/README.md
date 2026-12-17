# Conventions Documentation

This directory documents the coding conventions — naming, layering, testing, and
area-specific rules for how code should be written in this repo. Each doc here is the source of
truth for one convention area.

## Contents

- [Code Style](code-style.md) — language-agnostic conventions that apply anywhere in this repo.
- [C# Code Style](csharp-code-style.md) — C#-specific code conventions and design
  patterns, built on top of Code Style.
- [TypeScript Code Style](typescript-code-style.md) — TypeScript-specific code conventions, for
  the TypeScript adapter's Node reader, built on top of Code Style.
- [Service Architecture](service-architecture.md) — hard rules on creating/removing services, servers,
  libraries, and projects.

Testing conventions live with each test suite in
[docs/architecture/test-suites](../architecture/test-suites/README.md), which also holds the rules
for every suite, such as keeping every file a test needs tracked in git.

For system-level architecture (services, deployment, external dependencies) rather than
in-codebase conventions, see [docs/architecture](../architecture/README.md) instead.
