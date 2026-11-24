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
| Deployable service | One per executable assembly | User can regroup assemblies into services |
| Below services | From the code (details still open; see Q6) | — |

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

### Languages

- **VizArchitect is multi-language.** Support for each language comes from a **language
  adapter**: a plug-in that teaches VizArchitect how to read that language.
- **Other people can write adapters**, not just us.
- **.NET is the first adapter**, and the one we'll prove the idea with.

**What follows from this (our reading, not confirmed):**

- The product needs **its own language-neutral words** for each zoom level, with each adapter
  saying what they mean in its language. For example, a general "build unit" level that the
  .NET adapter fills with assemblies, and a Java adapter could fill with JARs.
- Because outsiders will write adapters, **what an adapter must provide** is a public promise
  (a contract), so it needs care to change once it's out there.

## Open questions

| # | Question | Why it matters | Status |
|---|---|---|---|
| Q2 | What happens after a plan is approved? A record, a spec someone builds from, or generated code stubs? | Decides how detailed a plan must be | Open |
| Q4 | Once planned code is written, what happens to the plan? Do planned parts become "existing"? Do we show where the code drifted from the plan? | Decides whether the plan stays live or is used once | Open |
| Q5 | Where do library (non-executable) assemblies appear? Inside each service that uses them, or as one shared box? | A very common thing to look for in a dependency view | Open |
| Q6 | Below the assembly level, does the map follow folders or namespaces? | Decides what "drilling into a service" shows | Open |
| Q7 | Can a system span several repos, or is it one codebase per map? | Big scope decision for v1 | Open |
| Q9 | What must a language adapter provide? Only reading code (the existing map), or also handling planned parts, e.g. turning an approved plan into code stubs in that language? | Decides how big and hard an adapter is to write; tied to Q2 | Open |
| Q10 | What are the language-neutral names for each zoom level (e.g. "build unit" for assembly, "type" for class)? | Users see these words everywhere; adapters fill them in | Open |
| Q11 | Do all languages have to fit the same zoom levels, or can an adapter add or skip levels (e.g. a language with no classes)? | Decides how flexible the adapter contract must be | Open |
| Q12 | Can one map mix languages (e.g. a .NET backend and a TypeScript frontend in the same system)? | Common in real systems; affects how dependencies across languages are shown | Open |
| Q14 | Does the reviewer need VizArchitect installed, or should a plan be viewable without it? | Affects how easy reviews are for people who aren't planners | Partly answered: reviewers open the folder in VizArchitect. Still open: is a view-only export ever needed? |
| Q15 | Can reviewers leave feedback on a plan inside VizArchitect (comments on a node), or does all feedback happen outside too? | Decides whether there's any review feature at all | Open |
| Q16 | Can a plan be partly built from AI suggestions (e.g. an agent drafts, the user edits), or is planning only manual? | The user plans, but AI help could still be a feature | Open |

| Q21 | How does the stored actual state stay current with the code? Re-scanned every time the folder opens, refreshed on request, or something else? | A stale snapshot means the "existing" part of the map is wrong | Open |
| Q22 | Does a reviewer need the code on their machine, or is the folder alone enough to review a plan? | If the snapshot is enough, reviews get much easier (ties to Q14) | Open |
| Q23 | When the code changes after a plan was made, what happens to the plan? Does VizArchitect flag the parts that no longer line up? | Plans are diffs, so they can conflict with newer code | Open |
| Q24 | How does the pointer to the code work on a different machine? A path relative to the folder, a repo address plus a commit, or something else? | A fixed path on the planner's machine breaks for reviewers | Open |
| Q30 | Can you drill from an integration point down into the code that implements it (e.g. the method behind an API)? Since users define integration points by hand, can they link one to a place in the code? | Ties integration points to the zoom-to-code idea | Open |
| Q33 | Are integration patterns defined per system folder, or can a set of patterns be shared across systems (e.g. a team-wide library)? | Teams usually use the same few patterns everywhere; redefining them per folder is repetitive | Open |
| Q34 | Besides the required name, what kinds of fields can a pattern define? Free text only, or also choices from a list, numbers, links to other items on the map? | Decides how structured and searchable integration point details are | Open |
| Q26 | With several plans in one system: are they independent alternatives, or can one plan build on another? | Decides whether plans are diffs from the actual state only, or can also be diffs from another plan | Open |

Answered: Q1, who plans and approves. Q3, how the top levels are built. Q8, languages:
multi-language through adapters, .NET first. Q13, how a plan reaches a reviewer: it's a folder,
and sharing it is outside the product. Q17, the folder points to the code. Q18, the folder holds
the actual state plus plans stored as diffs. Q19, readable files, but speed wins. Q20, one folder
per system. Q25 and Q31, other systems (including outside services) appear as abstract systems.
Q27, integration points use user-defined patterns with a required name. Q28, the user defines
integration points. Q29, integration points sit with the system that owns them; one system is
open at a time. Q32, system folders never refer to each other, so nothing is kept in sync (see
**Decisions so far**).

## Risks

- **Scope.** "From whole system down to every line of logic, in several dimensions, with
  planning" is very large. v1 needs one narrow slice that proves the idea.
- **Overrides going stale.** If a user regroups assemblies or systems and the code later changes
  (an assembly is renamed, added, or removed), the saved grouping can break. We'll need a rule for
  this.
- **Plans drifting from the code.** Plans are diffs against a stored snapshot of the code. Every
  time the code changes, the snapshot can fall behind and plans can stop lining up. If this isn't
  handled well, reviewers will be looking at plans against an outdated picture of the system.
- **Abstract systems going out of date.** Folders never refer to each other, so when a real system
  changes an integration point, every other folder that describes it as an abstract system stays
  as it was. This is a deliberate trade for simplicity. Keeping those descriptions current is up to
  the people who own each folder.
- **Designing around .NET by accident.** We're proving the idea with .NET only, so .NET ideas
  (assemblies, namespaces, classes) can quietly leak into the general product. That would make
  adapters for other languages awkward. Testing the language-neutral levels on paper against a
  second, quite different language (e.g. TypeScript or Python) would catch this early.
