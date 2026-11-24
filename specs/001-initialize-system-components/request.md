# Request: Initialize a system and its components

**Source:** reported directly

> As an architect, I want to initialize the system and some components for my repository so that I
> can later create plans.

**Absolute terms:** none found. ("the system" and "some components" don't claim an extreme.)

**Scope:** the system, its system folder, its code location, and its components. Adding build units
is a separate request (OQ1).

**Marks:** A = already in the product. B = in the product, needs to change. C = not in the product
yet. The product has no working features yet, so every answer is C.

## Breakdown

1. **How will the architect start a new system for their repository?**
   The architect creates a new system in the desktop app, which makes the system folder itself;
   the architect doesn't make it by hand. Each system gets its own system folder (Q13, Q20). — **C**
   1. **How will the architect find where to start a new system?**
      The app opens with no system open. The architect chooses **File → New system**, enters the
      system's ID, name and description, and the new system opens. Nothing is written yet; the whole
      new system is unsaved work (OQ7). — **C**
   2. **How will the architect choose where the system folder goes?**
      At the system's first **File → Save**, the app asks where the folder goes, like "Save as"
      (OQ7). They pick any folder on their machine, including one inside the repository, as long
      as it's empty or new (OQ2). — **C**
      1. **How will the architect find out a folder can't be used?**
         If the chosen folder already holds files or a system, it's refused and the architect is
         told why, so they can pick another. — **C**
      2. **When does the system folder appear on disk?**
         At the first save, once the architect has picked a usable folder (OQ7). — **C**
      3. **What happens if the architect backs out of picking a folder?**
         Nothing is saved and the unsaved work stays in the app, the same as a failed save
         (OQ11). — **C**
   3. **How will the system get its ID, name and description?**
      The architect enters them in File → New system. The ID and name are required; the
      description is optional (OQ3, OQ12). — **C**
      1. **How will the architect change the ID, name or description later?**
         They edit them on the system. The user controls everything about a system (U1), and the
         ID can be changed (OQ13). — **C**
      2. **How will the architect find out an ID isn't allowed?**
         An ID may only use lowercase letters, digits and hyphens, starting with a letter, like
         `orders-api` (OQ14). Anything else is refused, and the architect is told why. — **C**
   4. **How will the system's details be kept?**
      They're saved in the system folder, in its root index file, which describes the system and is
      what's read when the folder is opened (Q13). They're written when the architect saves (see
      6). — **C**

2. **How will the system know where the repository's code is?**
   The architect sets the system's code location: the one place on their machine where the
   repository is (Q7, Q24). — **C**
   1. **How will the architect point to the code?**
      They pick the repository's folder on their machine. — **C**
   2. **How will the code location be remembered?**
      As a setting on that machine only. Nothing machine-specific goes in the system folder, so each
      person sets their own (Q24). — **C**
   3. **Must the code location be set when the system is created?**
      No. It's optional at creation (OQ4), which matches opening a folder without code for viewing
      (Q22). — **C**
   4. **How will the architect set or change the code location later?**
      They set it on the open system at any time. It's saved on that machine only (Q24). — **C**
   5. **Does a code location change wait for File → Save, like other changes?**
      It depends where the architect keeps it (see 2.6). The machine's own code location is
      remembered right away and never counts as unsaved work (OQ10). A shared code location is
      part of the system, so it's unsaved work until File → Save. — **C**
      1. **How will the code location be remembered for a system that hasn't been saved yet?**
         It stays with the open system until the first save gives the system a folder, and is
         remembered on the machine from then on. If the new system is discarded, so is its code
         location. (Follows from OQ7 and OQ10: the machine can only remember it for a system that
         exists on disk.) — **C**
   6. **Where can the architect keep the code location?**
      They choose each time they set it (design-time feedback):
      - **On this machine only**: the full path, remembered on this machine (as in 2.2).
      - **Shared with the system**: a path relative to the system folder, kept in the system folder
        so everyone who opens it gets it. It holds no machine-specific detail, so it fits Q24 as
        long as the repository sits in the same place relative to the system folder.
      Both are optional. — **C**
      1. **Which one is used when a system has both?**
         The one the architect picks. The pick is remembered on this machine. Setting one makes it
         the picked one, and the architect can switch when both exist. With nothing picked,
         whichever exists is used. — **C**

3. **How will the architect add components to the system?**
   By hand, on the System level of the map. Nothing at this level comes from the code (U1). — **C**
   1. **How will a component get its ID, name and description?**
      The architect enters them when adding it. The ID and name are required, and each must be
      unique within the system. The ID follows the same format as a system's (OQ14) and can be
      changed later (OQ13). The description is optional (OQ5, OQ12). — **C**
      1. **How will the architect find out an ID or name is already taken, or an ID isn't
         allowed?**
         Adding or editing a component so that its ID or name matches another component in the
         system, or with an ID that isn't allowed, is refused, and the architect is told why.
         — **C**
   2. **How will the architect see the components they've added?**
      As boxes on the System level of the map (J2, G3). — **C**
   3. **How will the architect fix a mistake in a component?**
      They can rename it, change its description, or remove it, since the user controls everything
      about a component (U1). — **C**
      1. **How will the architect avoid removing a component by mistake?**
         Removing asks first, naming the component and warning that anything it owns is removed
         with it. Cancel keeps it (OQ15). — **C**
   4. **How will the components be kept?**
      As part of the system's actual state in the system folder (Q18), written when the architect
      saves (see 6). Components added during setup describe the system as it is now, so they're
      actual state, not part of a plan. — **C**

4. **How will build units get into the components?**
   Not in this request. It's a separate request (OQ1). Until then, components are empty boxes.

5. **How will the architect come back to the system later to create plans?**
   They open the system folder in the desktop app from the File menu (Q13). The app doesn't reopen
   the last system on its own; it always starts with no system open. — **C**
   1. **How will VizArchitect recognize the folder as a system?**
      It reads the folder's root index file (Q13). — **C**
   2. **How will the system be opened on another machine?**
      The folder is shared however the team likes, for example committed to the repository (Q13).
      The person opening it sets their own code location, which is optional (Q22, Q24, OQ4). — **C**
   3. **Can a plan be created on a system that only has components so far?**
      Yes. A plan can add, change or remove anything on the map (Q41), so a system with just
      components is enough to start one. Creating plans is a later request. — **C**
   4. **What does the "last refreshed" time show before the code has ever been read?**
      It shows "never refreshed" until the first refresh, so it's still always visible (G8,
      OQ6). — **C**

