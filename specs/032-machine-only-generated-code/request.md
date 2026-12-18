# Request: Keep generated code on this machine only

**Source:** reported directly

> I want the generated code to be stored on the machine outside the system directory so that it
> doesn't take up so much storage in the Git repositories of the projects.
>
> I'm not sure where the best locations to save this are. We already store some stuff on the machine
> only but that's all mostly configuration stuff, not state.
>
> This needs to keep the 3 supported OS's in mind: Windows, MacOS and Linux (at least Ubuntu).
>
> I want the ability to configure, in the app, for each system, whether or not the code state gets
> stored on the machine only or in the system folder as is done right now (shared with team). So
> we're not removing that, we're adding another option for where to store the generated code
> objects.
>
> This only applies to code-level nodes below build units. Build units and higher still always get
> stored in the system directory.

**Feedback folded in (clarify round 1):**

> I want the configuration to be an additional field in the dialog that pops up when I click
> "Edit -> Edit System...". This will just be a radio selection with the label "Save code artifacts
> to..." with the 2 options "This machine only" and "This system's files (may highly increase Git
> repository size)"

**Terms used below**

- **Code artifacts**: everything the product saves from reading a system's code (the app's word
  for "generated code"). That's the code-level items below each build unit (namespaces, code
  folders, code files, types, members), each member's method flow, the links found between
  code-level items ("calls", "inherits", "implements", "references"), the external packages the
  code uses, the package groups those packages are in, when each build unit was last generated, and
  the system's "last refreshed" time.
- **This system's files**: code artifacts saved in the system folder, as today, so everyone who
  gets the folder gets them. Full label in the app: **This system's files (may highly increase Git
  repository size)**.
- **This machine only**: code artifacts saved in a folder on the user's own computer, outside the
  system folder, so they never reach the repository.
- **Code artifacts storage**: the per-system choice between those two, labeled **Save code
  artifacts to...** in the app. It's one of the system's details, so the whole team shares it.
- **Code artifacts folder**: the folder on one machine that holds one system's code artifacts while
  the system is set to **This machine only**. Each machine keeps its own list of these, matched to
  each system by the path to its system file.

## Clarified terms

| Term in the request | What it means |
| --- | --- |
| "This **only** applies to code-level nodes below build units" | All code artifacts move together: the code-level items, their method flows, the links between code-level items, and the external packages. |
| "Build units and higher still **always** get stored in the system directory" | No exceptions, except **package groups** and the **system's "last refreshed" time**, which move with the code artifacts. Build units added automatically during generation still stay in the system folder. |
| "for **each** system" | Every system has the choice, including a system that hasn't been saved yet. The command-line app follows whatever the system's choice is. |

## Breakdown

