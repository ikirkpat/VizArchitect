---
name: mich-docs-init-component-architecture
description: Generates a C4-inspired component-level view of one service — a component diagram, a traced request flow, a components reference, the service's architecture conventions, and open questions — by copying docs/architecture/components/component.template/ to docs/architecture/components/<component>/ and filling it in from that service's source code. Also adds the service to docs/architecture/services.md, service-level-diagram.md, and external-dependencies.md. Requires a component name and a source code directory. Use when documenting a service's internal architecture for the first time.
argument-hint: "<component name> <source code directory>"
metadata:
  author: "MiCH Development"
user-invocable: true
disable-model-invocation: false
---

# Mich Docs Init: Component Architecture

Read one service's source code and write a component-level view of it, inspired by the
[C4 model](https://c4model.com/)'s Component diagram. The service-level view treats the service
as a single box; this view goes one level deeper and shows the building blocks inside that box
and how they're wired together. Then add the service to the service-level docs so the two views
agree. Don't skip steps.

## User Input

```text
$ARGUMENTS
```

The input **MUST** supply both:

- **Component name** — the name of the service to document, e.g. `Core Backend` or `cache-job`.
- **Source code directory** — the path to the service's source, relative to the repository root
  or absolute, e.g. `src/App/Backend/Api/Core`.

If either one is missing, **stop and ask for it**. Don't infer it from the conversation, the
open file, the repository layout, or `services.md`, and don't suggest a guess. If the source code
directory doesn't exist, stop and say so.

## Terminology

"Service" and "component" name the same thing here. Use **component** when speaking in terms of
the C4 model (the component-level view, the component diagram, the component docs directory), and
**service** when speaking in terms of the system's architecture (`services.md`, the
service-level diagram, what the service does and how it's deployed). Inside the component docs,
the building blocks that make up the service are also called **components**, as in C4.

## The Template

The component docs start from the template folder
`docs/architecture/components/component.template/`, which holds six templates:

| Template | Becomes |
|---|---|
| `README.md.template` | `README.md` — what the view covers, contents, and an At a Glance summary of the architectural style |
| `component-diagram.md.template` | `component-diagram.md` — the static component diagram, its caveats, and one request traced end to end |
| `components.md.template` | `components.md` — reference detail for every component in the diagram |
| `conventions.md.template` | `conventions.md` — the service's architecture conventions: how its interface is designed, how its code is organized, and the design patterns it uses |
| `authorization.md.template` | `authorization.md` — how callers are represented for authorization, where checks live and are triggered, how failures are reported, and how authorization is tested |
| `open-questions.md.template` | `open-questions.md` — ambiguities and findings worth confirming with the team |

A template is Markdown with placeholders wrapped in double curly braces, `{{like this}}`.
Everything outside double braces is **static content**: copy it through exactly as written. A
placeholder is **a prompt, not a value**: it says what to write in that spot. Text inside
`(ex. ...)` is an example from another project; never copy it unless it's true for this service.
Replace every placeholder, including any `(ex. ...)` text, and leave no prompt text behind.

If `docs/architecture/components/component.template/` doesn't exist, stop and say that the
component template is missing from the project's docs.

## The Conventions Doc

`conventions.md` is a guide, not a record. It tells someone writing new code in this service the
patterns, rules, and conventions to follow, so it describes each one in general terms: what the
pattern is, when it applies, and why, if the code or docs say why. It doesn't catalog where the
code follows it. The rest of the component docs are the record of what's in the service; this doc
is how to add to it.

- **State the pattern, not its instances.** Write "a page's scoping ids go in the route", not a
  list of the routes that do it. Leave out counts ("24 controllers ..."), inventories of
  endpoints, classes, or folders, and paths to the files that follow a pattern.
- **Use examples only to make a pattern clear.** A short example, such as a route shape, a
  naming template like `<UseCase>Command`, or a few lines of code, belongs where the pattern
  would be hard to follow without one. Use placeholders (`<Area>`, `{id}`) in place of real names
  wherever they make the shape clearer, and pick one example, not several.
- **Name a path only when it's part of the rule.** "Shared contracts go in
  `Endpoints/SharedContracts/`" is a rule about where new code goes, so the path stays. "For
  example, see `TeacherCaseloadController.cs`" is a pointer to an instance, so it goes.
- **Write exceptions as rules too.** An exception to a pattern belongs here when it's a rule of
  its own, with a condition someone can apply ("internal admin pages return HTML, not JSON"). A
  one-off place where the code breaks a pattern isn't a convention: record it in Open Questions
  instead.
- **Only document patterns the code actually follows.** A pattern is something the code repeats,
  which you confirmed by seeing it in several places. You verify it against instances; you just
  don't list them.

## Rules

- **Only state what you verified in the code.** Every name, path, class, folder, framework,
  config key, and relationship must come from something you read. Don't invent components or
  connections, and don't describe what a convention says the code *should* look like.
- **Unverified or ambiguous findings go to Open Questions**, phrased as observations worth
  confirming with the team, not as fact. Dead code, drift from documented conventions, config
  that looks live but isn't, and behavior hidden inside an external package all belong there.
- **If you can't determine something**, write `TBD` with a short note on what's missing and
  where it would be found.
- **Name real files.** Point to actual paths (in backticks) so a reader can go from a box in the
  diagram to the code behind it. `conventions.md` is the exception: see
  [The Conventions Doc](#the-conventions-doc).
- **Mark external boundaries.** When behavior lives in a package outside the repository (a
  NuGet/npm package, a closed-source framework), say so and label it "(external)" in the
  diagram, rather than describing internals you can't see.
- **Don't edit source code or the template.** Only write and edit the docs named below.

## Steps

### 1. Read the existing architecture docs

Read whatever exists under `docs/architecture/`: `README.md`, `services.md`,
`service-level-diagram.md`, `external-dependencies.md`, `open-questions.md`, and
`components/README.md` plus any existing component directories. Read all five templates in
`components/component.template/`. Also read any architecture conventions in `docs/conventions/`
and the project's `CLAUDE.md`/`AGENTS.md`.

From these, note:
- what the service-level docs already say about this service, if anything (its row in
  `services.md`, its node and arrows in `service-level-diagram.md`), and the node names they use;
- what each template placeholder asks for;
- the conventions the code is supposed to follow, so you can spot where it drifts.

Work out the component directory name: the component name in kebab-case, e.g. `Core Backend` →
`core-backend`. If `docs/architecture/components/<name>/` already exists, stop and ask whether
to overwrite it.

### 2. Investigate the service's source

Read the source code directory, starting from the service's entry point and composition root:

1. **Project and entry point** — the project file (`.csproj`, `package.json`, ...), framework and
   version, `Program`/`main`/`index`, and startup code.
2. **Composition** — dependency injection or wiring code. This is where you find which
   implementation backs each interface and which ones are chosen by configuration (mock vs.
   real, local vs. cloud).
3. **Project references** — other projects or packages in the repository this service is built
   from. Follow them: a service's components often live in supporting assemblies outside its own
   directory. Note which references are external packages.
4. **Layout** — the top-level folders, and how they're organized (by layer, by feature, both).
   Identify the architectural style the code actually follows (e.g. Onion, layered, feature
   folders, technical-layer folders).
5. **Outbound connections** — data stores, caches, file storage, other services, and external
   systems the service talks to, and the code that talks to each.
6. **Inbound surface** — endpoints, handlers, scheduled entry points, message consumers, or UI
   routes.
7. **Interface design** — for each part of the inbound surface (an HTTP API, a set of database
   views, a message contract), how it's organized, the general pattern its schema follows (routes,
   request and response shapes, naming), and any significant exceptions to that pattern. Check
   each pattern against several real endpoints or contracts before counting it.
8. **Design patterns** — class-level patterns that recur across a significant part of the code
   (e.g. one Command/Query class per use case, repositories behind interfaces, adapters, builders),
   and which layer or folder each shows up in. Only count a pattern you saw in several places.

Then decide on the **components**. A component is a group of related functionality behind a
well-defined boundary, inside this service — a layer, a feature area, an adapter, a composition
root — not every class. Aim for a diagram a reader can take in at a glance (roughly 5–20 boxes),
and group anything larger.

Pick one **representative request flow** to trace end to end: a real action a user or caller
triggers that passes through most of the components, with the actual file at each hop.

### 3. Write the component docs

1. Copy `docs/architecture/components/component.template/` to
   `docs/architecture/components/<name>/`, and drop the `.template` extension from each file
   (`README.md.template` → `README.md`, and so on).
2. Fill in every placeholder in each copied file from what you found in steps 1 and 2, following
   [The Template](#the-template).
3. In `conventions.md`, describe the conventions the code actually follows, not the ones
   `docs/conventions/` says it should, following [The Conventions Doc](#the-conventions-doc).
   Fill **Interface Design** from what you found for interface design in step 2, with a
   subsection per part of the interface describing its patterns and rules. Fill **Organization**
   with one numbered `###` subsection per organizing approach, in priority order (e.g.
   `### 1. Horizontal layers`, then `### 2. Vertical feature slices`), each following the shape
   its placeholder shows and saying what belongs in each layer or slice and how new code is
   placed there. Fill **Design Patterns** with the patterns from step 2, grouped under the layer or
   folder they show up in, each described well enough to apply to new code. Where the code drifts
   from `docs/conventions/`, or breaks one of its own patterns in a few places, describe the
   pattern here and record the drift in Open Questions.
4. If the service is minimal (a composition shell, a single-purpose job, a migrations runner) and
   the full set would only be padding, keep just `README.md`: fill in its title and intro, put a
   short diagram and a plain description of what the service does in place of the At a Glance
   table, remove its Contents section, and say why the view is short. Delete the other five
   files.

### 4. Update `components/README.md`

Add a bullet for the new component to the list in `docs/architecture/components/README.md`:
`- [<name>](<name>/README.md) — <the service, with its source path in backticks>.` Keep the
list in alphabetical order, and don't list `component.template`.

If `docs/architecture/README.md` lists the component views, add a link to the new one there too.

### 5. Update the service-level docs

Make `services.md`, `service-level-diagram.md`, and `external-dependencies.md` agree with what
you found. These may start out with empty tables, lists, and diagrams. Add this service's entries
in the forms described in [Architecture Docs Format](architecture-docs-format.md): read it before
editing, and follow its column descriptions and examples. Only touch what concerns this service:
leave other services' entries alone, except to add this service to the users of a shared library,
data store, or external system already listed. If a file doesn't exist, skip it and say so in the
report.

- **`services.md`** — a row for the service in the right table, and a Shared Libraries row for
  each library it references that isn't listed yet.
- **`service-level-diagram.md`** — its node and arrows in the internal diagram, plus a node for
  any data store it uses that isn't drawn yet; its node, any new external systems, and its arrows
  in the external diagram, if it talks to anything external; a Relationship Reference row per
  arrow you added; the dashed-arrow kinds in the intro, if you drew a new kind; and caveat
  bullets for anything a reader of the diagrams needs to know.
- **`external-dependencies.md`** — an entry for each data store and external system it uses
  that isn't listed yet.

Add any architecture-level ambiguity you found (as opposed to one internal to the service) to
`docs/architecture/open-questions.md` if it exists.

### 6. Check your work

- No `{{...}}` placeholders or `(ex. ...)` examples are left in the component docs, and the
  static content matches the templates.
- Every path in the docs exists, and every class or folder named is real.
- Every entry you added to `services.md`, `service-level-diagram.md`, and
  `external-dependencies.md` follows [Architecture Docs Format](architecture-docs-format.md).
- Every component in the diagram has an entry in `components.md`, and every hop in the request
  flow names a real file.
- Every layer, folder, and pattern in `conventions.md` is one you saw repeated in the code, and
  the doc reads as a guide: no counts, no inventories of endpoints or classes, no pointers to the
  files that follow a pattern, and each example is there to make a pattern clear.
- The mermaid diagrams are valid: node IDs are unique, labels with special characters are
  quoted, and every arrow joins two defined nodes.
- Relative links resolve.
- The service's name and node in `services.md` and `service-level-diagram.md` match the
  component docs, and every data store and external system in its component diagram has an
  entry in `external-dependencies.md`.

## Report

Reply with:
- the files you created and updated;
- each `TBD` you left and what would resolve it;
- the open questions you recorded, one line each;
- anything you expected to update but couldn't, such as a missing `services.md`.