6. **How will the architect's work get into the system folder?**
   Only when they choose **File → Save**, which is there whenever a system is open. Until then,
   everything changed since the last save is kept in the app and not written to the folder. Saving
   writes all of it at once. — **C**
   1. **How will the architect know there's work not saved yet?**
      A mark (such as `*`) shows in the window title while there's unsaved work. File → Save is
      greyed out when there's nothing to save (OQ8). A new system that has never been saved always
      has unsaved work. — **C**
   2. **What happens to work not saved yet when the architect closes the app, opens another
      system, or starts a new one?**
      The architect is asked to **save**, **discard** the work, or **cancel** and stay where they
      are (OQ9). With no unsaved work, the app just goes ahead. — **C**
      1. **What if they choose save, but the save doesn't finish** (it fails, or they back out of
         picking a folder for a new system)?
         They stay where they are with their unsaved work, as with any failed save (OQ11). — **C**
   3. **What happens if saving fails** (for example, the folder was moved or can't be written)?
      The architect is told what went wrong, and the unsaved work stays in the app so they can fix
      the problem and save again (OQ11). — **C**

## Domain model

The domain docs directory has no concepts documented yet, so every concept here is **new**.

| Concept | Status | Meaning in this request |
|---|---|---|
| System | new | A user-defined system, the top level of the map. Has a required ID and name, and an optional description. The thing being set up. |
| System Folder | new | The folder that holds one system: its details, its actual state and its plans. It points to the code but doesn't contain it. |
| Code Location | new | The one place where the system's code (the request's "repository") lives. Optional. Kept on one machine as a full path, or shared with the system as a path relative to its folder, or both, with the architect picking which is used. |
| Component | new | A deployable part of a system, the level below System. Created by hand, with an ID and a name each unique in the system, and an optional description. |
| Actual State | new | What the system looks like now, as opposed to a plan. |
| Plan | new (mentioned only) | A set of planned changes, kept as a difference from the actual state. The goal of the request, built by a later request. Will have a required ID like System and Component (OQ12). |
| Unsaved Changes | new (working state only) | Everything changed in the open system since it was last saved. Exists only while the app is open; never stored. |

