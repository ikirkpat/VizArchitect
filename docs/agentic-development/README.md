# Agentic Development Documentation

This directory documents how the projects's developers work *with* AI agents (Claude Code): the workflows the team uses, built on the harness's `mich-*` skills. It's about the development process, not the product.

For how code itself should be written, see [docs/conventions](../conventions/README.md). For the system's structure, see [docs/architecture](../architecture/README.md).

## Workflows

- [Request Development](workflows/request-development.md) — build a request (feature, story, or change) with the `mich-*` skills: `/mich-request` → `/mich-clarify-request` → `/mich-architect` → `/mich-tasks` (optional) → `/mich-implement`. It models the domain and designs the architecture up front.
- [Bug Fixing](workflows/bug-fixing.md) — take a bug from report to tested fix: `/mich-record-bug` → `/mich-debug` → `/mich-clarify-request` → `/mich-architect` → `/mich-tasks` (optional) → `/mich-implement`. The bug's version of the request-development flow: the two bug skills stand in for `/mich-request`.
- [Refactoring](workflows/refactoring.md) — restructure code without changing what the product does: `/mich-request-refactor` → `/mich-clarify-request` (if needed) → `/mich-architect` → `/mich-tasks` (optional) → `/mich-implement`. `/mich-request-refactor` stands in for `/mich-request`, gets your approval for any behavior change the refactor causes, and runs `/mich-architect` itself when nothing is open.
