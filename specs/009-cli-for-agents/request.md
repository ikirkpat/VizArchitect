# Request 009: A command-line app for AI agents

**Source:** reported directly.

> I want a CLI app so that I can connect an AI agent to the application to interact with the
> system. You should be able to work on the same system directory in both the CLI app and the
> Desktop app.

**Absolute terms:** none found ("both" names the two apps, not an extreme), so none were clarified.

**Product context:** the product discovery notes say a desktop app is the only front end in v1
(Q44), and that AI help with planning comes later (Q16). This request adds a second front end,
the command line, made for an AI agent (or a person) to drive the product from outside. It
doesn't add AI help inside the product: the agent is an outside user, like a developer. Q44 is
updated to name both front ends.

## Breakdown

Marks: **A** already in the product, **B** in the product but needs to change, **C** not in the
product.

1. **How will an AI agent reach the product?**
   Through a command-line app: the agent runs a command and reads what it prints. **C**
   1. *How will the agent know which commands exist and what they take?*
      The command-line app describes its own commands, their inputs and what they print, so an
      agent can learn them without reading any other docs. **C**
   2. *How will the agent read what a command printed?*
      As JSON with a fixed shape, by default (OQ6). An option prints readable text instead, for a
      person at the terminal. **C**
   3. *How will the agent know a command failed, and why?*
      A failed command says so plainly, in the same form as any other answer, and gives the same
      reason the desktop app would show for the same broken rule. **B**: the reasons exist; only
      the desktop shows them today.

2. **How will the agent pick the system to work on?**
   Each command can name a system folder. Without one, it uses the folder the command is run in
   (OQ5). **C**
   1. *How will the folder be checked?*
      The same way File → Open checks it: a folder without the root index file can't be opened,
      and the agent is told why. **A** (the rule exists; only the desktop applies it today)
   2. *How will a new system be created?*
      A create command makes a system, with its ID, name and optional description, in a folder
      that's empty or doesn't exist yet, under the same rules as the desktop's first save
      (OQ4). **B**: the desktop does this in two steps (New system, then the first save); here
      it's one.

3. **How will the agent look at the system?**
   Through read commands that give the same information the map shows (OQ1). A read never
   changes the folder.
   1. *How will it see the system's details, components, build units and external systems?*
      Lists with each item's ID, name, description and, for build units, its code path and when
      its code was last read, or why it couldn't be. **B**: shown only on the desktop map today.
   2. *How will it see the links?*
      The saved links, and the lines at a given scope: the system, a component, a build unit, or
      a node inside one. Each line has its pattern, count, and whether it's rolled up, mismatched
      or warned. Lines roll up to the boxes directly inside the scope, as on a freshly opened map
      level, and the agent can name boxes to open, as expanding them on the map does (OQ7).
      **B**
   3. *How will it see what's inside a build unit?*
      Its namespaces or folders, files, types and members, in the system's chosen grouping. **B**
   4. *How will it see a rolled-up line's breakdown?*
      The same breakdown Show Breakdown gives. **B**
   5. *How will it find an item by part of its name?*
      The same search as View → Find, best match first. **B**
   6. *How will it see the integration patterns and points it can use?*
      A list of the built-in patterns, their source → target point pairs, and the points on each
      kind of item. **B**

