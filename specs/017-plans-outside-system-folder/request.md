# Request: Keep plans outside the system folder

**Source:** reported directly

> I want to be able to store plans outside the system folder so that I can organize and archive them.
>
> * The system pointer property in the .vap file acts only as a default now. If you open a plan
>   without a system already open (like double clicking on the plan file), the app will first
>   prompt the user to choose the system from which the plan was created (listing the system file
>   path for the user to see) or to select a system to open it with via the file explorer.
> * The system pointer property in the .vap file can now be absolute or relative if it isn't already.
> * Add a "save as" (shortcut CTRL+ALT+S) menu item in file while in plan mode (if there isn't
>   already). The save as button while in plan mode will how a typical save as file explorer prompt
>   to set where the .vas file will go.
> * When starting a plan, the user can select a path the similar to "save as" to save the plan to.
> * Add a copy command in the CLI to copy a plan from one location to another.
> * Add the file path parameter to the CLI command that starts a new plan.

Clarified: Save As sets where the plan file (`.vap`) goes, not the system file (OQ19).

Added scope (OQ26): the command-line app's plan management moves out of `system` into a new
`plan` command group: `plan list`, `plan show`, `plan start`, `plan edit`, `plan remove`,
`plan copy` and `plan revert`.

**Terms used below**

- **Plan file**: the `.vap` ("VizArchitect Plan") file that holds one plan. Today it always sits in
  the system folder's plans folder, named after the plan's ID.
- **System pointer**: the part of a plan file that says where the system file the plan belongs to
  is.
- **Plans folder**: the folder inside a system folder where plan files are kept by default.
- **Recent plans**: the plan files kept outside a system's plans folder that this machine has
  used most recently for that system (OQ13, OQ22).
- **Plan place**: where a command-line command writes a plan file: a path ending in `.vap` is the
  exact file; any other path is a folder, and the file in it is named after the plan's ID (OQ5,
  OQ20).
- **Desktop app** and **command-line app**: the two ways people (and agents) work on a system.

**Absolute terms**

- "The system pointer … acts **only** as a default now." Clarified: the desktop app asks which
  system to use only when a plan file is opened with no system open. With a system already open,
  the plan opens against that system without asking. The command-line app uses the system pointer
  unless it's told to use another system.

## Breakdown

Marks: **A** already in the product, **B** in the product but needs to change, **C** not in the
product.