**Watch out:** the request's "architect" is not a separate kind of user. Any developer sets up and
plans (Q43), and the product has no user accounts or authors (G4). "Repository" is the user's word
for the code the Code Location points to.

### Behavior

**Start a new system (1)**
- Relationships: the architect creates a System; a System is kept in exactly one System Folder.
- Policies: each System has its own System Folder (Q20). The System Folder can go anywhere,
  including inside the repository, **only if** it's empty or new. A System needs an ID and a name;
  its description is optional. An ID uses **only** lowercase letters, digits and hyphens, starting
  with a letter.
- Events: when the System is created (File → New system), it exists only in the app as Unsaved
  Changes. At its first save, the architect picks the folder, and the System Folder and root index
  file come into being. Later edits to its name or description reach the root index file at the
  next save.

**Set the code location (2)**
- Relationships: a System has at most one Code Location per machine; the Code Location points to
  the repository.
- Policies: a System uses only one Code Location at a time in v1 (Q7). A machine's own Code
  Location is never saved in the System Folder (Q24); a shared one is, **only as** a path relative
  to the folder. Both are optional. **If** both exist, the one the architect picked is used.
- Events: a machine's own Code Location is remembered on that machine right away, not at the next
  save; a shared one reaches the System Folder at the next save. For a
  System never saved yet, it's remembered once the first save gives the System a folder. When
  someone opens the System on another machine, it stays unset until they set it.

**Add, rename and remove components (3)**
- Relationships: a System has many Components; Components belong to the System's Actual State.
- Policies: Components are only made by hand, never from the code (U1). A Component's ID and
  name are required, and each is **only** allowed if no other Component in the System has it. Its
  ID follows the same format as a System's, and can be changed. Components added
  outside a plan are Actual State, not planned.
- Events: when a Component is added, renamed, re-described or removed, the change joins the
  Unsaved Changes, and reaches the System Folder's Actual State at the next save.

**Open the system later (5)**
- Relationships: opening a System Folder loads its System and Actual State; Plans are later made
  against that Actual State.
- Policies: viewing doesn't need the Code Location (Q22). A Plan can start from a System that has
  only Components (Q41).
- Events: until the code is first read, the last refresh time shows "never refreshed". Once the
  System and its Components exist, the architect can create Plans (later request).

**Save the system (6)**
- Relationships: Unsaved Changes belong to the open System; saving writes them to its System
  Folder.
- Policies: nothing is written to the System Folder **until** the architect chooses File → Save.
  File → Save is there **only when** a System is open, and is greyed out **if** there are no
  Unsaved Changes. A System never saved yet always has Unsaved Changes. Saving writes all Unsaved
  Changes at once. Code Location changes are never Unsaved Changes.
- Events: at a System's first save, the architect picks an empty or new folder. When a save
  succeeds, the System Folder matches the open System and no Unsaved Changes are left. When it
  fails or the architect backs out, the architect is told why (for a failure) and the Unsaved
  Changes stay. While there are Unsaved Changes, the window title is marked. When the architect
  closes the app, opens another System, or starts a new one with Unsaved Changes, they're asked
  to save, discard or cancel; a save that doesn't finish counts as cancel.

