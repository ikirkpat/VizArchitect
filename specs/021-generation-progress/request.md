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
- **Stage**: one part of reading a build unit. Today a build unit is read in this order: its
  project is loaded and compiled (no member is known yet), its types and members are read, the
  calls between members are found, inheritance is found, and each member's method flow is read.
  The same member is visited in several stages.
- **Generation progress**: what a run is doing right now: which build unit, which stage, and which
  member, if the stage has one.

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
      member, and it's often the longest wait. What shows then is open (OQ1).
   5. **How far along is the run?** Open whether progress shows counts, such as "build unit 3 of
      13" or "member 120 of 996" (OQ3). The run can grow while it goes, so a build unit count can
      rise.
   6. **What about every language adapter?** Every language adapter must report its progress the
      same way, so progress shows whatever language a build unit is in. C# is the only adapter
      today. **C**
3. **How will an architect see progress in the desktop app?**
   1. **Where?** On the loading screen, in place of, or under, "Generating code…". **B** (today
      it shows only that text)
   2. **What does it show?** The build unit being read and the member being read at that moment
      (with the stage, if OQ2 says so, and the counts, if OQ3 says so). **C**
   3. **How is the member named?** Open (OQ4): for example `Service.Place`, or with its namespace.
   4. **How often does it change?** As often as the member changes, but never so fast that it
      can't be read or that it slows generating (see the non-functional requirements). **C**
   5. **When does it go away?** When the run ends, however it ends (finished, a build unit's code
      couldn't be read, or a rule refused the run), along with the loading screen, as today.
      **A**
4. **How will an agent or developer see progress in the command-line app?**
   1. **Where?** As a log, one line at a time, while `code generate` or `code refresh-all` runs.
      **C**
   2. **What does each line say?** The build unit and the member being read (with the stage and
      counts, as OQ2 and OQ3 decide). **C**
   3. **Does it change the command's answer?** No. The command still prints exactly one answer,
      the same JSON as today, and an agent reading the answer never has to skip log lines. **A**
      (must stay true)
   4. **Is it always on?** Open (OQ5): always, or only when asked for.
   5. **How many lines?** Open (OQ6): MiRead has about 4,900 members with a method flow and
      thousands more without, and each is visited in several stages. One line per member per
      stage would be tens of thousands of lines.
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
| Generation Progress | new |

Generating, the run, the stage, the loading screen and the log are described under the concepts
above and in **Terms used below**; the domain docs already describe the run's rules under Build
Unit ("each build unit is generated at most once per run"). They're not separate concepts here.

**Behavior**

- **Starting a run (1)**: an architect or agent asks to generate or refresh one or more Build
  Units of the System. *Event*: when they pick Generate Code or Refresh All, confirm generating a
  new build unit, or run `code generate` or `code refresh-all`.
- **Reporting progress (2)**: a Language Adapter reports Generation Progress while it reads a
  Build Unit: the build unit, the stage and the Member it's on. *Policy*: a member is reported only
  in stages that go member by member. *Event*: each time it moves to the next member, stage or
  build unit. *Policy*: every language adapter reports progress the same way.
- **Showing progress in the desktop (3)**: the loading screen shows the latest Generation
  Progress. *Event*: when progress changes, and gone when the run ends. *Policy*: it never changes
  so fast that it can't be read or slows generating.
- **Showing progress in the command-line app (4)**: the command writes Generation Progress as log
  lines. *Policy*: the command's one answer stays exactly as it is today. *Policy*: whether it's
  always on (OQ5) and how many lines (OQ6) are open.
- **Failures (5)**: *Policy*: if a build unit's code can't be read, the run carries on and
  progress moves to the next build unit. *Policy*: if a rule refuses the run, progress ends with
  it.

## Domain changes

**Adds**

- **Generation Progress**, in `Adapters`, from breakdown 2: what a run of generating is doing
  right now: the build unit being read, the stage it's in and, when the stage goes member by member,
  the member being read.
  `/mich-docs-init-domain-concept "Generation Progress" Adapters`

**Redefines**

- **Language Adapter** (`adapters/language-adapter.md`), from breakdown 2.2, 2.3 and 2.6.
  - **Concept doc, Rules**: add "While it reads a build unit, an adapter reports its
    [Generation Progress](generation-progress.md): each stage as it starts it, and each member as it
    gets to it in the stages that go member by member."
  - **Concept doc, Related**: add "**reports** [Generation Progress](generation-progress.md) —
    while it reads a build unit".
  - **Related concept docs**: none beyond the new concept's own doc.
  - **`README.md`**: change the Language Adapter entry to "… reads each method's flow, and reports
    what it's reading as it goes; C# is the first."
  - **`ontology.ttl`**: update `:LanguageAdapter`'s `rdfs:comment` to match the README entry, and
    add `:reportsGenerationProgress` (`rdfs:label "reports"`, domain `:LanguageAdapter`, range
    `:GenerationProgress`). The new concept's class comes from the init skill.

## Non-functional requirements

- **The command-line answer doesn't change.** Every command still prints exactly one JSON answer
  of the same shape; progress never mixes into it. (From the command-line app's documented rule
  that every command prints one answer, which agents rely on.)
- **Progress can be read.** In the desktop, what's shown doesn't change faster than a person can
  read it. (Implied by "I should see the member".)
- **Showing progress doesn't make generating noticeably slower.** (Implied: progress is there to
  make a long wait clearer, not longer.) A Refresh All of MiRead takes about a minute today.

## Open questions

- **OQ1** (2.4): While a build unit's project is loaded and compiled, there's no member yet, and
  this is often the longest wait. What should show then: the build unit and "Loading project…",
  or something else?
- **OQ2** (2.2, 3.2, 4.2): The same member is visited in several stages (its members, calls,
  inheritance, method flow). Should progress name the stage too ("Reading method flows:
  `Service.Place`"), or only the member?
- **OQ3** (2.5, 3.2, 4.2): Should progress show how far along it is, such as "build unit 3 of 13"
  and "member 120 of 996"? The build unit count can rise during a run.
- **OQ4** (3.3, 4.2): How should the member be named: type and member (`Service.Place`), with its
  namespace (`Orders.Service.Place`), or with its parameters too?
- **OQ5** (4.4): In the command-line app, is the log always on, or only when asked for (for
  example with an option), so agents that don't want it aren't sent it?
- **OQ6** (4.5): In the command-line app, should there be one line per member per stage (tens of
  thousands of lines for MiRead), one per member, one per stage of each build unit, or lines no
  more often than every so often?

## Completion checks

- [x] C1 every breakdown question has an answer, or an open question that asks for it.
- [x] C2 every domain concept in the breakdown is in the **Domain model**.
- [x] C3 every concept the request adds, renames, redefines or retires is in **Domain changes**,
  and nothing else is.
- [ ] C4 every open question has an answer. OQ1–OQ6 are unanswered.
- [x] C5 nothing in the outcome cites or refers to code or parts of the codebase.

**Fixed while checking:** the command names `code generate` and `code refresh-all` are kept: they're
what agents and developers type, the product's own words, not code. Generating, run, stage, loading
screen and log were kept as terms rather than domain concepts, and said so in the domain model.
