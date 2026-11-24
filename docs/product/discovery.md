# VizArchitect — Product Discovery Notes

Running notes from product discovery. This is not a spec or a design. It records what we've decided,
what we're unsure about, and what still needs answers.

_Started 2026-11-24._

## The idea

Architecture diagrams are useful, but they're hard to read: they're drawn at a single level of
detail, and the systems they show are often large. VizArchitect shows a system the way the
[C4 model](https://c4model.com/) does, starting at the big picture, but lets you zoom all the way
down into the code:

- System → deployable services → folders or classes → methods → the logic inside a method.

It shows the same system in more than one **dimension** (a different way of looking at the same
map):

- **Dependencies and relationships** between parts, at every level.
- **Algorithms** shown as flow or state diagrams.

**The point of the tool is to review and approve architecture plans.** The map shows **planned**
parts and **existing** parts together. VizArchitect reads real code, and it also lets you plan new
code by clicking and dragging on the map.

## What makes it different

Existing tools either map existing code or compare architecture **after** the code is written
(in pull requests). None that we found let you **draw a plan on top of a map of the real code, at
any zoom level, and approve it before the code is written.**

## Competitive landscape

Checked 2026-11-24. Feature claims come from vendor sites and are not tested unless noted.

| Tool | What it does | Gap vs. VizArchitect |
|---|---|---|
| CodeViz (YC S24) | Maps code from architecture down to function calls; claims to branch the model for proposed designs | The user tried it: doesn't do what we want, and it's expensive. Also the reason we renamed from "CodeViz". |
| IcePanel | Hand-drawn C4 models with "drafts" for planned changes | Not built from code; doesn't go down to code level |
| Structurizr, LikeC4 | C4 diagrams written in a text language, with zooming | You write the model by hand; it isn't read from code |
| ArchToCode, ArchitectMe, Archify | Show architecture changes in pull requests | Review happens after the code is written, not before |
| NDepend, Understand, Sourcetrail (discontinued) | Dependency graphs and control-flow graphs from code | No planning layer; no C4-style top levels |

## Decisions so far

### Name

- **VizArchitect** (renamed from CodeViz to avoid the existing product).

### How the map's top levels are built

The rule is **defaults come from the code; the user can override them.**

| Level | Default | User control |
|---|---|---|
| System | One system for the whole codebase | Fully defined by the user |
| Container (deployable unit) | One per executable assembly | User can regroup assemblies into containers |
| Library assemblies (Q5) | A library used by one service sits inside it; a library used by two or more gets its own shared box | User can move a library into a service or out into its own box |
| Below services (Q6) | The adapter provides **two groupings**: by file folder and by logical grouping (namespaces in .NET). In languages where the two are the same (e.g. JavaScript), both are identical | User toggles which grouping to view by |

- **Q35: When a refresh breaks a user grouping, it quietly falls back to the default.** If an item
  a grouping refers to was renamed or removed, it's dropped from the grouping. New items follow
  the default rules (for example, one container per executable assembly). The user isn't warned.

**What follows from this (our reading, not confirmed):**

- The user's overrides are saved data that lives alongside the code and the plans.
- "Executable assembly" is the .NET word. Other languages need their own equivalent (see
  **Languages**).

### Planning and approval

- **The user is the one who plans.** They draw planned parts onto the map themselves. VizArchitect
  is primarily a **design tool**, not a screen for reviewing plans someone else wrote.
- **Approval is not a feature of the product.** There is no approve button, sign-off record, or
  approval workflow.
- **Approval is still the main outcome.** Someone reviews a plan in VizArchitect, and the approval
  itself happens outside the product (in a meeting, a pull request, a ticket, and so on).

**What follows from this (our reading, not confirmed):**

- There are two kinds of people using it: the **planner**, who builds the plan, and the
  **reviewer**, who looks at it to decide. They may or may not be the same person.
- Since approval happens elsewhere, a plan has to be **easy to get to a reviewer** (see Q13).
- The map has to make **what's new or changed stand out clearly** from what already exists, or a
  reviewer can't judge the plan quickly.

### How a system is stored and opened

- **A system is a folder of files.** VizArchitect opens that folder.
- **Getting the folder to a reviewer is not VizArchitect's job.** People share it however they
  like (git, a file share, a zip, and so on). The product just opens a folder.
- **The folder will likely have a root index file** that holds the system's metadata and acts as
  the entry point.

- **Each system gets its own folder.** A codebase split into several user-defined systems has
  several folders.
- **The folder points to where the code lives.** It doesn't contain the code.
- **Q24: Each user sets where the code is on their own machine.** It's a local setting, so nothing
  machine-specific is saved in the folder.
- **Q7: In v1, a system's code is in one place.** A system points to a single code location.
  Systems spread across several repos may be supported later.
- **The folder holds two kinds of content:**
  - the **actual state**: what the system looks like now, and
  - **one or more plans**. Each plan is stored as a **diff from the actual state**: only what the
    plan adds, changes, or removes.
- **Files should be readable, but speed wins.** When making a file readable would hurt
  performance significantly, choose the faster format.

**What follows from this (our reading, not confirmed):**

- A reviewer opens the same folder in VizArchitect, so **reviewers use the product too** (see
  Q14).
- Because the actual state is stored in the folder, it's effectively a **saved snapshot** of the
  code's map. It can fall behind the real code, so something has to refresh it (see Q21).
- Plans are diffs against that snapshot. When the code changes under a plan, the plan can stop
  lining up, much like a merge conflict in git (see Q23).
- Since speed beats readability, git diffs of the folder may not be pleasant to read in a pull
  request. Reviewers would rely on VizArchitect to see a plan, not on raw file diffs.

### Integration points between systems

- **Each system has a defined set of integration points**: the places where other systems can
  connect to it.
- The goal is to show not just **that** two systems interact, but **how** they interact.

- **Integration points are defined by the user**, not found in the code automatically.
- **Users define reusable integration patterns.** A pattern describes **how** the communication
  happens, for example direct code calls, an HTTP API, the saga pattern (a multi-step process
  coordinated through messages), or a SQL query.
- **Each pattern decides its own metadata fields.** When the user defines a pattern, they choose
  what information every integration point using it must record.
- **Every integration point always has a name**, whatever its pattern. For example, the
  endpoint, the database table queried, or the message queue or event name.

- **Q34: Pattern fields can be text, number, yes/no, a choice from a list, or a link to an item on
  the map** (for example, a "request type" field that links to a class).
- **Q33: Patterns are stored per system folder, and can be imported.** A user can copy patterns in
  from another folder or a file, so they don't retype them. Once imported, they're the folder's
  own copy, with no link back to where they came from.
- **Q30: An integration point can optionally link to items on the map** (a type or member) that
  implement it. When linked, you can drill from the integration point into the code.

**One system open at a time; other systems appear as abstract systems**

- **Only one system can be open at a time.**
- **Other systems the open system talks to appear inside its folder as abstract systems.** They
  have no lower-level details: you can't drill into them.
- **An integration point is defined alongside the system that owns it.** The open system's
  integration points sit with it. An abstract system's integration points (for example, the API
  the open system calls) sit with that abstract system, inside the open system's folder.

