# Refactor request: Generate build units side by side

**Source:** reported directly

> I noticed that it seems like when code is being generated, it only generates one build unit at a
> time. There's an opportunity to parallelize this.
>
> Every time you generate code, generate each requested build unit in its own process. Single build
> unit generation requests just use this same workflow but simply only get one process. When you
> click the system-wide "refresh all code", every build unit gets generated in its own process.
>
> The issue with this is obviously when build units need to reference other build units. To handle
> this, as soon as the build unit generation process knows about the dependency on another build
> unit, it raises a "build unit dependency request" to the parent process and then moves on to
> generate other code in it that doesn't need that dependency while it waits asynchronously on the
> parent process's response. Whenever the parent process receives one of these requests, it will
> check the generation status of the build unit being depended upon (is it already in the process of
> generating, is it done generating, is it going to generate but hasn't started yet, or is that build
> unit not registered to generate but needs to be generated, etc.). It waits for that build unit to
> finish generating (starting the generation then and there if needed such as if the build unit has
> never been generated), and then when the generation is done, it responds to the original build
> unit needing the dependency.

**Terms used below**

- **Generating**: reading build units' code into the map through their language adapters (it never
  writes code).
- **Run**: one generating, start to end. It reads each build unit at most once and can grow while it
  goes (spec 021's meaning).
- **Generation limit**: how many build units one run may read at the same time. A setting kept on
  each machine.
- **Loading screen** and **log**: as in spec 021.

**Absolute terms**

- "**Every time** you generate code": means every way a run starts, without exception (Generate /
  Refresh Code on a build unit, Refresh All Code, the "Generate this build unit's code now?"
  prompt, Refresh on a mismatched line, `code generate`, `code refresh-all`).
- "**every** build unit gets generated in its own process" (Refresh All; "process" later became
  "its own read, at the same time as the others", see **Refactor goal**): only build units that are
  actually read. One with no language adapter or no code path still just gets its problem, as
  today, and no read is started for it.
- "**each** requested build unit in its own process": not all at once. At most the generation limit
  (5 by default) are read at the same time. The rest wait their turn.

## Refactor goal

**What changes:** Today, one run reads its build units strictly one after another, inside the app's
own process. The core generation run drains a first-in, first-out queue, waits for each read, and
adds build units that it finds along the way to the end of that queue. The refactor runs each
build unit's read **on its own task** (`Task.Run`), so up to the generation limit of them run at
the same time on separate threads of the same app. The run (the **parent**) coordinates those
reads. A single-build-unit request goes through the same path with one read.

The request first asked for a separate **child process** per build unit. During `/mich-architect`
(D1, 2026-12-17) the user chose reads on tasks inside the app instead: same speed-up, with no
second program to start and no results to send between programs. The only thing lost is that a
hard crash (out of memory, stack overflow) still ends the app (see BC6).

**Cross-build-unit dependencies, as the user proposes:**

- When a read learns that its build unit depends on another build unit, it sends a
  **build unit dependency request** to the parent. Then it keeps reading whatever doesn't need that
  answer.
- The parent looks up where the depended-on build unit stands in this run:
  - being read now
  - finished
  - queued but not started
  - not in the run but needs reading (for example, never generated)
  - not a build unit of the system yet, so it would be added
- If needed, the parent starts reading the depended-on build unit, then answers the read.

**Why:** a run is faster when build units are read at the same time. Today a Refresh All of MiRead
takes about a minute.

**Notes for the architect (found while researching, not decisions):**

- **A dependent build unit doesn't use what its dependency's read produces.** When a read meets a
  reference to another project, the run only maps that project to its owner: an existing build
  unit, one planned earlier in the run, a newly planned one, or an outside package. That mapping is
  known as soon as the parent has decided the owner. So the parent may be able to answer a
  dependency request **right away**, without waiting for the dependency's read to finish. The
  architect should confirm whether waiting is needed at all.
- **Reference loops must still work.** Today, build unit A referencing B while B references A is
  read once each, and the run finishes. If each read waits for the reads it depends on to finish,
  a loop would freeze. With a limit of 5, waiting reads could also fill every slot and freeze the
  run. Waiting on a dependency must never stop the run from finishing.
- **The run keeps state that a parent must own.** The parent must own:
  - the set of build units already read or queued
  - the planned new build units and their names and IDs
  - the run's external packages
  - the progress totals

  Results are applied once, as one change, after every read is done. The edit lock and the
  "already generating" guard belong to the parent. A read must never write the system folder or
  take the lock.
- **Today's readers already start helper processes.** The C# reader starts a .NET build host for
  each read. The TypeScript reader starts a `node` process for each read. Each C# read loads a
  full project and the projects it references.

## Behavior changes

| # | Change | Action it affects | Why the refactor causes it | Decision |
|---|---|---|---|---|
| BC1 | Build units are read side by side, so a run with several build units finishes sooner, and the machine is busier during it. | 3 | The refactor's whole purpose. | Approved (the request asks for it) |
| BC2 | How many build units are read at once is a machine setting, 5 by default. It's changed by editing this machine's settings file (there's no screen for it yet), and a missing or bad value quietly means 5. | 3.1 | Reading every build unit at once could overload the machine. | Approved (user's answer) |
| BC3 | The command-line app's `code generate` and `code refresh-all` take an option that overrides the generation limit for one run. | 3.1.3 | Lets an agent or developer choose the limit per run. | Approved (user's answer) |
| BC4 | The loading screen shows an overall "X of Y build units done", plus one line for each build unit being read: its stage, member and member count. Today it shows one build unit's line. | 6 | Several build units are read at once, so one line can't show them all. | Approved |
| BC5 | The command-line log's lines from different build units mix together, each still naming its build unit. The `[n/total]` count no longer means "the build unit being read is the nth". | 7 | Several build units report progress at once. | Approved |
| BC6 | If reading one build unit fails unexpectedly (the reader throws an error instead of reporting a problem), that build unit gets a code problem and keeps its old contents. The other build units finish and are kept as normal. Today such a failure likely ends the whole run with nothing kept (not yet proven). A hard crash (out of memory, stack overflow) still ends the app, as today. | 8.2 | Each read runs on its own task, so its error can be caught on its own. | Approved (narrowed to unexpected errors when D1 chose reads on tasks, 2026-12-17) |
| BC7 | Build units added along the way could get different names, IDs or a different component depending on which read finishes first. | 4.2 | Build units are found in a different order when reads run side by side. | Rejected (keep current behavior) |