## Domain changes

All of these are **adds**. Plan is not listed: this request mentions it but doesn't bring it into
the product; the request that adds planning should add it. Unsaved Changes is not listed: it's a
working state of the app, not something the business keeps or talks about as a record.

| Concept | Area | Definition | From | Doc |
|---|---|---|---|---|
| System | `Map` | A user-defined system with its own ID: the top level of the map, made up of components, that a team sets up by hand to plan changes against. | 1 | `/mich-docs-init-domain-concept "System" Map` |
| Component | `Map` | A deployable part of a system, created by hand with an ID and name unique in its system, shown as a box on the System level of the map. | 3 | `/mich-docs-init-domain-concept "Component" Map` |
| Actual State | `Map` | What a system looks like now, as opposed to what a plan proposes. | 3.4 | `/mich-docs-init-domain-concept "Actual State" Map` |
| System Folder | `Storage` | The folder that holds one system's details, actual state and plans, and that people share to give someone the system. | 1 | `/mich-docs-init-domain-concept "System Folder" Storage` |
| Code Location | `Storage` | Where a system's code lives: kept on one machine as a full path, or shared with the system as a path relative to its folder, with the person picking which is used. | 2 | `/mich-docs-init-domain-concept "Code Location" Storage` |

## Non-functional requirements

None are stated in the request. These follow from product decisions already in this session's
context:

- **Shareable folder:** a system folder must work on any team member's machine. Nothing specific to
  one machine may be saved in it (Q24). A shared code location is allowed only as a path relative
  to the folder.
- **No setup sharing features needed:** getting the folder to others is up to the team (git, file
  share, zip). The product only needs to create and open a folder (Q13).
- **Fast to open:** opening a system folder must not read the code, so it stays fast (Q21).
- **Readable files, but speed wins:** the folder's files should be readable by people, unless that
  would noticeably slow the product down (Q19).
- **Runs everywhere:** setup works the same on Windows, macOS and Linux (D3.3).

## Open questions

- **OQ1** (breakdown 4): Is adding build units (by hand or with "add from entry point") part of this
  request, or a separate one?
  **Answer:** A separate request. This one covers only the system, its folder, its code location,
  and its components.
- **OQ2** (breakdown 1.2): Where may the system folder go? Must it be an empty or new folder? What
  happens if the chosen folder already holds a system? Can it sit inside the repository itself?
  **Answer:** Anywhere on the machine, including inside the repository, but only an empty or new
  folder. A folder that already holds files or a system is refused.
- **OQ3** (breakdown 1.3): What does a system have besides its name? Which details are required?
  **Answer:** A required name and an optional description.
- **OQ4** (breakdown 2.3): Must the code location be set when the system is created, or can the
  architect set it later?
  **Answer:** Optional. It can be left empty at creation and set any time.
- **OQ5** (breakdown 3.1): What does a component have besides its name? Must component names be
  unique within a system?
  **Answer:** A required name that's unique within the system, plus an optional description.
- **OQ6** (breakdown 5.4): What does the always-visible "last refreshed" time show for a system
  whose code has never been read?
  **Answer:** "Never refreshed", until the first refresh.

These came from feedback given at design time (File → New system, File → Save, and keeping
changes in the app until they're saved):

- **OQ7** (breakdown 1.2.2): When does the system folder appear on disk: as soon as the architect
  finishes File → New system, or only at the first File → Save? And is the "empty or new folder"
  check done at New system, at the first save, or both?
  **Answer:** File → New system asks only for the name and description. The first File → Save asks
  where the folder goes, like "Save as", and checks then that it's empty or new.
- **OQ8** (breakdown 6.1): How does the architect see that there's work not saved yet (for
  example, a mark in the window title)? Is File → Save still clickable when there's nothing to
  save?
  **Answer:** A mark in the window title while there's unsaved work. File → Save is greyed out
  when there's nothing to save.
