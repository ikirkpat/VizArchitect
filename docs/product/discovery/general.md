# VizArchitect — Product Discovery Notes

Running notes from product discovery. This is not a spec or a design. It records what we've decided,
what we're unsure about, and what still needs answers.

Early design decisions (before any code exists) live in [design-notes.md](../design-notes.md).
Ideas for after v1 live in [future-ideas.md](future-ideas.md).

Each decision is tagged with the question that settled it (Q1 to Q45, or Contradictions A to C from
the review). Bullets under **"What follows from this (our reading, not confirmed)"** are our
interpretations, not decisions.

_Started 2026-11-24._

## The idea

Architecture diagrams are useful, but they're hard to read: they're drawn at a single level of
detail, and the systems they show are often large. VizArchitect shows a system the way the
[C4 model](https://c4model.com/) does, starting at the big picture, but lets you zoom all the way
down into the code:

- System → Component → Build unit → Folder / Group → Type → Member → Logic (see Q10).

It shows the same system in more than one **dimension** (a different way of looking at the same
map):

- **Dependencies and relationships** between parts, at every level.
- **Algorithms** shown as flow or state diagrams.

**The point of the tool is to plan architecture changes so they can be reviewed and approved.** The map shows **planned**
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
| CodeViz (YC S24) | Maps code from architecture down to function calls; claims to branch the model for proposed designs | The user says it doesn't do what we want, and it's expensive. Also the reason we renamed from "CodeViz". |
| IcePanel | Hand-drawn C4 models with "drafts" for planned changes | Not built from code; doesn't go down to code level |
| Structurizr, LikeC4 | C4 diagrams written in a text language, with zooming | You write the model by hand; it isn't read from code |
| ArchToCode, ArchitectMe, Archify | Show architecture changes in pull requests | Review happens after the code is written, not before |
| NDepend, Understand, Sourcetrail (discontinued) | Dependency graphs and control-flow graphs from code | No planning layer; no C4-style top levels |
| [Plannotator](https://plannotator.ai/) (checked 2026-12-04) | Free, open-source review screen for AI agents' markdown plans and code diffs. Hooks into the plan step of about ten agents (Claude Code, Codex, Gemini and others) and sends the reviewer's comments straight back to the agent | Plans and diffs are reviewed as text; no map of the code, no diagrams, no zoom levels. Its automatic hook into the agent's plan step is worth copying (see [future-ideas.md](future-ideas.md)) |

## Decisions so far

### Name

- **VizArchitect** (renamed from CodeViz to avoid the existing product).

### How the map is built

_Reworked on 2026-11-24 (U1 to U7). This replaces the original rule from Q3, "defaults come from
the code; the user can override them", along with Q5 and Q35._

- **U1: The user creates the System and Component levels by hand.** Nothing at these levels comes
  from the code.
- **U2: The user also creates each build unit by hand, and selects its adapter while creating
  it.** The adapter then **generates the build unit's contents** from the code: Folder / Group,
  Type, Member (and Logic, later).
- **U3: The adapter asks for what it needs to find the build unit's code**, such as a project file,
  a folder, or a `package.json`. It's stored as a path inside the system's code location, which is
  set per machine (Q24) and is a single place in v1 (Q7).
- **U4: Dependencies between build units are always found automatically**, including between
  build units that use **different adapters** (for example, .NET and TypeScript), where the adapters
  can find them. Integration points (Contradiction A) cover connections the code can't reveal.
- **U5: Where a build unit is shown depends on how many components reference it.** It's always
  one build unit.
  - Referenced by **one** component: shown **inside** that component.
  - Referenced by **several** components: shown **outside** the components, as a sibling of them,
    and labeled a **module**.
  - The user can change where it's shown. That also changes whether it's a module.
- **U6: On refresh, a build unit whose code can't be found is flagged and kept.** It stays on the
  map with its last-known contents, marked "code not found". The user fixes the path or deletes the
  build unit.
- **U7: Each component has an "add from entry point" button.** It speeds up setup while keeping
  it in the user's hands:
  1. The user picks the **entry point file** of the component's top-level build unit (for
     example, a `.csproj` or a `package.json`) and an **adapter**.
  2. The adapter works out the **tree of other build units** that the entry point depends on, and
     adds them all as build units under the component.
  3. For each one, it checks whether that build unit **already exists elsewhere in the system**.
     If it does, the existing build unit is reused instead of being read again. (Being referenced
     by several components then makes it a module, per U5.)
  4. **Q47: When the adapter can't read a dependency**, such as a project in another language or
     a third-party package, VizArchitect automatically tries the other installed adapters on it.
     If one fits, that adapter reads it as a build unit. If none fit, it's shown as an **external
     box**: a build unit with no contents, so the dependency is still visible.
  5. **A "hide external boxes" button** hides or shows all external boxes on the map, along with
     their dependency lines, much like the dependency kind filters (Q42). **External boxes are
     hidden by default**, so users see their own code first.
- **Q46: A refresh re-follows each component's entry point** and keeps its tree exactly in sync.
  Build units the code newly depends on are added automatically. Build units it no longer depends
  on are removed automatically.

| Level | Who makes it | What the user controls |
|---|---|---|
| System | The user (U1) | Everything |
| Component | The user (U1) | Everything |
| Build unit | The user, choosing an adapter (U2) | Its adapter, its code (U3), and where it's shown (U5) |
| Module | A build unit shown outside the components, because several reference it (U5) | Whether it's shown as a module |
| Below build units (Q6) | The adapter (U2). It provides **two groupings**: by file folder and by logical grouping (namespaces in .NET). Where the two are the same (e.g. JavaScript), both are identical | Which grouping to view by |

**Replaced decisions**

- **Q3** ("defaults come from the code": one system by default, one component per executable
  assembly): replaced by U1 and U2.
- **Q5** (libraries placed by how many services use them): replaced by U5.
- **Q35 and Contradiction C** (broken user groupings fall back to the default): no longer apply,
  because the user builds the top levels by hand. A build unit whose code is missing is flagged
  instead (U6).

**What follows from this (our reading, not confirmed):**

- U7 adds to the adapter contract: an adapter must be able to follow an entry point to the tree
  of build units it depends on.
- If a build unit removed by a refresh (Q46) is still referenced by another component, it
  presumably stays, possibly no longer as a module (U5). If a plan refers to a removed build unit,
  that plan change is flagged (Q23).
- Since adapters now start at the build unit, the adapter contract covers everything **below** the
  build unit, plus finding dependencies to other build units (U4).

### Planning and approval

- **Q1: The user is the one who plans.** They draw planned parts onto the map themselves. VizArchitect
  is primarily a **design tool**, not a screen for reviewing plans someone else wrote.
- **Q1: Approval is not a feature of the product.** There is no approve button, sign-off record, or
  approval workflow.
- **Q1: Approval is still the main outcome.** Someone reviews a plan in VizArchitect, and the approval
  itself happens outside the product (in a meeting, a pull request, a ticket, and so on).

**What follows from this (our reading, not confirmed):**

- There are two kinds of people using it: the **planner**, who builds the plan, and the
  **reviewer**, who looks at it to decide. They may or may not be the same person.
- The map has to make **what's new or changed stand out clearly** from what already exists, or a
  reviewer can't judge the plan quickly.

### Target user

- **Q43: The target user is any developer.** Any developer on a team plans their own changes in
  VizArchitect before building them, not only architects or tech leads.

**What follows from this (our reading, not confirmed):**

- The planner is usually a regular developer, so planning has to be **quick to learn and quick to
  do**. If it takes longer than just writing the code, developers will skip it.

### Where it runs

- **Q44: VizArchitect will have several front ends** sharing one core, for example a desktop app
  and IDE extensions.
- **The desktop app comes first, in v1.** It works the same whatever IDE a developer uses (Visual
  Studio, Rider, VS Code). IDE extensions come later. A desktop app and a command-line app, made
  for AI agents, are the front ends.

### How a system is stored and opened

- **Q13: A system is a folder of files.** VizArchitect opens that folder.
- **Q13: Getting the folder to a reviewer is not VizArchitect's job.** People share it however they
  like (git, a file share, a zip, and so on). The product just opens a folder.
- **Q13: The folder will likely have a root index file** that holds the system's metadata and acts as
  the entry point.
- **Q20: Each system gets its own folder.** A codebase split into several user-defined systems has
  several folders.
- **Q17: The folder points to where the code lives.** It doesn't contain the code.
- **Q24: Each user sets where the code is on their own machine.** It's a local setting, so nothing
  machine-specific is saved in the folder.
- **Q7: In v1, a system's code is in one place.** A system points to a single code location.
  Systems spread across several repos may be supported later.
- **Q18: The folder holds two kinds of content:**
  - the **actual state**: what the system looks like now, and
  - **one or more plans**. Each plan is stored as a **diff from the actual state**: only what the
    plan adds, changes, or removes.
- **Q19: Files should be readable, but speed wins.** When making a file readable would hurt
  performance significantly, choose the faster format.

**What follows from this (our reading, not confirmed):**

- Since speed beats readability, git diffs of the folder may not be pleasant to read in a pull
  request. Reviewers would rely on VizArchitect to see a plan, not on raw file diffs.

### Integration points

- **Q27: Each system has a defined set of integration points**: the places where other systems can
  connect to it.
- **Contradiction A: Integration points can belong to an item at any level, not just a system.**
  A component (or any other item) can own integration points, and other parts of the **same**
  system connect to them. They use the same patterns and fields. This covers connections the code
  can't show, like a TypeScript frontend calling a .NET backend over HTTP.
- The goal is to show not just **that** two parts interact, but **how** they interact.
- **Q28: Integration points are defined by the user**, not found in the code automatically.
- **Q27: Users define reusable integration patterns.** A pattern describes **how** the communication
  happens, for example direct code calls, an HTTP API, the saga pattern (a multi-step process
  coordinated through messages), or a SQL query.
- **Q27: Each pattern decides its own metadata fields.** When the user defines a pattern, they choose
  what information every integration point using it must record.
- **Q27: Every integration point always has a name**, whatever its pattern. For example, the
  endpoint, the database table queried, or the message queue or event name.
- **Q34: Pattern fields can be text, number, yes/no, a choice from a list, or a link to an item on
  the map** (for example, a "request type" field that links to a class).
- **Q33: Patterns are stored per system folder, and can be imported.** A user can copy patterns in
  from another folder or a file, so they don't retype them. Once imported, they're the folder's
  own copy, with no link back to where they came from.
- **Q30: An integration point can optionally link to items on the map** (a type or member) that
  implement it. When linked, you can drill from the integration point into the code.

**One system open at a time; other systems appear as abstract systems**

- **Q29: Only one system can be open at a time.**
- **Q29: Other systems the open system talks to appear inside its folder as abstract systems.**
  They have no lower-level details: you can't drill into them. This is how systems refer to each
  other (Q25), and how outside services like a payment provider are shown (Q31).
- **Q29: An integration point is defined alongside the system that owns it.** The open system's
  integration points sit with it. An abstract system's integration points (for example, the API
  the open system calls) sit with that abstract system, inside the open system's folder.
