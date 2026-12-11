# Request: Show progress while code is generated

**Source:** reported directly

> I want progress to be displayed as code is being generated. I should see the member being
> generated at that moment in the desktop in the loading screen and the cli as a log.

**Terms used below**

- **Generating**: reading build units' code through their language adapters. It happens when an
  architect or agent generates one or more build units, refreshes one, or uses Refresh All, and
  after confirming when a build unit is added or its code path is set.
- **Run**: one generating, start to end. A run reads each build unit at most once, one after
  another, and can grow while it goes: a build unit the code uses that was never generated is added
  to the run and read too.
- **Loading screen**: what the desktop app shows over the map while it generates. Today it says
  only "Generating code…".
- **Log**: lines the command-line app writes as a command runs, apart from its one answer.
- **Stage**: one part of reading a build unit. Today a build unit is read in this order, and
  progress names each stage this way: **Loading project** (its project is loaded and compiled; no
  member is known yet), **Reading members** (its types and members are read), **Finding calls**
  (the calls between members are found), **Finding inheritance**, and **Reading method flows**
  (each member's method flow is read). The same member is visited in several stages.
- **Generation progress**: what a run is doing right now: which build unit and how many of the
  run's build units it has reached, which stage, and, in a stage that goes member by member, which
  member and how many of that stage's members it has reached.

**Absolute terms:** none in the request.

## Breakdown

Marks: **A** already in the product, **B** in the product but needs to change, **C** not in the
product.

1. **How will generating start?**
   1. **From the desktop app?** Generate Code on a build unit's menu, Refresh All, or confirming
      "Generate this build unit's code now?" when a build unit is added or its code path is set.
      **A**
   2. **From the command-line app?** `code generate` for named build units, or `code refresh-all`.
      **A**
2. **How will the product know what a run is doing right now?**
   1. **Which build unit?** The run reads build units one at a time, so there's always one build
      unit being read. **B** (the run knows, but tells no one while it runs)
   2. **Which stage?** The language adapter moves through the stages for each build unit. **C**
      (nothing reports it)
   3. **Which member?** In the stages that go member by member, the language adapter knows the
      member it's on. It reports each one as it gets to it. **C**
   4. **What about the stage with no member?** Loading and compiling a build unit's project has no
      member, and it's often the longest wait. Progress shows the build unit and "Loading
      project…" until the first member is reached (OQ1). **C**
   5. **How far along is the run?** Progress shows two counts: the build unit reached out of the
      run's build units ("build unit 3 of 13"), and, in a stage that goes member by member, the
      member reached out of that stage's members ("member 120 of 996") (OQ3). **C**
      1. **What if the run grows?** The build unit total is the run's total at that moment, so it
         can rise while the run goes ("3 of 13" can be followed by "4 of 14"). **C**
      2. **Where does the member total come from?** The language adapter knows how many members a
         stage will go through when it starts the stage, and reports it with the stage. **C**
   6. **What about every language adapter?** Every language adapter must report its progress the
      same way, so progress shows whatever language a build unit is in. C# is the only adapter
      today. **C**
3. **How will an architect see progress in the desktop app?**
   1. **Where?** On the loading screen, in place of, or under, "Generating code…". **B** (today
      it shows only that text)
   2. **What does it show?** The build unit being read and its count in the run, the stage (OQ2),
      and, in a stage that goes member by member, the member being read and its count in the
      stage. For example: "MiRead.Core (build unit 3 of 13) · Reading method flows:
      `Service.Place` (member 120 of 996)". While a project loads: "MiRead.Core (build unit 3 of
      13) · Loading project…". **C**
   3. **How is the member named?** By its type and its own name, such as `Service.Place`, with no
      namespace or parameters (OQ4); the build unit is already shown next to it. **C**
   4. **How often does it change?** Each time the member, stage or build unit changes, with no
      limit on how often, as long as it doesn't slow generating (see the non-functional
      requirements). **C**
   5. **When does it go away?** When the run ends, however it ends (finished, a build unit's code
      couldn't be read, or a rule refused the run), along with the loading screen, as today.
      **A**
4. **How will an agent or developer see progress in the command-line app?**
   1. **Where?** As a log, one line at a time, while `code generate` or `code refresh-all` runs.
      **C**
   2. **What does each line say?** The same things the desktop shows: the build unit and its
      count in the run, the stage, and, when there is one, the member (named as in 3.3) and its
      count in the stage. **C**
   3. **Does it change the command's answer?** No. The command still prints exactly one answer,
      the same JSON as today, and an agent reading the answer never has to skip log lines. **A**
      (must stay true)
   4. **Is it always on?** Yes, with no option to turn it on or off. It's written apart from the
      answer, so an agent that reads only the answer never sees it (OQ5). **C**
   5. **How many lines?** A line each time a build unit's stage starts, and a line for each
      member it reaches in a stage that goes member by member, with no limit (OQ6). A Refresh All
      of MiRead writes tens of thousands of lines. **C**
5. **How will a run that fails partway show?**
   1. **A build unit whose code can't be read?** The run carries on to the next build unit, and
      that build unit gets its code problem, as today; progress moves on with it. **A** (for the
      carrying on) / **C** (for the progress)
   2. **A rule that refuses the run?** The run stops, and the desktop shows the error as today;
      the command-line app's answer is the failure, as today. **A**

## Domain model

**Concepts**

| Concept | Status |
|---|---|
| Build Unit | documented |
| Member | documented |
| Language Adapter | documented |
| Method Flow | documented |
| System | documented |

Generating, the run, the stage, generation progress, the loading screen and the log are described under the concepts
above and in **Terms used below**; the domain docs already describe the run's rules under Build
Unit ("each build unit is generated at most once per run"). They're not separate concepts here.

**Behavior**

- **Starting a run (1)**: an architect or agent asks to generate or refresh one or more Build
  Units of the System. *Event*: when they pick Generate Code or Refresh All, confirm generating a
  new build unit, or run `code generate` or `code refresh-all`.
- **Reporting progress (2)**: a Language Adapter reports generation progress while it reads a
  Build Unit: the stage it starts, with how many Members the stage goes through, and the Member
  it's on. The run adds which build unit it is and how many build units the run has. *Policy*: a
  member is reported only in stages that go member by member. *Policy*: while a project loads,
  progress says "Loading project…". *Event*: each time it moves to the next member, stage or
  build unit, and each time the run grows. *Policy*: every language adapter reports progress the
  same way.
- **Showing progress in the desktop (3)**: the loading screen shows the latest generation
  progress: build unit and count, stage, and member (as `Type.Member`) and count. *Event*: when
  progress changes, and gone when the run ends. *Policy*: showing it never slows generating.
- **Showing progress in the command-line app (4)**: the command writes generation progress as log
  lines, always, apart from its answer. *Policy*: the command's one answer stays exactly as it is
  today. *Event*: a line when each stage of each build unit starts, and one for each member it
  reaches.
- **Failures (5)**: *Policy*: if a build unit's code can't be read, the run carries on and
  progress moves to the next build unit. *Policy*: if a rule refuses the run, progress ends with
  it.

## Domain changes

None. Generation progress is a UX concept (what the loading screen and the log show while a run
goes), not a domain concept, so it gets no domain doc, and the Language Adapter's meaning doesn't
change.

## Non-functional requirements

- **The command-line answer doesn't change.** Every command still prints exactly one JSON answer
  of the same shape; progress never mixes into it. (From the command-line app's documented rule
  that every command prints one answer, which agents rely on.)
- **Showing progress doesn't make generating noticeably slower.** (Implied: progress is there to
  make a long wait clearer, not longer.) A Refresh All of MiRead takes about a minute today.

