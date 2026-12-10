# Request: Keep each member's method flow in its own file

**Source:** reported directly

> When I generated the code for MiRead and tried to push to GitHub, I was notified that the code
> files are too big (100MB). We need to break those up so flows are in their own file to have
> smaller files.
>
> * Each file should get their own file for their flow.
> * Don't nest member flows in members. If a member B is called by member A, make member A's flow
>   reference member B, not duplicate it. This should cut down on total size.

**Clarified with the user** (2026-12-09):

- "Each file should get their own file for their flow" first meant one flow file per source code
  file. The user then chose to split by **member** instead: **every** member that has a method
  flow gets its own file, with no exceptions, however small its flow.
- The user also asked to **minify** the files. Only the files the product writes from reading code
  are minified (see **Behavior changes**).

## Refactor goal

Today `JsonSystemFolderStore` writes each build unit's generated code to one
`code/<component-id>.<build-unit-id>.json` file, and every `CodeNodeFileDocument` in it carries its
member's whole `FlowFileDocument` inline. The files are written indented. For MiRead, the
`miread-dotnet-tests.miread-backend-tests` code file is 142 MB: about 50 MB of it is the 2,100
inline flows and about 51 MB is the 93,000 links. GitHub refuses any file over 100 MB, so the
system folder can't be pushed.

The refactor:

1. Moves each member's method flow out of its build unit's code file into a file of its own, one
   per member that has a flow (4,872 files for MiRead).
2. Writes the generated files (build unit code files, the new flow files, external package files)
   minified instead of indented.
3. Keeps flows **referencing** the members they use instead of copying those members' flows.
   **This already holds today**: a stored `FlowStepFileDocument` names the member it uses by
   component, build unit (or package) and key, and the expansion into used members' flows happens
   only when the flow is drawn (`MethodFlowBuilder`). In MiRead, the deepest stored nesting is 3–5
   levels, and all of it comes from a method's own decisions, loops, try blocks and inner functions.
   The new layout must keep it this way.

