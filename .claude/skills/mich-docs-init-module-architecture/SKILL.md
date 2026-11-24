---
name: mich-docs-init-module-architecture
description: Generates a module-level doc for one shared code module — its project layout, the conventions and patterns its code follows, how it's tested, and its known gaps — by copying docs/architecture/modules/module.md.template to docs/architecture/modules/<module>.md and filling it in from the module's source code. Also lists the module in the modules index and in docs/architecture/services.md. Requires a module name and a source code directory. Use when documenting a shared module's internal conventions for the first time.
argument-hint: "<module name> <source code directory>"
metadata:
  author: "MiCH Development"
user-invocable: true
disable-model-invocation: false
---

# Mich Docs Init: Module Architecture

Read one module's source code and write a module-level doc for it: how it's laid out, the
conventions its code follows, and the rules for changing it. Where a component-level view (`docs/architecture/components/`) shows how a
service's building blocks fit together, a module doc goes inside one of those blocks, so that someone
changing the module knows the patterns to follow. Don't skip steps.

## User Input

```text
$ARGUMENTS
```

The input **MUST** supply both:

- **Module name** — the name of the module to document, usually its project, assembly, or
  package name, e.g. `App.Data.SIS`.
- **Source code directory** — the path to the module's source, relative to the repository root
  or absolute, e.g. `src/Backend/Data.SIS`.

If either one is missing, **stop and ask for it**. Don't infer it from the conversation, the
open file, the repository layout, or `services.md`, and don't suggest a guess. If the source code
directory doesn't exist, stop and say so.

## What Counts as a Module

A module is a building block of code, such as a project/assembly or package, that could be
shared by multiple services. Even when only one service uses it today, a module is written to be
decoupled from that service. A project made specifically for one service, such as that service's
startup project or its own feature code, isn't a module; it belongs in that service's
component-level view instead.

The full definition is at the top of `docs/architecture/modules/README.md`; it governs if it
differs from this one.

## The Template

The module doc starts from `docs/architecture/modules/module.md.template`.

A template is Markdown with placeholders wrapped in double curly braces, `{{like this}}`.
Everything outside double braces is **static content**: copy it through exactly as written. A
placeholder is **a prompt, not a value**: it says what to write in that spot. Text inside
`(ex. ...)` is an example from another project; never copy it unless it's true for this module.
A placeholder that says to remove itself when it doesn't apply is removed along with its
`(ex. ...)` text. Replace or remove every placeholder, and leave no prompt text behind.

If `docs/architecture/modules/module.md.template` doesn't exist, stop and say that the module
template is missing from the project's docs.

## Rules

- **Only document conventions the code actually follows.** A convention is a pattern you saw
  repeated across the module, not one instance of it, and not what a general convention doc says
  the code *should* do. Every name, path, class, folder, and library must come from something you
  read.
- **Show the evidence.** For each convention, point to a real file that follows it, or quote a
  short snippet from the code.
- **Explain why, when the code says why.** Take the reason for a rule from comments, specs,
  research notes, ADRs, commit messages, or the existing docs. If you can't find one, state the
  rule without inventing a reason.
- **Inconsistencies are findings, not conventions.** When the code follows a pattern in some
  places and breaks it in others, document the pattern the code mostly follows and record the
  inconsistency as an open question (see step 5). Don't pick a side the code doesn't.
- **If you can't determine something**, write `TBD` with a short note on what's missing and
  where it would be found.
- **Mark external libraries.** When the module wraps a package from outside the repository (a
  NuGet/npm package, a generated SDK), say so, and link its source if the project records where
  it lives.
- **Don't edit source code or the template.** Only write and edit the docs named below.

## Steps

### 1. Read the existing docs

Read whatever exists under `docs/architecture/`: `README.md`, `services.md`,
`open-questions.md`, `components/` (the README and each component's docs), and `modules/` (the
README, `module.md.template`, and any existing module docs). Also read the general conventions in
`docs/conventions/` and the project's `CLAUDE.md`/`AGENTS.md`.

