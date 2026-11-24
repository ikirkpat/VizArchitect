---
name: mich-architect
description: Designs the plan for turning a request into code, from the outcome of mich-request (in the conversation or a spec directory). Writes up each architecture decision (a choice with several valid options, or none that follows the conventions) and asks the user about each one before finishing the design. Use whenever you are designing a plan for how a request, feature, story, or bug fix will be implemented, before any code is written.
---

<!--
Authoring constraints for this skill:
- Keep it short and succinct.
- Reference docs/skills; don't rehash their content.
- Add only what's asked. Ask before adding anything else.
- Keep it project agnostic; no coupling to MiRead.
-->

# Architect

## User Input

```text
$ARGUMENTS
```

Required:
- The outcome of the `mich-request` skill: a spec directory containing its `request.md`, or, if
  no directory is given, its report already in the conversation. If neither is found, stop and
  tell the user to run `/mich-request` first.

**Gate**: read the **Completion checks** section of the `mich-request` outcome. Don't run the
checks again. If any item is unchecked (`[ ]`), or the section is missing, stop before step 1,
list those items, and tell the user to run `/mich-clarify-request` first.

**Bug fixes**: if the request came from `mich-debug`, also read its root cause record:
`root-cause.md` next to `request.md`, or, with no directory, the root cause record in the
conversation. The request is business-only, so this record is where the technical findings (the
root cause, its evidence and `Suspected Code Paths`) live.

Optional:
- `--context`: output in context mode. Defaults to file mode. See [Output](#output).

## Steps

### 1. Design the architecture

Determine the architectural approach that will best enable the request being made, built on the domain model from the `mich-request` outcome, while adhering to the non-functional requirements from the `mich-request` outcome. Reference current architecture and conventions in `docs/architecture` and `docs/conventions` to drive the design. For a bug fix, design the fix to remove the root cause, starting from its `Suspected Code Paths`.

Read the existing code behind each action marked A (already implemented) or B (needs to change) in
the `mich-request` outcome, to learn what's there to reuse, extend or change. The code shows what
exists; `docs/conventions` and `docs/architecture` still decide what's allowed. Don't copy a
pattern from the code that the conventions don't allow.

Specifically design for the following in order:

1. The services involved and their dependencies on eachother.
2. The code modules involved and their dependencies on eachother.
3. The classes, interfaces and functions involved and their dependencies on eachother.

Prefer architectural approaches that adhere to the conventions already set in the project.

### 2. Make the architecture decisions

Read and follow [decisions.md](decisions.md). It covers every architectural choice that has
several valid options, or none that follows the conventions: write each one up, ask the user about
them one at a time (or pick the recommended option when headless), and record the answers. Then
finish the design from the chosen options.

### 3. Run the completion checks

Check the outcome against these, in order:

- **C1**: every action in the `mich-request` outcome has a flow chart, except the actions a
  deferred decision affects.
- **C2**: every domain concept those actions touch is in a class diagram or ER diagram.
- **C3**: every endpoint in a flow chart is in its service's API contract, and every endpoint in
  an API contract is in a flow chart.
- **C4**: every `docs/architecture/` change the design implies is in the architecture doc changes.
- **C5**: the design follows `docs/conventions/` and `docs/architecture/`, except where a decided
  decision chose otherwise.
- **C6**: no decision is deferred.

When a check fails, fix the outcome (add the missing flow, diagram entry, contract entry or doc
change; turn an unrecorded departure from the conventions into a decision) and check again. Only
C6 can't be fixed here: a deferred decision needs the user, by running `/mich-architect` again.

Record each check as `- [x] C<n> <check>` when it passes, or `- [ ] C<n> <check>` with what still
fails. The next steps (`/mich-tasks`, `/mich-implement`) don't run these checks again. They only
read this list.

## Output

The plan is made of these artifacts:

- **System architecture**: the services involved and how they interact. Mostly one Mermaid
  flowchart, with short text only to point out nuances. Then the **Decisions** table (see
  [decisions.md](decisions.md), or `None`) and the **Completion checks** (the step 3 list, then
  what was fixed while checking, or `None`).
- **Per changed service**:
  - **Class diagram** (`classDiagram`): one diagram merging every action in the service, so
    shared code shows once. Show interfaces/ports, not their concrete adapters.
  - **Entity relationship diagram** (`erDiagram`): one diagram merging every table the service's
    actions touch. Omit it if the service touches no database.
  - **API contract**: one entry per endpoint the service's actions add, change or remove: method
    and route, request shape (route and query parameters, body fields), response shape per success
    status code, and error status codes. For a changed endpoint, show only what changes and sum up
    the rest in one line. Field names and types only, no prose. Omit it if no endpoint changes.
  - **Flow chart** (`flowchart`) per action: the path from the user or caller through each layer
    to the data store or external API and back, with nodes grouped into subgraphs by layer.
- **Architecture doc changes**: the updates `docs/architecture/` needs, following the layout in
  its `README.md`.
  - **New** service, shared module or test suite: don't draft its docs. Write the skill invocation
    that creates them, with its planned name and source directory:
    - service: `/mich-docs-init-component-architecture "<service>" <source dir>`
    - shared module: `/mich-docs-init-module-architecture "<module>" <source dir>`
    - test suite: `/mich-docs-init-test-suite "<description of the suite>"`
  - **Changed or removed** service, module, data store, external system or integration: per
    file, each section that changes, with its new content written as that file's template asks:
    - `services.md`, `service-level-diagram.md`, `external-dependencies.md`: the rows, nodes,
      arrows and entries, in the form the `mich-docs-init-component-architecture` skill's
      `architecture-docs-format.md` gives.
    - `components/<service>/<file>.md`: the sections of that file's `component.template/` template.
    - `modules/<module>.md`: the sections of `module.md.template`.
  - A change inside one service's logic needs no architecture doc change.

Keep diagrams and contracts scan-at-a-glance: minimal labels, no full signatures, no test code.
Mark what is new, changed, or removed (e.g. `[NEW]`, `[CHANGED]`, `[REMOVED]`).

- **Context mode** (`--context`): print the decision write-ups as step 2 goes, then the artifacts in
  the order above. Write no files.
- **File mode** (default): write them in the spec directory (ask where if none was given):

  ```text
  architecture/
    decisions/
      <question-short-name>/
        question.md
        <option-short-name>.md
    system-architecture.md
    <service>/
      class-diagram.md
      entity-relationship-diagram.md
      api-contract.md
      flows/<action>.md
    doc-changes.md
  ```

The only other files it may change are the conventions docs, for a headless exception (see
[decisions.md](decisions.md)), and the `mich-request` outcome, for a product question (likewise).