**What follows from this (our reading, not confirmed):**

- This fully answers how systems refer to each other (Q25) and how outside services like a
  payment provider are shown (Q31): both are abstract systems.
- **System folders never refer to each other.** If system B has its own folder, A's folder doesn't
  know about it, and B's folder doesn't know about A. The abstract system B inside A's folder is
  A's own description of B, and nothing keeps it in sync with B's folder.
- Integration points and patterns are part of the system, so they can presumably be **planned**
  too. A plan could add a new API, or change or remove one.

### Keeping the actual state current

- **Q21: The actual state refreshes only when the user asks.** Opening a folder doesn't re-scan
  the code, so opening stays fast. The map can be out of date until someone refreshes it.
- **Q23: After a refresh, plan changes that no longer line up are flagged.** VizArchitect marks
  each one and shows it to the user, who fixes it by hand. Nothing in a plan changes automatically.

### After a plan is approved

- **Q2: VizArchitect can export an approved plan as a build spec**: a form that's easy to hand to
  a developer or an AI agent, listing what to build. It does not generate code.
- **Q39: The build spec is a structured, machine-readable file** (for example, JSON), not a
  document written for people.
- **Q4: Once a plan is built, the user deletes it by hand.** VizArchitect doesn't compare the
  built code to the plan, or track whether a plan has been built.

### Multiple plans

- **Q26: Plans are independent.** Every plan is a diff from the actual state, and plans don't
  know about each other. One plan can't build on another.

### Reviewing

- **Q14: Reviewers always use VizArchitect.** There's no view-only export (image, PDF, or web
  page) for people without the product.
- **Q15: Review comments inside VizArchitect are a later feature, not v1.** In v1, all feedback
  happens outside the product.
- **Q22: The folder alone is enough to review a plan; the code is optional.** The map and plans
  work from the snapshot in the folder. If the code is also on the reviewer's machine, they get
  extra detail, like jumping to the source.