Measured on MiRead's current system folder, splitting and minifying together bring the biggest
file from 142 MB to about 47 MB (the backend-tests build unit's links). The biggest single flow
file would be about 425 KB.

How the files are named, laid out and read is `/mich-architect`'s to design.

## Behavior changes

| # | Change | Action it affects | Why the refactor causes it | Decision |
|---|--------|-------------------|----------------------------|----------|
| BC1 | The system folder holds one file per member with a method flow, instead of every flow sitting inside its build unit's code file. People sharing the folder see thousands more files (4,872 for MiRead). | 1.2, 2.1 | It's the refactor goal itself. | Approved (requested) |
| BC2 | The files the product writes from reading code (build unit code files, flow files, external package files) are minified, so they're no longer readable by people or diff cleanly. The system file, component, build unit, external system, package group and plan files stay readable. | 2.2, 6.1 | The user asked to minify. It breaks the System Folder rule "its files should be readable by people". | Approved |
| BC3 | A system folder saved in the old layout still opens, but its method flows aren't available until the build unit is refreshed. Scoping into a method says "Refresh this build unit to see its method flows." | 3.3 | The new layout reads flows from their own files, and old folders don't have them. | Approved |

## Breakdown

Marks: **A** already in the product, **B** in the product but needs to change, **C** not in the
product.

1. **How will a build unit's method flows get into the system folder?**
   1. **When are they read from the code?** When a build unit is generated or refreshed, its
      language adapter reads the flow of each method, property with code and operator. **A**
   2. **Where are they kept?** Each member with a method flow gets its own file in the system
      folder (BC1). **B** (today every flow sits inside its build unit's generated code)
   3. **How does a flow point to a member it uses?** By naming the member (its build unit or
      external package, and the member), never by copying that member's flow into it. **A**
   4. **When do they reach the folder?** In the desktop app, at File → Save, with all unsaved work
      at once. In the command-line app, as soon as the command runs. **A**
   5. **What if a save fails partway?** The folder is left as it was, every flow file included,
      and the user is told why. **A**
   6. **What happens to a member's flow when a refresh finds the member gone, or no longer with a
      flow?** Its flow is gone from the folder too; nothing stale is left behind. **A**
   7. **What happens to a build unit's flows when the build unit is removed?** They're removed
      with it. **A**
2. **How will people share a system folder?**
   1. **How do they share it?** However the team likes, for example by committing it to the
      repository. Every file in it must be small enough to push to GitHub (BC1). **B** (today a
      big build unit's generated code can't be pushed)
   2. **What stays the same on every machine?** Nothing specific to one machine is kept in it, so
      it works on any team member's machine. **A**
3. **How will the apps read method flows back?**
   1. **When a system is opened?** Opening the system file doesn't read the code, so it stays
      fast. **A**
   2. **When the system's code is loaded?** Every flow saved in the folder is available exactly as
      it was before it was saved. **A**
   3. **What about a folder saved before this change?** It opens, but a build unit's method flows
      aren't available until it's refreshed (BC3). **B** (today they're read from the build unit's
      generated code)
   4. **What about a build unit read before method flows were added?** It must be refreshed first,
      as today. **A**
   5. **What if the folder changes while the desktop app is open?** With no unsaved work, the
      desktop reloads the system, keeping the user's place, whether the change is in a flow file or
      any other file. **A**
4. **How will an architect see a method flow?** By scoping into a method, property with code or
   operator. The flow shows the same steps, class boxes, decisions, loops, try blocks, exits and
   inner functions, expanding each used member of the system into its own flow, with arrows back
   for recursion and external members as leaves. What's opened and collapsed is kept while the
   system is open. **A**
5. **How will an agent see a method flow?** With the command-line app's `flow show`, reporting the
   same flow the desktop shows. **A**
6. **How will people read the files in the system folder?**
   1. **Which ones can they read?** The system file and the component, build unit, external
      system, package group and plan files stay readable by people. The files the product writes
      from reading code are minified (BC2). **B** (today every file is readable)
7. **How will a plan change a method flow?** While a plan is open, an architect or agent adds,
   changes, moves and removes steps. The changes are kept in the plan file, not in the member's
   flow file, and show in plan colors. **A**

## Domain model

**Concepts**

| Concept | Status |
|---------|--------|
| System Folder | documented |
| Method Flow | documented |
| Member | documented |
| Member Use | documented |
| Build Unit | documented |
| External Package | documented |
| Language Adapter | documented |
| Plan | documented |
| Plan File | documented |
| System File | documented |

**Behavior**

- **Reading flows (1.1)**: a Language Adapter reads a Member's Method Flow from a Build Unit's
  code. *Event*: when the build unit is generated or refreshed.
- **Keeping flows (1.2, 1.3)**: a System Folder holds one file per Member's Method Flow. A Member
  Use in a flow names the Member it uses (in a Build Unit or External Package). *Policy*: only a
  member that has a method flow gets a file. *Policy*: a flow never holds another member's flow.
- **Saving (1.4–1.7)**: *Event*: at File → Save in the desktop app, or when a command runs in the
  command-line app. *Policy*: a save that fails leaves the folder as it was. *Policy*: if a member
  or its build unit is gone, so is its flow file.
- **Sharing (2)**: *Policy*: every file must be small enough to push to GitHub. *Policy*: the
  folder holds nothing specific to one machine.
- **Loading (3)**: *Event*: when the system's code is loaded. *Policy*: if a build unit was saved
  in the old layout, or read before method flows were added, its flows aren't available until
  it's refreshed.
- **Readability (6)**: *Policy*: only the files written from reading code are minified.
- **Planning (7)**: a Plan changes a Method Flow; the change is kept in its Plan File.

## Domain changes

**Redefines**

- **System Folder** (`storage/system-folder.md`), from breakdown 1.2 and 6.1 (BC1, BC2).
  - **Concept doc, Rules**: change "Its files should be readable by people, unless that would
    noticeably slow the product down." to "Its files should be readable by people, except the
    files the product writes from reading code (each build unit's code, each member's method
    flow, each external package), which are minified so they stay small enough to share." Add the
    rule "Each member's method flow is kept in a file of its own, so no one file grows with the
    size of a build unit's code."
  - **Concept doc, In code**: update the **Data** bullet to name where flow files are kept, once
    built.
  - **Related concept docs**: none.
  - **`README.md`**: no change.
  - **`ontology.ttl`**: no change (no relationship or one-line meaning changes).
- **Method Flow** (`map/code/flow/method-flow.md`), from breakdown 1.2 and 3.3 (BC1, BC3).
  - **Concept doc, Rules**: change "A build unit last read before method flows were added must be
    refreshed first" to "A build unit last read before method flows were added, or saved before
    each flow was kept in its own file, must be refreshed first". Add the rule "A method flow is
    kept in its own file and names the members it uses; it never holds a copy of their flows."
  - **Concept doc, In code**: update the **Data** bullet to the flow's own file, once built.
  - **Related concept docs**: none.
  - **`README.md`**: no change.
  - **`ontology.ttl`**: no change.

## Non-functional requirements

- **Size**: no file in a system folder is over GitHub's 100 MB limit. For MiRead, the biggest file
  should end up around 47 MB, which is also under GitHub's 50 MB warning. (From the request.)
- **Speed**: opening a system, loading its code, saving and generating or refreshing a build unit
  don't feel noticeably slower than today, with MiRead's 4,872 flow files. (Implied by the System
  Folder rule that files are readable "unless that would noticeably slow the product down", and
  "opening the system file … stays fast".)
- **Portability**: a system folder works on any team member's machine, so every flow file's name
  must be valid on Windows, macOS and Linux, including members with long names. (From the System
  Folder rule "nothing specific to one machine".)

## Open questions

None.

## Completion checks

- [x] C1 every breakdown question has an answer, or an open question that asks for it.
- [x] C2 every domain concept in the breakdown is in the **Domain model**.
- [x] C3 every concept the request adds, renames, redefines or retires is in **Domain changes**,
  and nothing else is.
- [x] C4 every open question has an answer.
- [x] C5 nothing outside **Refactor goal** cites or refers to code or parts of the codebase.
- [x] C6 every behavior change the refactor goal causes is in **Behavior changes**, approved or
  rejected by the user, and every answer marked B or C comes from an approved one.
- [x] C7 every domain change comes from an approved behavior change.

**Fixed while checking:** "Each file" was first read as each member; the user corrected it to
each source code file, then chose each member. Recorded under **Clarified with the user**.