## Breakdown

Marks: **A** already in the product, **B** in the product but needs to change, **C** not in the
product.

1. **How will a run start?** Every way it starts today, all using the new way of reading:
   - from the desktop app: Generate / Refresh Code on a build unit's menu, Refresh All Code
     (Ctrl+R), confirming "Generate this build unit's code now?" after adding a build unit or
     setting its code path, and Refresh on a mismatched line
   - from the command-line app: `code generate` with one or more build units, or `code refresh-all`

   **A**
2. **How will the run know which build units to read?**
   1. **Which ones?** The requested ones, or for Refresh All, every build unit of the system. A
      build unit with no language adapter or no code path gets its problem and isn't read. **A**
   2. **How many times?** Each build unit is read at most once per run. Asking for one twice reads
      it once. **A**
3. **How will the build units be read?** Up to the generation limit at the same time. A run of one
   build unit reads just that one. **B** (today one after another; BC1)
   1. **How is the generation limit set?** It's a setting kept on each machine, used by both the
      desktop and command-line apps. It's 5 until someone changes it. **C** (BC2)
      1. **How is it changed?** By editing the machine's settings file by hand. There's no screen
         for it yet; a desktop settings screen is a future idea. **C**
      2. **What if it's missing or isn't a whole number of 1 or more?** The run quietly uses 5 and
         never fails because of it. **C**
      3. **Can one command-line run use a different limit?** Yes. `code generate` and
         `code refresh-all` take an option that sets the limit for that run only. A bad value is
         refused, like any other bad option, before anything is read (assumed: the user didn't say). **C** (BC3)
   2. **What happens when the run has more build units than the limit?** The rest wait their turn
      and start as others finish. **C**
   3. **Does reading side by side change what the map ends up holding?** No. Each build unit's
      contents, links, external packages and package groups come out exactly as reading them one
      after another would give. **A** (must stay true)
4. **How will a run handle a build unit that the code being read uses?**
   1. **One that exists but was never generated?** It's added to the run and read too, once, and
      the run's total rises. **A**
   2. **One that doesn't exist yet?** It's reused by code path if it's elsewhere in the system, or
      else added to the same component with its details filled in, with a number added to a taken
      ID or name. The names, IDs and component it gets are the same every time, whatever order the
      reads finish in: the same as reading one after another in the order they were requested.
      **A** (must stay true; BC7 rejected)
   3. **One that was already generated?** It isn't read again unless it was asked for. **A**
   4. **Build units that use each other (a loop)?** Each is read once, and the run finishes. **A**
      (must stay true)
5. **How will the run's results be kept?**
   1. **When?** All together, once every read is done, as one change to the system's actual
      state, even while a plan is open. **A**
   2. **Saved how?** The desktop app keeps it as unsaved work until File → Save; the command-line
      app saves it straight away. **A**
   3. **When does a build unit show it was generated?** It gets its new "last generated" time; on
      Refresh All, the system's "last refreshed" time is set too. **A**
6. **How will an architect see progress in the desktop app?**
   1. **What does the loading screen show?** "Generating code…", an overall "X of Y build units
      done" (the total can rise while the run goes), and a line for each build unit being read
      right now: its name, stage, and in a stage that goes member by member, the member (as
      `Type.Member`) and its count in the stage. **B** (BC4)
   2. **What about build units waiting their turn?** They aren't listed. They count in the total.
      **C**
   3. **How often does it change?** Whenever any build unit being read moves on, without slowing
      generating. **A**
   4. **When does it go away?** When the run ends, however it ends. **A**
   5. **What can the architect do meanwhile?** The same as today: the map is covered, and saving,
      opening or closing plans and editing wait for the run to end. **A**
7. **How will an agent or developer see progress in the command-line app?**
   1. **Where?** As log lines, always on, apart from the answer. **A**
   2. **What does each line say?** Its build unit, the stage, and, when there is one, the member
      and its count in the stage. Lines from build units read at the same time mix together. The
      architect decides what the run count on each line shows now. **B** (BC5)
   3. **How many lines?** A line for each stage of each build unit and for each member, with no
      limit, as today. **A**
   4. **Does the answer change?** No. It's still exactly one answer, the same as today. **A**
8. **How will a run that goes wrong partway show?**
   1. **A build unit whose code can't be read?** That build unit gets its code problem and keeps
      its old contents. The rest of the run carries on. Afterwards the desktop app lists the
      problems ("Some code couldn't be read:"), and the command-line app's answer lists each build
      unit with its problem. **A**
   2. **Reading a build unit fails unexpectedly?** The same as 8.1: that build unit gets a code
      problem, and the rest carry on. A hard crash (out of memory, stack overflow) still ends the
      app, as today. **B** (BC6)
   3. **A rule refuses the run?** For example, a build unit isn't in the system, the system is
      already generating, another app holds the edit lock, or the result breaks a rule. Nothing is
      kept, the desktop app shows why, and the command-line app's answer is the failure. Any reads
      already going are stopped. **A**
9. **How will two runs be kept apart?**
   1. **In the same app?** Only one run per open system at a time. A second one is refused with
      "Code is already being generated. Wait for it to finish." **A**
   2. **Across apps?** The run holds the system's edit lock from before the first read until it
      ends, so no other app can change the system meanwhile. **A**

## Domain model

**Concepts**

| Concept | Status |
|---|---|
| System | documented |
| Build Unit | documented |
| Language Adapter | documented |
| Member | documented |
| External Package | documented |
| Package Group | documented |
| Component | documented |
| Code Location | documented |
| Actual State | documented |
| Plan | documented |
| Edit Lock | documented |
| System Folder | documented |

Generating, the run, its stages, the loading screen and the log are as spec 021 described them, not
separate concepts. The generation limit is a machine setting, like the
[Code Editor](../../docs/domain/tools/code-editor.md) picked once per machine. It's a rule of how a
run reads build units, not a concept of its own.

**Behavior**

- **Starting a run (1, 2)**: an architect or agent asks to generate or refresh one or more Build
  Units of the System. *Event*: when they pick a generate action or run a generate command.
  *Policy*: only build units with a Language Adapter and a code path are read. *Policy*: each Build
  Unit is read at most once per run.
- **Reading (3)**: the run has the Language Adapter read up to the generation limit of Build Units
  at the same time. *Policy*: the limit is the machine's setting, 5 if it's missing or bad, or the
  command-line option for that run. *Event*: when a read ends, the next waiting Build Unit starts.
  *Policy*: the result is the same as reading one after another.
- **Using another build unit (4)**: a read finds code that uses another Build Unit, an External
  Package or a project with no build unit. *Policy*: a never-generated Build Unit joins the run. A
  missing one is reused by code path or added to the same Component with the same name and ID it
  would get read one after another. An already-generated one isn't read again. *Policy*: loops
  still finish.
- **Keeping results (5)**: the run changes the System's Actual State once, after every read.
  *Event*: when the last read ends. *Policy*: the desktop keeps it unsaved, and the command-line app
  saves it into the System Folder.
- **Progress (6, 7)**: each Build Unit being read reports its stage and Member. *Event*: each time
  any of them moves on. *Policy*: the answer of a command never changes.
- **Failures (8)**: *Policy*: a Build Unit that can't be read, or whose read fails unexpectedly, gets a code
  problem and keeps its contents, and the run carries on. *Policy*: a rule that refuses the run
  keeps nothing.
- **Guarding (9)**: *Policy*: one run per open System, and the Edit Lock is held for the whole run.

## Domain changes

- **Redefines — Build Unit** (from 3, 3.1, 8.2): how build units are read in a run.
  - **Concept doc** (`map/build-unit.md`), **Rules**:
    - Add: "A run reads up to this machine's generation limit of build units at the same time (5
      unless changed in the machine's settings, or by the command-line option for one run). The
      result is the same as reading them one after another."
    - Add: "If reading a build unit fails unexpectedly, it gets a code problem and keeps its
      contents from before, and the run carries on."
    - Change: "When generating finds that the code uses another build unit that hasn't been
      generated, that one is generated first." Replace "is generated first" with "is added to the
      run". (The doc was already wrong: today it's read after the build unit that found it.)
  - **Related concept docs**: none.
  - **`README.md`**: no change to its entry.
  - **`ontology.ttl`**: no change (no new concept or relationship).

## Non-functional requirements

- **A run with several build units finishes sooner than reading them one after another.** For
  example, a Refresh All of MiRead, about a minute today. (Implied: the request is about speed.)
- **The machine stays usable during a run.** No more than the generation limit of build units are
  read at once. (From the user's answer.)
- **Showing progress doesn't slow generating.** (Carried over from spec 021.)
- **The command-line answer doesn't change.** Every command still prints exactly one answer of the
  same shape, and progress never mixes into it. (Carried over from the command-line app's rule
  that agents rely on.)

## Open questions

- **OQ1** (3.1.2): What should happen if the generation limit is missing or isn't a whole number of 1
  or more?
  - **Answer:** Quietly use 5. Generation never fails because of the setting.
- **OQ2** (3.1, 3.1.3): Does the command-line app use the same machine setting?
  - **Answer:** Yes, and `code generate` / `code refresh-all` also take an option that overrides it
    for one run.
- **OQ3** (3): Is "every build unit in its own process" all at once?
  - **Answer:** No. At most 5 at a time by default, set as a machine setting with no screen yet.
    A future idea is recorded for a desktop settings screen.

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

**Fixed while checking:**

- "Process", "task" and "parent" are kept only in **Refactor goal**. Everywhere else they're
  "read at the same time".
- The waiting-turn answers (3.2, 6.2) are marked C. They come from BC2 (the limit) and BC4 (the new
  loading screen).
- 3.1.3's handling of a bad option value is an assumption that follows the command-line app's usual
  rule. It's marked as an assumption rather than left as an open question.
- The Build Unit doc's "generated first" wording is fixed under the BC2 and BC6 redefinition,
  because that rule is being rewritten anyway.