- **Q32: System folders never refer to each other.** If system B has its own folder, A's folder doesn't
  know about it, and B's folder doesn't know about A. The abstract system B inside A's folder is
  A's own description of B, and nothing keeps it in sync with B's folder.

### Keeping the actual state current

- **Q21: The actual state refreshes only when the user asks.** Opening a folder doesn't re-scan
  the code, so opening stays fast. The map can be out of date until someone refreshes it.
- **Q23: After a refresh, plan changes that no longer line up are flagged.** VizArchitect marks
  each one and shows it to the user, who fixes it by hand. Nothing in a plan changes automatically.
- **Contradiction B: Plan changes that now match the code are marked "built", not flagged.** After
  a refresh, a plan change that the code now matches (for example, a planned class that now exists)
  is shown as built. Only real conflicts are flagged as mismatches.

### After a plan is approved

- **Q2: VizArchitect can export an approved plan as a build spec**: a form that's easy to hand to
  a developer or an AI agent, listing what to build. It does not generate code.
- **Q39: The build spec is a structured, machine-readable file** (for example, JSON), not a
  document written for people.
- **Q4: Once a plan is built, the user deletes it by hand.** After a refresh, VizArchitect marks
  plan changes the code now matches as "built" (see Contradiction B), but it never deletes or
  closes a plan on its own.