- **OQ9** (breakdown 6.2): When the architect closes the app, opens another system, or starts a
  new one with work not saved yet, are they asked to save, discard, or cancel? Or is the work
  dropped without asking?
  **Answer:** Ask: save, discard, or cancel.
- **OQ10** (breakdown 2.5): Is a code location change kept until File → Save like everything else,
  or remembered on the machine right away? It never goes in the system folder either way (Q24).
  **Answer:** Remembered right away. It never counts as unsaved work.
- **OQ11** (breakdown 6.3): If saving fails, what does the architect see, and is the work not saved
  yet kept so they can try again?
  **Answer:** The architect is told what went wrong, and the unsaved work is kept so they can fix
  the problem and save again.

These came from feedback given after design (an ID next to the name):

- **OQ12** (breakdown 1.3, 3.1): Which levels get a required ID, and what kind of ID is it?
  **Answer:** System, Component and Plan. The architect types it next to the name, it's required,
  and it's unique (a system's on its own, a component's within its system). Levels below Component
  may not need one.
- **OQ13** (breakdown 1.3.1, 3.1): Can an ID be changed after the item is created?
  **Answer:** Yes, like the name.
- **OQ14** (breakdown 1.3.2, 3.1.1): Which characters may an ID use?
  **Answer:** Lowercase letters, digits and hyphens, starting with a letter (e.g. `orders-api`).

This came from reviewing the built feature's open questions:

- **OQ15** (breakdown 3.3.1): Should removing a component ask first? It can already be undone by
  discarding unsaved work.
  **Answer:** Yes. Ask to confirm, and explain that anything owned by the component is removed too.

## Completion checks

- [x] C1 every breakdown question has an answer, or an open question that asks for it.
- [x] C2 every domain concept in the breakdown is in the **Domain model**.
- [x] C3 every concept the request adds, renames, redefines or retires is in **Domain changes**,
  and nothing else is.
- [x] C4 every open question has an answer.
- [x] C5 nothing in the outcome cites or refers to code or parts of the codebase. Everything is in
  domain language.

**Fixed while checking (remove confirmation, 2026-11-24):** Added 3.3.1 and OQ15. No new open
questions came up.

**Fixed while checking (ID feedback, 2026-11-24):** Added a required ID to System and Component
(1.1, 1.3, 1.3.1, 1.3.2, 3.1, 3.1.1), their domain model entries, policies and definitions, and
noted it on Plan. OQ12 to OQ14 record the answers. No new open questions came up.

**Fixed while checking (design-time feedback on code location, 2026-11-24):** Given while
answering design decision D4. Added 2.6 and 2.6.1 (two places to keep the code location, and
picking between them), and updated 2.5, the Code Location concept, its behavior, its domain change
definition, and the shareable folder requirement. The user answered every question it raised, so no
new open questions came up.

**Fixed while checking (OQ7 to OQ11 answers):** The answers moved picking the folder to the first
save (1.2) and added three actions, each answered by the rules above: backing out of picking a
folder (1.2.3), remembering the code location of a never-saved system (2.5.1), and a save that
doesn't finish after the save/discard/cancel prompt (6.2.1). Behavior, events and policies now
follow the save model. OQ2 and OQ3 now point to the renumbered breakdown items. No new open
questions came up.

**Fixed while checking (design-time feedback):** Added the File → New system and File → Save
actions (1.1, 6), the "kept until saved" rule, Unsaved Changes to the domain model (C2), and
OQ7 to OQ11 for the questions the feedback raised (C1). The note about freeing memory after a save
is about how the app is built, not what the user sees, so it's left for `/mich-architect`.

**Fixed while checking (earlier):** The answers added new actions, now in the breakdown: refusing an unusable
folder (now 1.2.1), editing the system's details later (now 1.3.1), setting the code location later (2.4),
and refusing a duplicate component name (3.1.1). Each is answered by the rules above, so no new open
questions came up.