## Open questions

- **OQ1** (2.4): While a build unit's project is loaded and compiled, there's no member yet, and
  this is often the longest wait. What should show then: the build unit and "Loading project…",
  or something else?
  - **Answer:** Show the build unit and "Loading project…".
- **OQ2** (2.2, 3.2, 4.2): The same member is visited in several stages (its members, calls,
  inheritance, method flow). Should progress name the stage too ("Reading method flows:
  `Service.Place`"), or only the member?
  - **Answer:** Name the stage too, such as "Reading method flows: `Service.Place`".
- **OQ3** (2.5, 3.2, 4.2): Should progress show how far along it is, such as "build unit 3 of 13"
  and "member 120 of 996"? The build unit count can rise during a run.
  - **Answer:** Show both counts: build unit X of Y (the total can rise) and member X of Y within the stage.
- **OQ4** (3.3, 4.2): How should the member be named: type and member (`Service.Place`), with its
  namespace (`Orders.Service.Place`), or with its parameters too?
  - **Answer:** Type and member, such as `Service.Place`.
- **OQ5** (4.4): In the command-line app, is the log always on, or only when asked for (for
  example with an option), so agents that don't want it aren't sent it?
  - **Answer:** Always on, written apart from the answer, so agents reading the answer never see it.
- **OQ6** (4.5): In the command-line app, should there be one line per member per stage (tens of
  thousands of lines for MiRead), one per member, one per stage of each build unit, or lines no
  more often than every so often?
  - **Answer:** A line when each stage of each build unit starts, then the current member no more often than about once a second.
  - **Amended (2026-12-11, during `/mich-architect` D3):** drop the once-a-second rule. Write a
    line for every stage start and every member, with no limit, and show every member on the
    desktop too.

## Completion checks

- [x] C1 every breakdown question has an answer, or an open question that asks for it.
- [x] C2 every domain concept in the breakdown is in the **Domain model**.
- [x] C3 every concept the request adds, renames, redefines or retires is in **Domain changes**,
  and nothing else is.
- [x] C4 every open question has an answer.
- [x] C5 nothing in the outcome cites or refers to code or parts of the codebase.

**Fixed while checking:** the command-line log is described as "written apart from the answer",
not by where it goes in the operating system, to keep C5. The stage names (Loading project,
Reading members, Finding calls, Finding inheritance, Reading method flows) were added to **Terms
used below**, since progress now shows them. Generation Progress was taken out of the domain
model and the domain changes (it's a UX concept, not a domain concept), along with the Language
Adapter redefinition that only linked to it. Earlier: the command names `code generate` and `code refresh-all` are kept: they're
what agents and developers type, the product's own words, not code. Generating, run, stage, loading
screen and log were kept as terms rather than domain concepts, and said so in the domain model.