1. **How will a plan come to be kept outside its system folder?**
   1. **When a planner starts a plan in the desktop app?** New Plan… still puts the plan file in
      the plans folder by default. A "Save to…" choice in the dialog opens a save picker for a
      `.vap` file when the planner wants another place (OQ1). **B**
      1. **When is the file written?** At the next File → Save, like all other desktop work. **A**
      2. **What if the planner backs out of the picker?** The place chosen before stays: the plans
         folder, unless they had picked another (OQ2). **C**
   2. **When a planner moves an open plan in the desktop app?** File → Save As… (Ctrl+Alt+S, with
      the platform's command key, so Cmd+Alt+S on macOS), shown only while a plan is open. It
      shows a normal save picker for a `.vap` file. **C**
      1. **What happens to the file the plan was in before?** It stays as it was last saved. The
         app now works on the new file (OQ3). **C**
      2. **Which file does File → Save write to afterwards?** The file picked in Save As. **C**
      3. **What happens to unsaved changes to the actual state (such as generated code)?** Save As
         saves everything, as Save does; only the plan goes to the new file (OQ4). **C**
   3. **When an agent starts a plan in the command-line app?** `plan start` (see 5.3) takes a
      plan place: a `.vap` path is the exact file to write, any other path is a folder
      (made if it doesn't exist) with the file named after the plan's ID (OQ5, OQ20). Left out,
      the plan goes in the plans folder, as today. **B**
   4. **When an agent copies a plan in the command-line app?** `plan copy` (see 5.6) copies a
      plan to a plan place. The plan to copy is named as `--plan` names one: by ID (in the plans folder) or
      by a `.vap` path (OQ25). **C**
      1. **Is the copy changed?** Only its system pointer, rewritten so it still finds the same
         system from the new place. The copy keeps the plan's ID and everything else (OQ6). **C**
      2. **What if a plan file is already at the target?** Refused, unless an overwrite option is
         given, which replaces it (OQ7). **C**
      3. **Does copying need the system's edit lock?** No, never (OQ8). **C**
   5. **What if a plan would land in the plans folder next to a plan with the same ID?** Save As,
      New Plan…'s "Save to…", start-plan and copy are refused with a message naming the plan that
      has that ID, and nothing is written. The overwrite option still replaces a file of the same
      name (OQ24). **C**
2. **How will a plan file say where its system is?**
   1. **Which forms can the system pointer take?** A path relative to the plan file, or a full
      path. Both are read today. **A**
   2. **Which form does the product write?** Always a path relative to the plan file, wherever the
      plan is saved, as today (OQ9). **A**
   3. **Does the system pointer change when a plan is opened against another system?** Yes: when
      the plan is next saved, it points to the system it was saved with (OQ10). **C**
3. **How will someone open a plan kept outside its system folder?**
   1. **In the desktop app, with no system open (such as double-clicking a plan file)?** The app
      first asks which system to open the plan with. It offers the system the plan points to,
      showing that system file's path, or picking a system file with a file picker. Then it opens
      that system with the plan open. **B** (today it opens the named system without asking)
      1. **What if the system the plan points to isn't there?** The same question shows, saying the
         plan's system wasn't found at that path, and offers only the file picker (OQ11). **C**
      2. **What if the user backs out?** Nothing opens, and the app stays with no system open.
         **C**
      3. **What if the plan was made from another system?** Its changes are checked against the
         chosen system's actual state, and any that don't line up are flagged with a reason, as
         happens today when the actual state changes under a plan. **A**
   2. **In the desktop app, with a system already open?** The plan opens against the open system,
      without asking. Leaving the current plan first asks to save unsaved work, as today. **B**
      1. **How does the user pick a plan file on disk?** Open Plan… gets a "Browse…" button that
         opens a file picker for `.vap` files (OQ12). **C**
      2. **What if the user double-clicks a plan file while the app is running?** The running app
         opens it against its open system, after asking to save unsaved work. With no system open,
         it asks which system to use, as in 3.1 (OQ23). **C** (today a second copy of the app
         starts)
   3. **Which plans does a system list?** The plans in its plans folder, then its recent plans.
      Open Plan… in the desktop app and `plan list` in the command-line app both list them; a
      recent plan shows its path (OQ13, OQ21, OQ26). **B**
      1. **How does a plan file join the recent plans?** When either app opens, starts, saves or
         copies a plan file outside the plans folder for that system (OQ22). **C**
      2. **How does it leave?** Only the 10 most recent are kept, and a file that's gone is
         dropped when the list is read. Deleting the plan also drops it (OQ17, OQ22). **C**
      3. **Where is the list kept?** On the machine, shared by both apps. Nothing is saved in the
         system folder (OQ13). **C**
   4. **In the command-line app?** `--plan` and `VIZARCHITECT_PLAN` take either a plan's ID
      (looked up in the plans folder) or a path to a plan file. With a path and no `--system`, the
      command uses the plan's system pointer (OQ14). **B**
4. **How will a plan kept outside its system folder be saved, renamed and deleted?**
   1. **Where does File → Save write it?** Back to the plan file it was opened from, or last saved
      to. **B**
   2. **What happens to the file name when the plan's ID changes?** A file named after the old ID
      is renamed to the new one; a file the planner named something else keeps its name (OQ15).
      **B** (today the file always follows the ID)
   3. **Must a plan's ID still be unique?** Only among the plans in the plans folder, as today.
      Plans kept elsewhere are told apart by their file (OQ16). **B**
   4. **What does Delete Plan delete?** The plan's file, wherever it's kept, after asking in the
      desktop app. Copies elsewhere are untouched (OQ17). **B**
   5. **Does changing it still need the system's edit lock?** Yes, like any change to a plan. **A**
   6. **Does the desktop app reload it when another app saves it?** Yes: the open plan's file is
      watched too, and with no unsaved work the app reloads, keeping the user's place (OQ18). **B**
5. **How will an agent manage plans in the command-line app?** Through a new `plan` command group,
   in place of the plan options on `system edit`, the plan parts of `system show`, and
   `system revert` (OQ26). Each command names its plan as its first argument, by ID (in the plans
   folder) or by `.vap` path, the way `--plan` does. `--plan` and `VIZARCHITECT_PLAN` are ignored
   by these commands; passing `--plan` too is a usage error. **B**
   1. **How will an agent list a system's plans?** `plan list`: the plans folder's plans, then this
      machine's recent plans, each with its ID, title, file and whether it's recent. `system show`
      no longer lists plans. **B**
   2. **How will an agent see one plan?** `plan show <plan>`: its details and its change tree.
      `system show` under a plan still shows the system as planned, but no longer the plan's
      details or change tree. **B**
   3. **How will an agent start a plan?** `plan start <id> --title …` with optional
      `--description`, `--link` (repeatable) and `--path` (a plan place, 1.3). **B** (was
      `system edit --start-plan`)
   4. **How will an agent change a plan's details?** `plan edit <plan>` with `--new-id`,
      `--title`, `--description` and `--link`. **B** (was `system edit --plan-…`)
   5. **How will an agent delete a plan?** `plan remove <plan>`, as 4.4. **B** (was
      `system edit --delete-plan`)
   6. **How will an agent copy a plan?** `plan copy <plan> <target> [--overwrite]`, as 1.4. **C**
   7. **How will an agent drop every change in a plan?** `plan revert <plan>`. **B** (was
      `system revert`)
   8. **What's left on `system`?** `system show` and `system edit --id / --name / --description`
      work on the system only. Per-item reverts and plan-only item commands (`code add`,
      `flow add`, …) stay in their groups, since they act on items. **B**

## Domain model

**Concepts**

| Concept | Status |
|---|---|
| Plan | documented ([plan.md](../../docs/domain/planning/plan.md)) |
| Plan Change | documented ([plan-change.md](../../docs/domain/planning/plan-change.md)) |
| Plan File | **new** |
| Recent Plans | **new** |
| System | documented ([system.md](../../docs/domain/map/system.md)) |
| System File | documented ([system-file.md](../../docs/domain/storage/system-file.md)) |
| System Folder | documented ([system-folder.md](../../docs/domain/storage/system-folder.md)) |
| Actual State | documented ([actual-state.md](../../docs/domain/map/actual-state.md)) |
| Edit Lock | documented ([edit-lock.md](../../docs/domain/storage/edit-lock.md)) |

The system pointer is part of a plan file, and a plan place is just how a command names where a
plan file goes; neither is a concept of its own.

**Behavior**

- **Start a plan in a chosen place** (1.1, 1.3)
  - Relationships: a planner starts a **Plan** for a **System**, written to a **Plan File** in the
    **System Folder**'s plans folder or a place they pick; the plan file points to the system's
    **System File**.
  - Policies: if no place is given, the plan file goes in the plans folder. Starting a plan needs
    the **Edit Lock**. Only if the plan lands in the plans folder must its ID be unique there.
  - Events: in the desktop app, the file is written at the next save; in the command-line app,
    when the command runs. Once written outside the plans folder, it joins **Recent Plans**.
- **Save a plan as another file** (1.2)
  - Relationships: a planner writes the open **Plan** to a new **Plan File**, and saves the
    **Actual State**'s unsaved changes to the **System Folder**.
  - Policies: only while a plan is open. The old plan file is left as it was.
  - Events: after Save As, File → Save writes to the new plan file.
- **Copy a plan** (1.4)
  - Relationships: an agent copies a **Plan File** to a new place; the copy points to the same
    **System File**.
  - Policies: refused if a file is there, unless told to overwrite; refused if it lands in the
    plans folder next to a plan with the same ID. Never needs the **Edit Lock**.
  - Events: the copy joins **Recent Plans** if it's outside the plans folder.
- **Point to the plan's system** (2)
  - Relationships: a **Plan File** points to a **System File**, by a path relative to itself (a
    full path is read too).
  - Policies: the pointed-to system is only a default for opening the plan.
  - Events: when the plan is saved, it points to the system it was saved with.
- **Open a plan file** (3)
  - Relationships: a user opens a **Plan File** against a **System**, which may not be the one it
    points to; its **Plan Change**s are checked against that system's **Actual State**.
  - Policies: only with no system open does the desktop app ask which system to use; with one
    open, it uses that one. If the pointed-to system isn't there, only picking a system is
    offered. A change that doesn't line up is flagged, never changed.
  - Events: when the app is started with a plan file, or one is double-clicked while it runs, the
    question (if any) comes before any system opens. Opening a plan file outside the plans folder
    puts it on **Recent Plans**.
- **List a system's plans** (3.3)
  - Relationships: a **System** lists the **Plan**s in its **System Folder**'s plans folder and its
    **Recent Plans** on this machine.
  - Policies: up to 10 recent plans; a missing file is dropped.
- **Save, rename and delete a plan kept elsewhere** (4)
  - Relationships: a **Plan** is saved to its **Plan File**, under the **System**'s **Edit Lock**.
  - Policies: the file follows a changed ID only if it was named after the old one. Delete removes
    the plan's file wherever it is, and drops it from **Recent Plans**.
  - Events: when another app changes the open plan's file and there's no unsaved work, the
    desktop app reloads.

## Domain changes

- **Adds — Plan File** (from 1, 2 and 3), area `Storage`: the `.vap` file that holds one plan,
  kept in its system folder's plans folder or anywhere a planner saves it, pointing by a relative
  path to the system file it belongs to, which is only the default system to open it with.
  `/mich-docs-init-domain-concept "Plan File" Storage`
- **Adds — Recent Plans** (from 3.3), area `Planning`: the plan files kept outside a system's
  plans folder that this machine opened, started, saved or copied most recently for that system,
  up to 10, listed with the system's plans by both apps.
  `/mich-docs-init-domain-concept "Recent Plans" Planning`
- **Redefines — Plan** (from 1, 3 and 4), `planning/plan.md`:
  - **Concept doc**
    - Intro: a plan is kept in a plan file, in its system folder's plans folder by default or
      anywhere a planner saves it; only plans in the folder travel with it when the team shares
      it.
    - **Rules**:
      - Replace "unique among the system's plans; its file is named after it" with: "unique among
        the plans in its system folder's plans folder; plans kept elsewhere are told apart by their
        file. A new plan's file is named after its ID unless the planner names it; when the ID
        changes, a file named after the old ID is renamed to match."
      - Add: "A plan can be opened against a system other than the one its plan file points to;
        its changes are checked against that system's actual state, and the next save points it
        to that system."
      - Add: "Save As (desktop, only while a plan is open) writes the plan to a new file and saves
        everything else, leaving the old file as it was. Copying (command line) writes a copy with
        the same ID that points to the same system, and never needs the edit lock."
      - Change the deleting rule: deleting a plan deletes its file wherever it's kept.
      - Change the command-line rule: a command runs under a plan only when it's named, by ID or
        by its file's path (`--plan` or `VIZARCHITECT_PLAN`). Plans are listed, shown, started,
        edited, removed, copied and emptied with the `plan` commands.
    - **Watch out**: a plan's system is a default, not a fixed link: the same plan file can be
      opened against another system.
    - **Related**: replace "**is kept in** System Folder" with "**is kept in** Plan File — one
      each, in the system folder or anywhere a planner saves it"; add "**may be on** Recent Plans —
      when its file is kept outside the plans folder".
  - **Related concept docs**: Edit Lock's "**controls who may change** Plan" stays, but its text
    notes that copying a plan doesn't need the lock.
  - **`README.md`**: "kept in its system folder as a difference from its actual state" becomes
    "kept in a plan file (in its system folder by default, or anywhere a planner saves it) as a
    difference from its actual state".
  - **`ontology.ttl`**: update `:Plan`'s `rdfs:comment` to match; add `:Plan` "is kept in"
    `:PlanFile` and `:Plan` "may be on" `:RecentPlans`.
- **Redefines — System Folder** (from 1), `storage/system-folder.md`:
  - **Concept doc**
    - Intro: "its details, its actual state and its plans" becomes "its details, its actual state,
      and the plans saved in its plans folder".
    - **Rules**: add that plans can be kept outside the folder, that sharing the folder shares only
      the plans in it, and that the list of recent plans is kept on each machine, never in the
      folder.
    - **Related**: "**holds many** Plan" becomes "**holds many** Plan File — the plans saved in its
      plans folder".
  - **`README.md`**: "holds one system's system file, details, actual state and plans" becomes
    "… actual state and the plans saved in it".
  - **`ontology.ttl`**: update `:SystemFolder`'s `rdfs:comment`; change `:holdsPlans` to range over
    `:PlanFile` and rename it `:holdsPlanFiles`.
- **Redefines — System** (from 3.3), `map/system.md`:
  - **Related**: "**has many** Plan" adds "— those in its plans folder, and its recent plans on
    each machine"; add "**has** Recent Plans — per machine".
  - **`ontology.ttl`**: add `:System` "has" `:RecentPlans`.

## Non-functional requirements

From the product's existing rules for the system folder, which this request reaches into:

- A save, Save As or copy that fails leaves every file as it was and says why.
- A plan kept inside a system folder still works on any team member's machine, so the system
  pointer is always written as a relative path (OQ9).
- Nothing specific to one machine, such as the recent plans, is saved in the system folder.
- Plan files stay readable by people.

## Open questions

- **OQ1** (1.1): When New Plan… asks where to put the plan file, which folder and name does it
  offer first? For example, the plans folder with the file named after the plan's ID.
  - **Answer:** Neither. New Plan… still saves to the plans folder by default. A "Save to…" choice
    in the dialog opens a save picker only when the planner wants another place.
- **OQ2** (1.1.2): If the planner backs out of the picker in New Plan…, does it cancel starting the
  plan, or start it in the plans folder?
  - **Answer:** Settled by OQ1. The picker is optional, so backing out of it keeps the place chosen
    before (the plans folder unless the planner picked another).
- **OQ3** (1.2.1): Does Save As leave the old plan file where it was (a copy, as save as works in
  other apps), or move the plan (removing the old file)?
  - **Answer:** The old file stays, as it was last saved, like Save As in other apps. The app now
    works on the new file.
- **OQ4** (1.2.3): The desktop app keeps unsaved changes to the actual state, such as generated
  code, alongside the plan's. Does Save As save those to the system folder too, or only the plan?
  - **Answer:** Save As saves everything, like Save, except that the plan goes to the new file.
    The actual state's unsaved changes are saved to the system folder too.
- **OQ5** (1.3): Does the command-line app's start-plan option take a full file path, or a folder
  (with the file named after the plan's ID)?
  - **Answer:** Either. A folder puts the plan file in that folder, named after the plan's ID (such
    as `<folder>/add-payments.vap`). A file path is the exact file to write, so the planner can
    name it anything.
- **OQ6** (1.4.1): When the copy command puts the copy in a different folder, what happens to its
  system pointer?
  - **Answer:** It's rewritten so the copy still points to the same system from its new place.
    Otherwise the copy is the same, with the same ID.
- **OQ7** (1.4.2): If a plan file is already at the copy's target, is the copy refused or does it
  overwrite?
  - **Answer:** Refused by default; an overwrite option replaces the existing file.
- **OQ8** (1.4.3): Does copying need the system's edit lock?
  - **Answer:** Never. Copying is treated like a read.
- **OQ9** (2.2): When the product writes a plan file, does it write the system pointer as a
  relative path, a full path, or does the user choose?
  - **Answer:** Always relative to the plan file, as today, wherever the plan is saved. Full paths
    written by hand are still read.
- **OQ10** (2.3): When a plan is opened against a system other than the one it points to, and then
  saved, does its system pointer change?
  - **Answer:** Yes. Saving points the plan to the system it was saved with, so that system is
    offered next time.
- **OQ11** (3.1.1): If the system a plan points to isn't there, does the app offer only the file
  picker, or show an error?
  - **Answer:** The same question shows, saying the plan's system wasn't found at that path, and
    offers only picking a system file.
- **OQ12** (3.2.1): With a system open, how does the user open a plan file stored outside the
  folder?
  - **Answer:** A "Browse…" button in Open Plan… opens a file picker for `.vap` files. The picked
    plan opens against the open system and joins the recent plans.
- **OQ13** (3.3): Does a system know about plans kept outside its folder?
  - **Answer:** Through recent plans kept per machine. Each machine remembers the plan files used
    recently for each system, and they're listed under the plans in the plans folder. Nothing is
    saved in the system folder.
- **OQ14** (3.4): How does a command-line command run under a plan kept outside the plans folder?
  - **Answer:** `--plan` and `VIZARCHITECT_PLAN` take either an ID (looked up in the plans folder)
    or a path to a plan file. With a path and no `--system`, the command uses the plan's system
    pointer.
- **OQ15** (4.2): When a plan's ID changes, what happens to its file name?
  - **Answer:** A file named after the old ID is renamed to the new ID. A file the planner named
    something else keeps its name.
- **OQ16** (4.3): Where must a plan's ID be unique?
  - **Answer:** Within the plans folder, as today. Plans kept elsewhere can share an ID with
    anything; they're told apart by their file.
- **OQ17** (4.4): Does Delete Plan delete the plan file wherever it's kept?
  - **Answer:** Yes, wherever it's kept, after asking in the desktop app, and it drops off the
    recent plans. Copies elsewhere are untouched.
- **OQ18** (4.6): Should the desktop app reload when another app changes an open plan kept outside
  the folder?
  - **Answer:** Yes, by the same rule as the system folder: with no unsaved work, it reloads,
    keeping the user's place.
- **OQ19** (request): Is the file Save As places the plan file (`.vap`)?
  - **Answer:** Yes, the plan file.
- **OQ20** (1.3, from OQ5): How does the command line tell a folder from a file?
  - **Answer:** A path ending in `.vap` is the file to write; anything else is a folder, made if it
    doesn't exist, with the file named after the plan's ID.
- **OQ21** (3.3, from OQ13): Does the command line's `system show` list the recent plans too?
  - **Answer:** Yes. Both apps list them, and share the same list on the machine. (Listed by
    `plan list` since OQ26.)
- **OQ22** (3.3.1–3.3.2, from OQ13): Which plan files go on the recent plans, and when do they come
  off?
  - **Answer:** A plan file outside the plans folder joins when either app opens, starts, saves or
    copies it there. The 10 most recent are kept; a file that's gone is dropped when the list is
    read.
- **OQ23** (3.2.2, from OQ12): What happens when the user double-clicks a plan file while the
  desktop app is already running?
  - **Answer:** The running app opens it, against its open system, after asking to save unsaved
    work.
- **OQ24** (1.5, from OQ16): What happens when a plan would land in the plans folder next to
  another plan with the same ID?
  - **Answer:** Refused with a message naming the plan that has that ID; nothing is written. The
    overwrite option still replaces a file of the same name.
- **OQ26** (5, raised after OQ25 as feedback): Should the command-line app's plan management stay
  on `system`, or move to its own command group?
  - **Answer:** Move it to a new `plan` group: `plan list`, `plan show <plan>`,
    `plan start <id>`, `plan edit <plan>`, `plan remove <plan>`, `plan copy <plan> <target>` and
    `plan revert <plan>`. The plan is the first argument (ID or `.vap` path); options drop their
    `plan-` prefix. `system edit` loses its plan options, `system show` its `plans`, `plan` and
    `changes`, and `system revert` becomes `plan revert`. Nothing has shipped, so no aliases are
    kept.
- **OQ25** (1.4): How does the copy command name the plan to copy and where it goes?
  - **Answer:** Like start-plan: the source is a plan ID (in the plans folder) or a `.vap` path, as
    `--plan` takes; the target is a plan place.

## Completion checks

- [x] C1 every breakdown question has an answer, or an open question that asks for it.
- [x] C2 every domain concept in the breakdown is in the **Domain model**.
- [x] C3 every concept the request adds, renames, redefines or retires is in **Domain changes**,
  and nothing else is.
- [x] C4 every open question has an answer.
- [x] C5 nothing in the outcome cites or refers to code or parts of the codebase.

**Fixed while checking:** Added Recent Plans (new) and System (redefined, it now lists recent
plans) to Domain changes, from the OQ13 and OQ21 answers. Added breakdown 5 for the `plan`
command group (OQ26), and pointed 1.3, 1.4 and 3.3 at it. Restated the copy command's target as a
plan place, from OQ25.