### What a plan can change

- **Q41: A plan can add, change, or remove anything on the map**: code items at every level, and
  also integration points, integration patterns, and abstract systems.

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
  - **A desktop app and a command-line app, made for AI agents,** as the front ends (Q44).
  - **Integration points at any level**, owned by systems or by any item inside them (Q45,
    Contradiction A).
  - **Not in v1:** the logic dimension, AI help, review comments, multiple code locations, and
    other language adapters.
- **Q37: v1 has one dimension: dependencies and relationships**, at every zoom level, with planning
  on it. Logic as flow/state diagrams comes after v1.
- **Q42: What counts as a dependency.** Four kinds of code relationship count:
  - **Calls**: a method calls a method on another type, or creates an instance of it.
  - **Inheritance / implements**: a class inherits from a class or implements an interface.
  - **Holds a reference**: a field or property's type is another type.
  - **Uses in signatures**: another type appears as a method parameter or return type.

  **How they're shown:** at higher levels, the many lines between the same two boxes **roll up
  into one line**, with a count or breakdown. Each kind has its own look, and the user can turn
  kinds on or off.
- **Q38: How users plan logic inside a method is decided later**, when the logic dimension is
  built. The plan format should be kept open to it.

### From the user journeys

Gaps found by walking through the [user journeys](../user-journeys.md) (G1 to G9):

