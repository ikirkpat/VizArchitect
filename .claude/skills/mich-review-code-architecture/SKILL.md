---
name: mich-review-code-architecture
description: Review a change set (a pull request, a commit range, or an area of the codebase) against the application's architecture conventions in docs/conventions/*architecture.md and the documented architecture in docs/architecture (plus domain naming in docs/domain), and comment each violation on the pull request if there is one. Use when asked to check a PR, branch, commits, or folder for layering, code-organization, endpoint-design, or architecture-doc problems.
---

# Review: Code Architecture

## User Input

```text
$ARGUMENTS
```

Arguments: `<change set> [--no-post [--out <path>]]` — see
[Arguments](../mich-review-change-set/review-procedure.md#arguments).

Dimension tag for findings and comments: `mich-review-code-architecture`.

## Governance

**Rules** — every file matching `docs/conventions/*architecture.md`, found by globbing at run time.
This skill does not know the application's architecture; everything it checks comes from these docs
and the references below. If no convention docs exist, skip steps 2–5 and check only against the
reference docs.

Each doc's intro states its scope (for example, backend code only, or the whole repo). Apply each
doc only to the code it says it covers.

**Reference for the current architecture** — `docs/architecture/**` (start at its `README.md`). Use
it to learn the layers, components, and boundaries, and to tell whether the change set changes the
documented architecture.

**Reference for domain concepts** — `docs/domain/**`. Use it to check names and meanings of domain
concepts the change set adds or changes.

**Rule that keeps those docs current** — if a convention doc requires architectural changes or domain-concept changes to update `docs/architecture/` or
`docs/domain/` in the same change, cite that rule when a doc update is missing. If no written rule
requires it, a missing doc update is not a finding.

**Not this skill's job:** any architecture rule that
[Who owns which rule](../mich-review-change-set/review-procedure.md#who-owns-which-rule) assigns to
another skill (for example, a rule about which layer authorization lives in, owned by
`mich-review-authorization`).

## Steps

Follow the [shared review procedure](../mich-review-change-set/review-procedure.md) with these
additions.

1. **Resolve and scope** the change set (procedure steps 1–2), and load the docs above (step 3).
   Read every section of each convention doc, including any subsections on endpoint or API design.
   From the docs and `docs/architecture/`, write down in your working notes:
   - the layers (or modules, components) and where each lives in the source tree, plus the allowed
     dependency directions between them — confirm against the project/package references in the
     repo if something doesn't fit;
   - where interfaces and their implementations belong;
   - how code must be organized into folders (by feature, by layer, …) and any stated exceptions;
   - rules for endpoint/API design, and where cross-cutting concerns (e.g. duplicate-request or
     concurrency handling) belong;
   - rules about adding or removing services, servers, libraries, projects, or deployables.

   Do not add rules the docs don't state.
2. **Layering.** For each changed file, place it in a layer, then check:
   - **Dependencies point the allowed way.** Look at new imports, constructor parameters, and
     project/package reference changes for a dependency the docs forbid — e.g. inner layers using
     data-access, framework, or HTTP-client types, or entry points holding business rules instead of
     delegating them.
   - **Interfaces and implementations sit where the docs say.**
   - **Logic sits in the layer the docs assign it to.** Where the docs say a boundary isn't always
     sharp, only flag clear cases.
3. **Code organization.** New files go where the docs' organization rules put them (e.g. a feature
   folder rather than a pattern folder such as `Models/` or `Services/`, if that's what the docs
   require). Check related classes are kept together the way the docs describe, and respect any
   stated limitations or exceptions.
4. **Endpoint/API design.** For new or changed routes, verbs, or other entry points, check them
   against the docs' endpoint rules, and check cross-cutting handling sits where the docs say it
   belongs.
5. **Service and project rules.** If the change set adds or removes a service, server, library,
   project, or deployable (new or removed project files, deploy configs, container definitions),
   check it against the docs' rules. If a rule requires someone's approval, you can't see that from
   code — check the PR description, commits, and linked Jira. If there's no sign it was approved,
   raise it as a finding asking the author to confirm approval (options: link the approval in the
   PR, or fold the code into an existing project).
6. **Compare with the documented architecture.** Decide whether the change set makes an
   architectural change: a deployable service or shared library added/removed/renamed; a new or
   changed service-to-service or external-system call; a data store or external dependency
   added/removed; a new or moved component in a `docs/architecture/` view; any other change to
   structure, boundaries, or integration points. Then:
   - If it does and `docs/architecture/` isn't updated in the same change set, and a written rule
     requires that → finding (`"file": null` unless one file clearly introduces it), citing the rule.
   - If the code contradicts what the docs describe (e.g. one component calling an external system
     the docs say only another component talks to) → finding with two options: change the code to
     fit the documented architecture, or update `docs/architecture/` if the new shape is intended.
   - If the change set edits `docs/architecture/`, check the edits match the code.
7. **Compare with the domain docs.** If the change set adds a domain concept (usually a new type in
   the domain layer), renames one, or changes what one means, check `docs/domain/`: the name should
   match the documented concept (watch for any documented naming collisions and legacy vs. current
   terms), and a new or changed concept needs a matching doc update in the same change when a
   written rule requires it.
8. **Verify, write suggestions, and post or return** (procedure steps 5–7).