1. **How will a user choose where a system's code artifacts are saved?**
   In the desktop app, in the system's details: **This machine only** or **This system's files
   (may highly increase Git repository size)**. It's one of the system's details, so everyone who
   gets the system folder gets the same choice. Every system has it. **C**
   - Answered: [Q1](#q1).
   1. **How will the user get to the choice?**
      In the **Edit → Edit System...** dialog, which already holds the system's ID, name and
      description. It gets one more field: a radio choice labeled **Save code artifacts to...**
      with the two options. The dialog shows the system's current choice. **B**
   2. **What will a system start with?**
      A new system starts with **This machine only**. A system saved before this change keeps
      **This system's files**, so nothing changes for it until someone switches it by hand. **C**
      - Answered: [Q2](#q2), [Q11](#q11).
   3. **How will a system that has never been saved get the choice?**
      It can be picked before the first save. Until then, code artifacts stay with the open system,
      as today. At the first save, they go wherever the choice says. **C**
   4. **How will the choice be saved?**
      Like the system's other details: changing it in Edit System is unsaved work until the next
      File → Save, and it's kept in the system folder. Changing it needs the edit lock. **B**
   5. **How will the command-line app show the choice?**
      Its system details (`system show`) report the choice and, for **This machine only**, this
      machine's code artifacts folder for the system. The command-line app can't change either.
      **B**
      - Answered: [Q3](#q3), [Q21](#q21).

2. **How will a system get its code artifacts folder on this machine?**
   A system set to **This machine only** always has a folder on each machine; the choice is never
   without one. The first time a machine needs one for the system (opening it, generating, saving,
   or showing Edit System), and its list has no entry for the system's file, the app picks a
   default folder and adds it to the list. Both apps do this. **C**
   - Answered: [Q5](#q5), [Q12](#q12), [Q15](#q15), [Q16](#q16).
   1. **How will the default folder be picked?**
      In the place each operating system gives an app for one user's own data, kept like saved
      work and not like a cache the system may clear, on Windows, macOS and Linux (at least
      Ubuntu). It's named after the system's ID, with a number added when that name is already
      taken (`shop`, then `shop-2`). **C**
      - Answered: [Q4](#q4), [Q19](#q19).
   2. **How will the user change the folder?**
      In Edit System, a folder field shown only while **This machine only** is picked. It's filled
      in with this machine's current folder, so the user only ever changes it. The change is unsaved
      work until the next File → Save, and it's kept only on this machine, never in the system
      folder. **C**
      - Answered: [Q13](#q13), [Q14](#q14).
   3. **How will a folder that already holds data be handled?**
      The user is warned and asked to confirm. If they confirm, that data is read as this system's
      code artifacts from then on; this is how a user moves the data by hand and then points the app
      at it. The next save writes over it with what's open. If they back out, the folder isn't
      changed. **C**
      - Answered: [Q5](#q5), [Q20](#q20).
   4. **How will the data in the old folder be handled when the folder changes?**
      When the change is saved, the user is asked whether to **move** the code artifacts to the new
      folder, **delete** them, or **leave** them where they are. **C**
      - Answered: [Q5](#q5).
   5. **How will a renamed system file be handled?**
      When this machine renames the system file (by changing the system's ID), this machine's list
      entry follows the new path. Other machines re-point their folder in Edit System. **C**
      - Answered: [Q17](#q17).
   6. **How will a system folder that's been moved on disk be handled?**
      Its system file has a new path, so this machine's list has no entry for it. The app picks a
      new default folder, and the system shows nothing generated. The user can point Edit System at
      the old folder, confirming the warning, to get the old code artifacts back. **C**

3. **How will code artifacts be saved when the system is set to This machine only?**
   Generating and refreshing work as today, in both apps. When the work is saved (File → Save in the
   desktop app, straight away in the command-line app), the code artifacts go to this machine's code
   artifacts folder for the system, and not to the system folder. Build units, components, the
   system's details and choice, external systems, links between build units and systems, and plans
   still go to the system folder. **B**
   1. **How will a failed save be handled?**
      As today: a save that fails leaves both the system folder and the code artifacts folder as
      they were, and says why. **B**
   2. **How will the desktop and command-line apps on the same machine share it?**
      Both use the same list and the same folder for the same system. The edit lock still decides
      which app may change the system, including its code artifacts. When one app saves and the
      other has no unsaved work, the other reloads, as it does today when the system folder
      changes. **B**

4. **How will code artifacts be read when a system is opened?**
   Build units and everything above them come from the system folder. Code artifacts come from this
   machine's code artifacts folder for **This machine only**, or from the system folder for **This
   system's files**. Opening still doesn't read the code, so it stays fast. **B**
   1. **How will a teammate, or a new machine, see a system whose code artifacts aren't on their
      machine yet?**
      Its build units show as never generated, their levels are empty, and the system shows "Never
      refreshed". A hint says the code artifacts are kept on each machine and offers to refresh all
      code. **C**
      - Answered: [Q6](#q6).
   2. **How will plans that change code-level items behave on a machine with nothing generated?**
      Plans stay in the system folder. Their changes to code-level items, external packages and
      package groups are flagged as no longer lining up, as any mismatch is today. The hint tells
      the user to refresh. **A**
      - Answered: [Q7](#q7).
   3. **How will the system's "last refreshed" time be shown?**
      It's saved with the code artifacts. For **This machine only**, each machine has its own time,
      so it's never wrong for other people; a machine that hasn't read the code shows "Never
      refreshed". For **This system's files**, the time is shared, as today. Both apps show the same
      time on one machine. **B**
      - Answered: [Q8](#q8).

5. **How will a user switch a system from one choice to the other?**
   In Edit System, the same way they first pick it. When the change is saved, the user is asked
   whether to **move** the code artifacts already saved to the new place, **delete** them, or
   **leave** them where they are. **C**
   - Answered: [Q9](#q9).
   1. **How will teammates be affected by a switch?**
      Switching to **This machine only** (and moving or deleting) takes the code artifacts out of
      the shared folder, so teammates who get the folder see nothing generated until they refresh.
      Switching to **This system's files** puts this machine's code artifacts into the folder for
      everyone. **C**

6. **How will the user clear code artifacts off this machine?**
   A desktop dialog lists every system this machine keeps code artifacts for: the path to its
   system file, its code artifacts folder, how much space it takes, and whether the system file
   can still be found. The user can delete any of them, which removes the folder's code artifacts
   and the list entry. **C**
   - Answered: [Q10](#q10), [Q18](#q18).
   1. **How will the user reach the dialog?**
      From the desktop app's menus. It works with or without a system open. **C**
   2. **How will deleting the open system's code artifacts be handled?**
      Allowed after asking, and only while this app holds the edit lock. The open system then
      shows nothing generated until it's refreshed. **C**
      - Answered: [Q22](#q22).

## Domain model

### Concepts

| Concept | Status |
| --- | --- |
| System | documented |
| System Folder | documented |
| System File | documented |
| Actual State | documented |
| Build Unit | documented |
| Namespace, Code Folder, Code File, Type, Member | documented |
| Method Flow | documented |
| Integration (links between code-level items) | documented |
| External Package | documented |
| Package Group | documented |
| Plan, Plan Change | documented |
| Edit Lock | documented |
| Code Location | documented (the model for a setting kept "on this machine only", matched to a system by its path) |
| Code Artifacts Storage | **new** |
| Code Artifacts Folder | **new** |

### Behavior

**Choose where code artifacts are saved** (1)
- Relationships: a user sets a system's code artifacts storage in Edit System; a system has
  exactly one, kept in its system file with its other details.
- Policies: the choice is **This machine only** or **This system's files**. Every system has it,
  saved or not. New systems start with **This machine only**; systems saved before this change
  keep **This system's files**. Only the app holding the edit lock may change it, and only the
  desktop app can. Build units and everything above them are always in the system folder, except
  package groups and the "last refreshed" time.
- Events: when the user chooses File → Save, the choice reaches the system folder.

**Get a code artifacts folder** (2)
- Relationships: each machine keeps a list matching a system file's path to a code artifacts
  folder. A system set to **This machine only** has one per machine.
- Policies: if this machine has no entry for the system, a default folder is picked in the
  operating system's per-user data place, named after the system's ID with a number added if taken.
  If the user picks a folder that already holds data, they're warned and must confirm, and that
  data becomes the system's code artifacts. The folder field shows only for **This machine only**.
- Events: when a machine first needs a folder for the system, a default is picked. When a changed
  folder is saved, the user picks move, delete or leave for the old one. When this machine renames
  the system file, the entry follows.

**Save code artifacts** (3)
- Relationships: generating a build unit makes code-level items, method flows, links between
  code-level items and external packages; package groups hold external packages; reading the code
  sets the system's "last refreshed" time. Saving writes all of these to the place the system's
  code artifacts storage names.
- Policies: if the system is set to **This machine only**, none of them are written to the system
  folder. A failed save changes nothing in either place. Only the app holding the edit lock may
  change them.
- Events: when the user chooses File → Save (desktop), or when a command runs (command-line), the
  code artifacts are written. When one app saves and the other has no unsaved work, the other
  reloads.

**Open a system** (4)
- Relationships: the actual state is put together from the system folder and, for **This machine
  only**, this machine's code artifacts folder.
- Policies: if this machine has no code artifacts for a build unit, it shows as never generated;
  if it has never read the system's code, the system shows "Never refreshed" and a hint offers to
  refresh all code. Plan changes that don't line up are flagged as usual.
- Events: when a system is opened, the code is not read.

**Switch the choice** (5)
- Relationships: changes the system's code artifacts storage, and may move code artifacts between
  the system folder and this machine's code artifacts folder.
- Policies: the user picks move, delete or leave for the code artifacts in the old place.
- Events: when the change is saved, the user is asked and the code artifacts move.

**Clear code artifacts off this machine** (6)
- Relationships: the cleanup dialog lists this machine's code artifacts folders, each matched to a
  system file.
- Policies: any entry can be deleted; the open system's only after asking and while holding the
  edit lock.
- Events: when the user deletes an entry, its code artifacts and its list entry are removed.

## Domain changes

### Adds

- **Code Artifacts Storage** (`Storage`) — where a system's code artifacts (the code-level items
  below its build units, their method flows and links, its external packages, its package groups
  and when its code was last refreshed) are saved: **This system's files**, shared in its system
  folder, or **This machine only**, in each machine's code artifacts folder for it. From breakdown 1.
  `/mich-docs-init-domain-concept "Code Artifacts Storage" Storage`
- **Code Artifacts Folder** (`Storage`) — the folder on one machine holding one system's code
  artifacts while the system is set to **This machine only**, matched to the system by the path to
  its system file in that machine's own list, picked by default and changeable in Edit System. From
  breakdown 2.
  `/mich-docs-init-domain-concept "Code Artifacts Folder" Storage`

### Redefines

- **Actual State** — `map/actual-state.md`. From breakdown 3 and 4.
  - **Concept doc**:
    - Description: say the actual state is kept in its system folder, except its code artifacts
      (each build unit's generated contents, the links between them, external packages, package
      groups, when each build unit was last generated and when the system's code was last read),
      which are kept wherever the system's code artifacts storage says: in the system folder, or
      in this machine's code artifacts folder.
    - Rules: add "When the system is set to This machine only, each machine has its own code
      artifacts; a machine that hasn't generated a build unit shows it as never generated." Change
      "The time of the last refresh is always shown" to add "It's this machine's own time when the
      system is set to This machine only."
    - Related: change **is kept in** System Folder to note "except its code artifacts when they're
      kept on this machine only"; add **has its code artifacts saved by** Code Artifacts Storage;
      add **has its code artifacts kept in** Code Artifacts Folder.
  - **Related concept docs**: none beyond the new concepts'.
  - **`README.md`**: no change to its entry.
  - **`ontology.ttl`**: update `:ActualState`'s `rdfs:comment`; relationships to the new classes
    are added by the concept skill.

- **System Folder** — `storage/system-folder.md`. From breakdown 3.
  - **Concept doc**:
    - Description: say it holds the system's code artifacts only when the system is set to This
      system's files.
    - Rules: change the rule on minified files to apply to code artifacts kept in the folder; add
      "When a system is set to This machine only, the folder holds none of its code artifacts: no
      build unit's generated contents, method flows, external packages, package groups, or the
      time the system's code was last read." Add "A system's code artifacts folder on a machine is
      never recorded in the folder."
    - Related: change **holds one** Actual State to note "all but its code artifacts when the
      system is set to This machine only"; add **holds the choice of** Code Artifacts Storage.
  - **Related concept docs**: none.
  - **`README.md`**: change its entry to "…holds one system's system file, details, actual state
    (its code artifacts only when set to This system's files) and the plans saved in it…".
  - **`ontology.ttl`**: update `:SystemFolder`'s `rdfs:comment`.

- **System** — `map/system.md`. From breakdown 1 and 4.3.
  - **Concept doc**:
    - Rules: add "A system has one code artifacts storage choice, This machine only or This
      system's files, set in Edit System. A new system starts with This machine only; a system
      saved before the choice existed has This system's files." Add "When its code was last read is
      saved with its code artifacts, so it's per machine when the system is set to This machine
      only."
    - Related: add **has one** Code Artifacts Storage; add **has one per machine** Code Artifacts
      Folder (while set to This machine only); change **has one** Actual State's note to "its
      components and when its code was last read (on this machine, when set to This machine
      only)".
  - **Related concept docs**: none.
  - **`README.md`**: no change.
  - **`ontology.ttl`**: relationships to the new classes are added by the concept skill.

- **System File** — `storage/system-file.md`. From breakdown 1.4 and 4.3.
  - **Concept doc**:
    - Description: add the system's code artifacts storage choice to what it describes.
    - Rules: add "It holds when the system's code was last read only when the system is set to
      This system's files." Add "Its path is what each machine matches the system's code artifacts
      folder by; when this machine renames it, this machine's entry follows."
    - Related: change **describes** System's note to include the code artifacts storage choice; add
      **is matched to** Code Artifacts Folder — on each machine, by its path.
  - **Related concept docs**: none.
  - **`README.md`**: no change.
  - **`ontology.ttl`**: no change to its comment (it doesn't name the last refreshed time);
    relationships to the new classes are added by the concept skill.

- **External Package** — `map/external-package.md`. From the "only" clarification.
  - **Concept doc**:
    - Rules: add "It's a code artifact: saved in the system folder or in this machine's code
      artifacts folder, as the system's code artifacts storage says."
    - Related: add **is saved by** Code Artifacts Storage.
  - **Related concept docs**: none.
  - **`README.md`**: no change.
  - **`ontology.ttl`**: update `:ExternalPackage`'s `rdfs:comment`.

- **Package Group** — `map/package-group.md`. From the "always" clarification.
  - **Concept doc**:
    - Description: say that though it's made by hand, it's saved with the system's code artifacts,
      because the packages it groups are.
    - Rules: add "It's saved with the system's code artifacts: in the system folder, or in this
      machine's code artifacts folder. When the system is set to This machine only, other machines
      don't get it."
    - Related: add **is saved by** Code Artifacts Storage.
  - **Related concept docs**: none.
  - **`README.md`**: no change.
  - **`ontology.ttl`**: update `:PackageGroup`'s `rdfs:comment`.

## Non-functional requirements

- **Supported operating systems** (explicit): works on Windows, macOS and Linux (at least Ubuntu),
  with the default code artifacts folder in each operating system's usual place for one user's app
  data.
- **Kept like saved work** (from Q4): code artifacts on the machine are never put somewhere the
  operating system or cleanup tools may clear on their own; only the user or the app removes them.
- **Repository size** (explicit): when a system is set to This machine only, none of its code
  artifacts land in the system folder, so they never grow the repository.
- **No surprise for existing systems** (from Q11): a system saved before this change keeps working
  exactly as today until someone switches it.
- **Opening stays fast** (project rule): opening a system still doesn't read the code, wherever its
  code artifacts are kept.
- **Saves never half-finish** (project rule): a save that fails leaves both the system folder and
  the code artifacts folder as they were.

## Open questions

<a id="q1"></a>
**Q1.** (Breakdown 1, 1.4) Is the choice part of the system, so the whole team shares one choice
and changing it is unsaved work until File → Save? Or is it kept on each machine?

> **Answer:** It's part of the system: an extra field in the **Edit → Edit System...** dialog, a
> radio choice labeled **Save code artifacts to...** with the options **This machine only** and
> **This system's files (may highly increase Git repository size)**.

<a id="q2"></a>
**Q2.** (Breakdown 1.2) Which choice does a new system start with, and what do existing systems
use until someone changes them?

> **Answer:** Both "This machine only". *Revised by [Q11](#q11): existing systems stay on "This
> system's files".*

<a id="q3"></a>
**Q3.** (Breakdown 1.5) Should the command-line app also be able to see and change the choice?

> **Answer:** See only.

<a id="q4"></a>
**Q4.** (Breakdown 2.1) Are code artifacts on the machine throwaway (a cache the OS may clear) or
saved work?

> **Answer:** Saved work.

<a id="q5"></a>
**Q5.** (Breakdown 2) How is a system's machine-stored code matched to the system?

> **Answer:** Store a map on the machine for the system (by the path to the system .vas file)
> pointing to the generated code's save location. Let the user set the location in the same "Edit
> System" form. If they set it to a location that already has data, warn the user and prompt for
> them to confirm. This way, they can move the data manually and update it in the app later. If they
> change the location from one spot to another, ask them if they'd like to delete the old data, move
> the data (like move the files) or leave the old data alone.

<a id="q6"></a>
**Q6.** (Breakdown 4.1) When this machine has no code artifacts yet, should the app say why and
suggest refreshing?

> **Answer:** Show a hint.

<a id="q7"></a>
**Q7.** (Breakdown 4.2) Should a plan's code-level changes be flagged on a machine that hasn't
generated the code yet?

> **Answer:** Flag as usual.

<a id="q8"></a>
**Q8.** (Breakdown 4.3) Should the system's "last refreshed" time be kept with the code artifacts?

> **Answer:** Move it with the code-level data, so when it's saved locally it isn't wrong for other
> people.

<a id="q9"></a>
**Q9.** (Breakdown 5) When the choice is switched, what happens to the code artifacts already saved
in the old place?

> **Answer:** Ask the user: move, delete or leave.

<a id="q10"></a>
**Q10.** (Breakdown 6) Does the user need a way to clear leftover code artifacts on the machine?

> **Answer:** Add a cleanup.

<a id="q11"></a>
**Q11.** (Breakdown 1.2) Existing systems hold code artifacts in their folder today. What happens
the first time one is opened after this change?

> **Answer:** Leave existing systems as saved to the system folder. They'll have to switch it
> manually, which leads to the best UX (no unexpected change).

<a id="q12"></a>
**Q12.** (Breakdown 2) Where are code artifacts saved before the user picks a folder?

> **Answer:** User must pick. *Revised by [Q15](#q15) and [Q16](#q16): a default folder is always
> filled in, so the user only ever changes it.*

<a id="q13"></a>
**Q13.** (Breakdown 2.2) Is a changed folder saved right away for this machine, or at File → Save?

> **Answer:** At File → Save.

<a id="q14"></a>
**Q14.** (Breakdown 2.2) Should the folder field show only while "This machine only" is picked?

> **Answer:** Only for "This machine only".

<a id="q15"></a>
**Q15.** (Breakdown 2) What happens when the command-line app generates for a "This machine only"
system with no folder set on this machine?

> **Answer:** Use a default location (named after the system, with numbers to tell duplicates
> apart). That way the choice is never set without a location, and the desktop app's field is just
> a "change the location if you want" action.

<a id="q16"></a>
**Q16.** (Breakdown 2) In the desktop app, what happens when a "This machine only" system has no
folder set on this machine?

> **Answer:** Same as Q15: the field is filled in with a default, and the user only changes it.

<a id="q17"></a>
**Q17.** (Breakdown 2.5) Should this machine's entry follow a rename of the system file?

> **Answer:** Follow the rename.

<a id="q18"></a>
**Q18.** (Breakdown 6) What should the cleanup cover, and where does it live?

> **Answer:** A dialog listing every system this machine keeps code artifacts for, missing or not.

<a id="q19"></a>
**Q19.** (Breakdown 2.1) Is the default folder named after the system's ID or its name?

> **Answer:** The system's ID.

<a id="q20"></a>
**Q20.** (Breakdown 2.3) When the user confirms a folder that already has data, what's that data
used as?

> **Answer:** This system's code artifacts.

<a id="q21"></a>
**Q21.** (Breakdown 1.5) Should `system show` also report this machine's folder?

> **Answer:** Yes, show the folder.

<a id="q22"></a>
**Q22.** (Breakdown 6.2) Can the cleanup dialog delete the open system's code artifacts?

> **Answer:** Yes, after asking.

## Completion checks

- [x] C1 every breakdown question has an answer, or an open question that asks for it.
- [x] C2 every domain concept in the breakdown is in the **Domain model**.
- [x] C3 every concept the request adds, renames, redefines or retires is in **Domain changes**,
  and nothing else is.
- [x] C4 every open question has an answer.
- [x] C5 nothing in the outcome cites or refers to code or parts of the codebase. Everything is in
  domain language.

**Fixed while checking:** the term "generated code" was renamed to "code artifacts" throughout, to
match the app's own label. The new concept was renamed from "Generated Code Storage" to "Code
Artifacts Storage" for the same reason. Q5's answer brought in a second new concept, Code Artifacts
Folder. The command-line commands named in breakdown 1.5 (`system show`) are part of the product's
documented commands, not its code, so they stay. Breakdown 6.1 (where the cleanup dialog sits) and
6.2's edit-lock rule were answered from the product's existing rules, with no new open question.