- **G1: Creating a system folder.** The user picks where the folder goes and where the code is.
  _(Updated by U2: adapters are no longer detected. The user selects one for each build unit
  they create.)_
- **G2: Reading speed has no target yet.** Measure the first version, then decide.
- **G3: Navigation.** Double-click to drill down. Scroll to zoom (zoom never changes what's
  shown or the level). Click and drag to pan. Breadcrumbs to go back up. Search jumps to the level
  that contains the item, with the item highlighted, so it's seen in context.
- **G4: Plan details.** Besides its changes, a plan has a title, a description, created and
  updated dates, and free-form links to related artifacts (tickets, docs, pull requests). No author.
- **G5: Planned item detail.** Only a name is required. Parameters, return types, descriptions,
  and so on are optional. The adapter says which extra details its language has (Q9).
- **G6: Rename and move are their own kinds of plan change**, alongside add, change, and remove.
- **G7: Each plan has a clickable list of all its changes**, grouped by level. Clicking one jumps
  to it on the map.
- **G8: The time of the last refresh is always visible.**
- **G9: Git merge conflicts in a system folder are the team's problem.** VizArchitect doesn't
  detect or help resolve them.

### Languages

- **Q8: VizArchitect is multi-language.** Support for each language comes from a **language
  adapter**: a plug-in that teaches VizArchitect how to read that language.
- **Q8: Other people can write adapters**, not just us.
- **Q8: .NET is the first adapter**, and the one we'll prove the idea with.
- **Q9: An adapter reads code and also helps with planning in its language.** It produces the
  actual state from the code. It also supplies language-specific planning help, such as which
  kinds of things can be planned in that language and the language-specific terms used in the
  build spec. It does not
  generate code.