### AI help

- **Q16: Planning is manual only, for now.** v1 is click-and-drag planning. AI help may come
  later.

### v1 scope

- **Q40: The v1 slice:**
  - **.NET adapter only.** One system folder open at a time.
  - **Map from System down to Member**, in the dependency view.
  - **Planning**: add, change, and remove items at any of those levels, stored as diffs.
  - **Refresh on request**, with plan mismatches flagged.
  - **Abstract systems, integration patterns, and integration points.**
  - **Build spec export** as a structured file.
  - **Not in v1:** the logic dimension, AI help, review comments, multiple code locations, and
    other language adapters.
- **Q37: v1 has one dimension: dependencies and relationships**, at every zoom level, with planning
  on it. Logic as flow/state diagrams comes after v1.
- **Q38: How users plan logic inside a method is decided later**, when the logic dimension is
  built. The plan format should be kept open to it.

### Languages

- **VizArchitect is multi-language.** Support for each language comes from a **language
  adapter**: a plug-in that teaches VizArchitect how to read that language.
- **Other people can write adapters**, not just us.
- **.NET is the first adapter**, and the one we'll prove the idea with.
- **Q9: An adapter reads code and also helps with planning in its language.** It produces the
  actual state from the code. It also supplies language-specific planning help, such as which
  kinds of things can be planned in that language and how the build spec words them. It does not
  generate code.
- **Q6: An adapter provides two groupings below the build-unit level**: by file folder and by
  logical grouping (namespaces in .NET). Where a language has no difference (e.g. JavaScript),
  both are the same.
- **Q10: Zoom level names (working draft):**

  | Level | Meaning | .NET example |
  |---|---|---|
  | System | A user-defined system | — |
  | Container | A deployable unit, as in C4 (what the earlier notes call a "deployable service"). Q36: named to match C4 | A group of assemblies |
  | Build unit | A unit the build produces | An assembly |
  | Folder / Group | A file folder, or a logical grouping (the user toggles which) | A folder / a namespace |
  | Type | A class or similar | Class, interface, struct |
  | Member | Something inside a type | Method, property |
  | Logic | What happens inside a member | A method body, shown as a flow |

  Still to do: test these names on paper against a second, quite different language.
- **Q11: Every adapter must fill every level.** Levels are fixed. Where a language lacks a level,
  the adapter fills it with a pass-through (for example, treating one file as one "type").
- **Q12: One system can mix languages.** Several adapters can each map part of the same system
  (for example, a .NET backend and a TypeScript frontend in one code location). Connections
  between the languages are shown through integration points.

**What follows from this (our reading, not confirmed):**

- Because outsiders will write adapters, **what an adapter must provide** is a public promise
  (a contract), so it needs care to change once it's out there. With Q9, Q6, Q10 and Q11, that
  contract now covers: reading code into the fixed levels, two groupings (folder and logical),
  and language-specific planning help.

## Open questions

None right now. Both rounds of questions (Q1 to Q40) are answered; see **Decisions so far**.

## Risks

- **Scope.** "From whole system down to every line of logic, in several dimensions, with
  planning, multi-language" is very large. v1 is now scoped (Q40), but it's still a large slice: every level
  down to Member, planning, and integration points.
- **Reviewing against a stale snapshot.** The actual state only refreshes on request (Q21), so a
  reviewer can look at a plan against an old picture of the code without knowing it. Showing when
  the snapshot was last refreshed would help.
- **Plans drifting from the code.** Plans are diffs against the snapshot. After a refresh,
  mismatches are flagged for the user to fix (Q23), so drift is visible but still manual work.
- **Groupings changing without notice.** When a refresh breaks a user grouping, it quietly falls
  back to the default (Q35). The map keeps working, but a user's careful regrouping can disappear
  without them noticing.
- **Abstract systems going out of date.** Folders never refer to each other, so when a real system
  changes an integration point, every other folder that describes it as an abstract system stays
  as it was. This is a deliberate trade for simplicity. Keeping those descriptions current is up to
  the people who own each folder.
- **Designing around .NET by accident.** We're proving the idea with .NET only, so .NET ideas
  (assemblies, namespaces, classes) can quietly leak into the general product. That would make
  adapters for other languages awkward. Testing the zoom level names (Q10) on paper against a
  second, quite different language (e.g. TypeScript or Python) would catch this early.
- **Mixed languages plus fixed levels.** One system can mix languages (Q12), and every adapter must
  fill every level (Q11). Languages that fit the levels badly will show awkward pass-through
  levels next to .NET's natural ones.