4. **How will the agent change the system?**
   With the same changes, under the same rules, as the desktop app (OQ1).
   1. *Edit the system's details; add, edit, rename and remove components, build units and
      external systems; add and remove links.* **B**
   2. *Set the code location and build units' code paths.* **B**
   3. *Read (generate or refresh) build units' code.* The same as Generate / Refresh Code and
      Refresh All Code, with the same reasons when a build unit's code can't be read. **B**
   4. *How will its changes reach the system folder?*
      Each change command saves to the folder straight away. The command-line app has no unsaved
      work (OQ2). **C**
      1. *What if the change breaks a rule?* Nothing is saved, and the agent gets the reason. **B**
         (as the desktop's dialogs do)
      2. *What if the save fails?* The agent is told why, and the folder is left as it was before
         the command. **B** (as the desktop's save does)

5. **How will both apps work on the same system folder?**
   By taking turns editing: one app at a time holds the system's **edit lock**, and while another
   app holds it, everything else can only read (feedback after design, replacing the merge).
   1. *When does the desktop hold the edit lock?*
      From its first unsaved change until the user saves or discards it (OQ13). With nothing
      unsaved, it doesn't hold the lock. **C**
   2. *When does the command-line app hold the edit lock?*
      For a **session** the agent starts with a lock command and ends with an unlock command, so
      the desktop stays read-only the whole time the agent works. A change command run outside a
      session holds the lock only while it runs (OQ13). **C**
      1. *What if the agent never ends its session?* The session lapses after a set time with no
         command from it (10 minutes), and the desktop can take over (OQ17). **C**
   3. *What can an app do while another app holds the lock?*
      Read only. **C**
      1. *In the command-line app:* read commands work. A change command, or starting a session,
         fails straight away with a "locked" error naming which app holds the lock and since when
         (OQ14). It can't take the lock from the desktop: the desktop user must save or discard
         first. **C**
      2. *In the desktop app:* the whole app is read-only: nothing can be changed, not even as
         unsaved work. A banner across the top says which app holds the lock and since when, for
         example "Read only: the command-line app is editing this system (since 10:42)" (OQ15).
         **C**
      3. *How does the desktop take over an agent's session?* The banner has a Take Over button.
         It asks first, then ends the agent's session; the agent's next command in that session
         fails with a "locked" error saying the desktop took over (OQ17). **C**
   4. *How does the desktop show changes the command-line app saves?*
      The desktop has no unsaved work whenever another app can save, so it reloads the system from
      the folder on its own, keeping the user's place on the map, and going up to the nearest
      level that still exists if the one shown is gone (OQ16). **C**
   5. *How will the command-line app learn about the desktop's changes?*
      It reads the folder each time a command runs, so it sees whatever was last saved. The
      desktop's unsaved work isn't in the folder, so it isn't seen. **C**
   6. *How will both apps find the system's code?*
      They use the same code location on this machine: the shared one from the folder, or this
      machine's own, with the same pick between them. Setting it in either app changes it for both
      (OQ8). **B**: this machine's own is kept only for the desktop app today.

## Domain model

| Concept | Documented? |
|---|---|
| System | Documented (`map/system.md`) |
| System Folder | Documented (`storage/system-folder.md`) |
| Code Location | Documented (`storage/code-location.md`) |
| Actual State | Documented (`map/actual-state.md`) |
| Component, Build Unit, External System, External Package | Documented (`map/`) |
| Namespace, Code Folder, Code File, Type, Member | Documented (`map/code/`) |
| Integration, Integration Pattern, Source / Target Integration Point | Documented (`integration/`) |
| Language Adapter | Documented (`adapters/language-adapter.md`) |
| Edit Lock | **New**: which app may change a system right now, and since when; held by the desktop while it has unsaved work, or by an agent's session |
| Session (of an agent) | Part of the Edit Lock: how long an agent holds it; not its own concept |
| Unsaved work | Used in several docs' rules; not its own concept |
| AI agent | An outside user of the product, like a developer; not a domain concept |
| Command-line app, desktop app | Front ends: ways in to the product, not domain concepts |

### Behavior

**Reach the product (1)**
- *Relationships:* an agent **runs** commands of the command-line app; the app **answers** the
  agent.
- *Policies:* every answer is JSON with a fixed shape, unless readable text is asked for. A failed
  command gives the same reason as the desktop for the same broken rule.

**Pick a system (2)**
- *Relationships:* a command **names** a system folder, or **uses** the folder it's run in; the
  folder **holds one** system.
- *Policies:* only a folder with a root index file is a system folder. A new system's folder must
  be empty or not exist yet. The system's ID and name follow the usual rules.
- *Events:* the folder is read each time a command runs.

**Look at the system (3)**
- *Relationships:* a read **gives** a system's components, build units, external systems, links,
  code nodes, lines at a scope, breakdowns, found items, and the patterns and points.
- *Policies:* code nodes follow the system's chosen grouping. Lines roll up to the boxes directly
  inside the scope, unless the agent names boxes to open. Lines roll up by the same patterns as
  the map. A read never changes the folder.

**Change the system (4)**
- *Relationships:* a command **changes** a system item, **adds** or **removes** a link, **sets** a
  code location or code path, **reads** a build unit's code through its language adapter.
- *Policies:* every rule the desktop applies applies here too (IDs, names, allowed links, loop
  blocking, code paths inside the code location). A change that breaks a rule saves nothing.
- *Events:* when a change command succeeds, it's in the folder.

**Share the folder (5)**
- *Relationships:* an app **holds** the system's edit lock; an agent **starts** and **ends** a
  session; the desktop **takes over** a session; the other apps **read** the system while the lock
  is held; both apps **use** the same code location on a machine.
- *Policies:* only the app holding the edit lock can change the system. The desktop holds it only
  while it has unsaved work. While another app holds it, the command-line app refuses changes at
  once, naming the holder, and the desktop is read-only, with a banner naming the holder and the
  time. The command-line app can't take the lock from the desktop; the desktop can take over an
  agent's session, after asking.
- *Events:* when the desktop makes its first unsaved change, it takes the lock; when it saves or
  discards, it lets go. When an agent starts a session, it takes the lock; when it ends it, after
  10 minutes with no command, or when the desktop takes over, the lock is let go. When the folder
  changes and the desktop has no unsaved work, it reloads.

## Domain changes

**Adds: Edit Lock**, from breakdown 5.1–5.3, in the `Storage` area: "Which app may change a
system right now: one app at a time holds it, and while one does, every other app can only read the
system." Created with:
`/mich-docs-init-domain-concept "Edit Lock" Storage`

The other changes below are **redefines**: the concept means the same thing, but its rules change.
System Folder also gains the relationship **holds one** Edit Lock (added to its Related list and to
`ontology.ttl` by the Edit Lock doc).

**System Folder** (`storage/system-folder.md`), from breakdown 4.4 and 5:
- **Concept doc, opening paragraph:** add: "Both the desktop app and the command-line app work on
  it, and can do so at the same time."
- **Concept doc, Rules:** replace "Work reaches the folder only when the user chooses File → Save,
  and a save writes all unsaved work at once. If a save fails, the user is told why and the unsaved
  work stays in the app." with:
  - In the desktop app, work reaches the folder only when the user chooses File → Save, and a save
    writes all unsaved work at once. In the command-line app, each change reaches the folder as
    soon as the command runs. Either way, a save that fails leaves the folder as it was and says
    why.
  - One app at a time holds the system's edit lock, and only that app can change the system.
    The desktop app holds it from its first unsaved change until it saves or discards. The
    command-line app holds it for a session an agent starts and ends, or, outside a session, while
    one change command runs. A session lapses after 10 minutes with no command.
  - While another app holds the lock, the command-line app refuses changes at once, naming which
    app holds it and since when, and the desktop app is read-only, with a banner saying the same.
    The desktop can take over an agent's session, after asking; the command-line app can't take
    the lock from the desktop.
  - When the folder changes and the desktop has no unsaved work, the desktop reloads the system,
    keeping the user's place.
  - In the command-line app, a system can be created straight into a folder that's empty or
    doesn't exist yet.
  - "Nothing specific to one machine is saved in the folder" gets an exception, from the design
    (decision D3): the folder may hold a lock file the apps use to take turns editing; it's
    ignored when checking a folder is empty, and should be kept out of version control.
- **Related docs:** System Folder's Related list gains "**holds one** [Edit Lock](edit-lock.md) — which
  app may change the system right now".
- **`README.md`:** the entry becomes "the folder that holds one system's details, actual state and
  plans, worked on by the desktop and command-line apps, one at a time, and that people share to give someone the
  system."
- **`ontology.ttl`:** no change.

**Code Location** (`storage/code-location.md`), from breakdown 5.5:
- **Concept doc, Rules:** to "A code location kept on this machine only is a full path, is never
  saved in the system folder, and is remembered right away" add "for both apps on this machine".
  To "that pick is remembered on this machine" add "for both apps". Add: "In the command-line app,
  setting the shared code location saves it straight away."
- **Related docs, `README.md`, `ontology.ttl`:** no change.

**System** (`map/system.md`), from breakdown 2.2 and 4.4:
- **Concept doc, opening paragraph:** after "Any developer on the team creates one in the desktop
  app with File → New system", add "or with the command-line app's create command, which saves it
  into its folder straight away".
- **Concept doc, Rules:** "A new system is unsaved work until its first save" gets "in the desktop
  app". "Only one system can be open in the app at a time" becomes "Only one system can be open in
  the desktop app at a time; each command-line command works on one system".
- **Related docs, `README.md`, `ontology.ttl`:** no change.

**Component** (`map/component.md`), **Build Unit** (`map/build-unit.md`), **External System**
(`map/external-system.md`), **Integration** (`integration/integration.md`), **Actual State**
(`map/actual-state.md`) and **External Package** (`map/external-package.md`), from breakdown 4.4:
- **Concept doc, Rules:** each rule saying a change (or generating) "is unsaved work until the next
  File → Save" gets "in the desktop app; the command-line app saves it straight away"
- **Related docs, `README.md`, `ontology.ttl`:** no change.

**Product notes** (not a domain doc): discovery Q44 becomes "A desktop app and a command-line app,
made for AI agents, are the front ends."

## Non-functional requirements

- **Readable by an agent:** every answer, failures included, has a fixed, documented JSON shape,
  so an agent can act on it without guessing; the shape doesn't change between runs.
- **Same rules everywhere:** a change made from the command line follows exactly the rules the
  desktop app follows, and leaves the folder in a state the desktop can open.
- **No lost work:** only one app can change the system at a time, so neither app's save can wipe
  out the other's changes. A save is never left half written.
- **No surprises in the desktop:** going read-only, and back, keeps the user's place on the map
  (the level shown and the boxes' positions).

## Open questions

- **OQ1** (breakdown 3, 4): What may the agent do: only look, or also change the system?
  - **Answer:** Look and change. It can read everything the map shows, and make the same changes
    the desktop app can: edit items and links, set code paths and the code location, read code.
- **OQ2** (breakdown 4.4): How do the command-line app's changes reach the folder?
  - **Answer:** Each change command saves straight away. There's no unsaved work on the command
    line.
- ~~**OQ3**~~ **Replaced** by the edit lock (feedback after design); kept for the record.  (breakdown 5.1, 5.2): While the desktop has a system open and the command-line app
  changes its folder, what should the desktop do?
  - **Answer:** Notice on its own and merge the change into its unsaved work, asking only where
    both apps changed the same item (see OQ9).
- **OQ4** (breakdown 2.2): Can the agent create a new system and its folder?
  - **Answer:** Yes, in an empty or new folder, under the same rules as the desktop's first save.
- **OQ5** (breakdown 2): How does the agent say which folder a command works on?
  - **Answer:** Each command can name the folder; without one, it uses the folder the command is
    run in.
- **OQ6** (breakdown 1.2): What form should the answers come in?
  - **Answer:** JSON by default; an option prints readable text for a person at the terminal.
- **OQ7** (breakdown 3.2): How deep should a scope's lines go?
  - **Answer:** Like a freshly opened map level: rolled up to the boxes directly inside the scope.
    The agent can name boxes to open, as expanding them on the map does.
- **OQ8** (breakdown 5.5): Should the command-line app use the code location this machine's desktop
  app remembers?
  - **Answer:** Yes. Both apps on one machine share it and the pick between shared and this
    machine's own; setting it in either changes it for both.
- ~~**OQ9**~~ **Replaced** by the edit lock (feedback after design); kept for the record.  (breakdown 5.2.1, 5.2.3; raised by OQ3's answer): For the merge, what counts as the same
  item, and what happens when both apps changed it?
  - **Answer:** An item is the system's details, one component, one build unit, one external system
    or one link. Different items merge silently. When both apps changed the same one, the desktop
    asks per item: keep mine, or take the folder's.
- ~~**OQ10**~~ **Replaced** by the edit lock (feedback after design); kept for the record.  (breakdown 5.2.4; raised by OQ3's answer): When both apps read the same build unit's
  code, which read is kept?
  - **Answer:** The newest, with no question.
- ~~**OQ11**~~ **Replaced** by the edit lock (feedback after design); kept for the record.  (breakdown 5.2.3; raised while designing): Sometimes the merged system would break a
  rule. Examples:
  - the command line removed a component while the desktop edited a build unit inside it, and the
    user picks "keep mine" for the build unit;
  - both apps added a component with the same name but different IDs.

  What should the desktop do then?
  - **Answer:** Show the broken rule and the items involved, and let the user pick again for just
    those items. If no choice works, take the folder's version for them.
- ~~**OQ12**~~ **Replaced** by the edit lock (feedback after design); kept for the record.  (breakdown 5.2.2; raised while designing): When the desktop merges changes that only
  the command line made, with no question to ask, should it tell the user (for example, a short
  note saying what changed), or merge silently?
  - **Answer:** Tell them with a note that opens to list every item that changed. Double-clicking
    an item goes to it, as picking a Find result does.

- **OQ13** (breakdown 5.1, 5.2; raised by the edit lock): When does each app hold the edit lock?
  - The desktop: from its first unsaved change until it saves or discards? Or the whole time a
    system is open in it?
  - The command-line app: only while one change command runs? Or for a working session the agent
    starts and ends (so the desktop stays read-only while the agent works)?
  - **Answer:** The desktop holds it from its first unsaved change until it saves or discards. The
    command-line app holds it for a session the agent starts and ends; a change command outside a
    session holds it only while it runs.
- **OQ14** (breakdown 5.3.1): When the command-line app's change is refused because another app
  holds the lock, should it fail straight away, or wait a while for the lock first?
  - **Answer:** Fail straight away with a "locked" error naming which app holds the lock and since
    when.
- **OQ15** (breakdown 5.3.2): What should the desktop's read-only banner say? Just that the system
  is locked for editing, or also which app holds the lock (and since when)?
  - **Answer:** Which app holds the lock and since when.
- **OQ16** (breakdown 5.4): When the lock is let go and the folder changed meanwhile, should the
  desktop reload the system on its own (keeping the user's place), or wait for the user to ask?
  - **Answer:** Reload on its own, keeping the user's place.
- **OQ17** (breakdown 5.2.1; raised by OQ13's answer): An agent's session lock can be left behind
  (the agent crashed or never unlocked). How does it get cleared?
  - **Answer:** It lapses after 10 minutes with no command from that session, and the desktop's
    banner has a Take Over button that asks first, then ends the session.

## Completion checks

- [x] C1 every breakdown question has an answer, or an open question that asks for it.
- [x] C2 every domain concept in the breakdown is in the **Domain model**.
- [x] C3 every concept the request adds, renames, redefines or retires is in **Domain changes**,
  and nothing else is.
- [x] C4 every open question has an answer.
- [x] C5 nothing in the outcome cites or refers to code or parts of the codebase. Everything is in
  domain language.

**Fixed while checking:**
- C2/C3: "edit lock" is now something users see and act on (the banner, Take Over), so it was
  added to the domain model as a new concept and to Domain changes as an add.
- C1: replacing the merge with the edit lock raised OQ13–OQ17, now answered. Breakdown 5 was
  rewritten around them; 5.3.1 (the command line can't take the lock from the desktop) and 5.4
  (the desktop reloads whenever it has no unsaved work, which covers changes made during an
  agent's session) follow from the answers.
- C1: `/mich-architect` raised OQ11 and OQ12, now answered; breakdown 5.2.5 (a merge that breaks a
  rule) and 5.2.6 (the note listing what changed) were added. A removed item in the note's list
  can't be gone to, since it no longer exists.
- C1: OQ3's merge answer raised two new questions, OQ9 and OQ10, which were asked and answered.
  Breakdown 4.4.1–4.4.2 (a broken rule, a failed save) and 5.2.5 (keeping the user's place) were
  added and answered.
- C3: the "unsaved work until File → Save" rules in System, Component, Build Unit, External System,
  Integration, Actual State and External Package were added to Domain changes, because OQ2 makes
  them true only in the desktop app.
- C2: "unsaved work", "AI agent" and the two apps are listed in the domain model as non-concepts,
  so it's clear they were considered.