- **Q6: An adapter provides two groupings below the build-unit level**: by file folder and by
  logical grouping (namespaces in .NET). Where a language has no difference (e.g. JavaScript),
  both are the same.
- **Q10: Zoom level names (working draft):**

  | Level | Meaning | .NET example |
  |---|---|---|
  | System | A user-defined system | — |
  | Component | A deployable unit. Q36 first named it "Container" to match C4; renamed to "Component" to match this repo's `docs/architecture/` (one folder per deployable service under `components/`) | A group of assemblies |
  | Build unit | A unit the build produces | An assembly |
  | Folder / Group | A file folder, or a logical grouping (the user toggles which) | A folder / a namespace |
  | Type | A class or similar | Class, interface, struct |
  | Member | Something inside a type | Method, property |
  | Logic | What happens inside a member | A method body, shown as a flow |

  Still to do: test these names on paper against a second, quite different language.
- **Q11: Every adapter must fill every level it's responsible for** (below the build unit, per
  U2). Levels are fixed. Where a language lacks a level,
  the adapter fills it with a pass-through (for example, treating one file as one "type").
- **Q12: One system can mix languages.** Each build unit has its own adapter (U2), so different
  build units can use different languages. Several adapters can each map part of the same system
  (for example, a .NET backend and a TypeScript frontend in one code location). Connections
  between the languages are shown through integration points owned by items inside the system
  (see Contradiction A).

**What follows from this (our reading, not confirmed):**

- Because outsiders will write adapters, **what an adapter must provide** is a public promise
  (a contract), so it needs care to change once it's out there. With Q9, Q6, Q10 and Q11, that
  contract now covers: reading a build unit's code into the fixed levels below it (U2), asking for
  what it needs to find that code (U3), two groupings (folder and logical), finding dependencies
  to other build units, including other languages (U4), and language-specific planning help.

## Open questions

Q1 to Q45, the three contradictions found in review (A to C), the user journey gaps (G1 to G9),
and the map-building rework (U1 to U7, Q46, Q47) are answered; see **Decisions so far**.

None are open right now.

## Risks

- **Scope.** "From whole system down to every line of logic, in several dimensions, with
  planning, multi-language" is very large. v1 is now scoped (Q40), but it's still a large slice: every level
  down to Member, planning at every level, and integration points at every level (Q45).
- **Reviewing against a stale snapshot.** The actual state only refreshes on request (Q21). The
  last refresh time is always shown (G8), so a reviewer can tell how old the picture is, but
  nothing stops them from reviewing against an old one.
- **Git merge conflicts.** Teams share the folder through git, and the files favor speed over
  readability (Q19). When two branches both refresh or change the folder, merging them may be very
  hard by hand, and the product doesn't help (G9). This could make VizArchitect painful for
  teams, the main users (Q43).
- **Plans drifting from the code.** Plans are diffs against the snapshot. After a refresh,
  mismatches are flagged for the user to fix (Q23), so drift is visible but still manual work.
- **Manual setup effort.** The user creates every system and component by hand (U1). The "add from
  entry point" button (U7) fills in build units from one file per component, which keeps setup
  short for most codebases. Systems with many components still take some manual work.
- **Noisy maps from external boxes.** Every third-party package that no adapter can read becomes
  an external box (Q47). A typical .NET or Node project has dozens of packages, so the map could
  fill up with boxes that matter less than the team's own code. External boxes are hidden by default,
  with a button to show them (U7), so this mostly goes away. The cost is that users may not know
  the external dependencies are there.
- **Silent removals on refresh.** A refresh removes build units the code no longer depends on
  (Q46) without asking. If the entry point's references are briefly broken (for example, a
  half-finished change on the developer's machine), a refresh could remove large parts of the map.
- **Hard adapter contract.** Adapters must find dependencies to build units in **other languages**
  too (U4). That's much harder than reading one language, and it's asked of every adapter,
  including ones written by other people (Q8).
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