From these, note:
- what the docs already say about this module: its row in `services.md`'s Shared Libraries
  table, and the component docs that mention it;
- what each template placeholder asks for;
- the general conventions that still apply underneath the module doc, so the doc can link them
  and cover only what's specific to this module.

Work out the doc's file name: the module name with any spaces replaced by hyphens, plus `.md`,
e.g. `App.Data.SIS` → `App.Data.SIS.md`. If `docs/architecture/modules/<name>.md` already
exists, stop and ask whether to overwrite it.

### 2. Confirm it's a module

Find every project in the repository that references this module, and read the module's own
references. Then check it against [What Counts as a Module](#what-counts-as-a-module).

If the code is clearly specific to one service (it's that service's startup project, it depends
on that service's own projects, or it holds that service's feature code), stop. Say why it
doesn't count as a module, and suggest `/mich-docs-init-component-architecture` for the service
instead. If it's borderline, such as decoupled code with only one consumer, say so and ask
whether to continue.

### 3. Investigate the module's source

Read the module broadly enough to see its patterns, not just its entry points:

1. **Project** — the project file (`.csproj`, `package.json`, ...), framework, and its
   references, noting which ones are external packages.
2. **Layout** — the top-level folders or sub-projects, what each holds, and the rules for how
   they relate: which part consumers may depend on, and which implementations are swapped by
   configuration.
3. **Patterns** — read several files of each kind (several repositories, several mappers,
   several handlers) and look for what repeats: how a feature splits across files, naming and
   type aliasing, how the module calls the external libraries it wraps, error handling and
   degrading on bad data, caching, pagination and batching, dependency rules between its parts,
   and how new types are registered for dependency injection.
4. **Reasons** — comments that explain a pattern, and any specs, research notes, or ADRs the
   code or docs point to.
5. **Tests** — where the module's tests live, how they mirror the source, and the fixtures,
   builders, and fakes they use instead of constructing objects or mocks by hand.
6. **Known gaps** — `TODO`/`FIXME` markers that recur with a shared tag, skipped tests, and
   placeholders standing in for missing behavior.

### 4. Write the module doc

1. Copy `docs/architecture/modules/module.md.template` to `docs/architecture/modules/<name>.md`.
2. Fill in every placeholder from what you found in steps 1–3, following
   [The Template](#the-template). Order the convention sections the way a newcomer would need
   them, starting with the ones that shape where new code goes.

### 5. Update the other docs

Only touch what concerns this module, and keep each file's existing static text, columns, and
formatting. If a file doesn't exist, skip it and say so in the report.

- **`modules/README.md`** — add a bullet to the Contents list:
  `- [<name>](<name>.md) — <what the module is> (<source path in backticks>), used by <its consumers>.`
  Keep the list in alphabetical order, and don't list `module.md.template`.
- **`services.md`** — make sure the module has a row in the Shared Libraries table, in the form
  described under Shared Libraries in
  [Architecture Docs Format](../mich-docs-init-component-architecture/architecture-docs-format.md):
  its name in backticks, its purpose, and every project that references it. If a row exists,
  correct anything the code contradicts.
- **Component docs** — where a service's `components.md` describes this module, add a link to
  the new module doc there. Don't otherwise change the component docs.
- **`open-questions.md`** — add a bullet for each inconsistency or unresolved finding from your
  investigation, naming the module and the files involved.
- **`docs/architecture/README.md`** — if it lists the module docs, add a link to the new one.

### 6. Check your work

- No `{{...}}` placeholders or `(ex. ...)` examples are left in the module doc, and the static
  content matches the template.
- Every convention is one the code repeats, and each points to a real file or quotes real code.
- Every path in the docs exists, and every class or folder named is real.
- Relative links resolve, including links to `docs/conventions/` and any specs.
- The module's name matches across the module doc, `modules/README.md`, and `services.md`.

## Report

Reply with:
- the files you created and updated;
- each `TBD` you left and what would resolve it;
- the open questions you recorded, one line each;
- anything you expected to update but couldn't, such as a missing `services.md`.
