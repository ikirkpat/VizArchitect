# Request 028: Open a Plan from File → Open

**Source:** reported directly

> As an architect, I want to open a plan using "File -> Open" and CTRL+O similar to how I open a
> system.
>
> * Rename "Open System" to simply "Open...". This will now let me choose a .vap or .vas file.

## Clarified terms

No absolute terms in the request.

Words used below:

- **System file**: the `.vas` file at the top of a system folder, picked to open a system.
- **Plan file**: a `.vap` file holding one plan, kept in the system's plans folder or anywhere a
  planner saved it. It names the system it was made from, but that system is only a default.
- **Open system**: the system the desktop app is showing.
- **Open plan**: the plan the desktop app is showing over the open system, in every window.

## Breakdown

### Desktop app

1. **How will the architect find the new Open…?**
   In the File menu, where Open system is today, renamed **Open…**. **(B)**
   1. **Can it be reached from the keyboard?**
      Yes, with **Ctrl+O** (Cmd+O on a Mac), which already runs Open system, and the menu item
      already shows it. It now runs Open…, so it can open a plan file too. **(B)**
   2. **Where does Ctrl+O work?**
      As today: in every map window, the main one and the others, even though only the main
      window has the File menu. **(A)**
   3. **When is it available?**
      As Open system is today: whenever code isn't being generated, with or without a system open.
      **(A)**
   4. **What happens to Plan → Open Plan…?**
      It stays as it is: it picks from the open system's plans, its recent plans or a file, and
      opens the plan over the open system. *(Q1)* **(A)**

2. **How will the architect pick the file?**
   With the same file picker Open system uses today, now showing both system files (`.vas`) and
   plan files (`.vap`). Its title says it opens a system or plan file. **(B)**
   1. **What if another kind of file is picked?**
      It's refused, with a message saying the app opens system files (`.vas`) and plan files
      (`.vap`). Today the message names only system files. **(B)**

3. **How will a picked system file open?**
   As File → Open system does today: after asking to save any unsaved work, the system opens with
   no plan open. **(A)**

4. **How will a picked plan file open?**
   Like double-clicking a plan file, which now follows the same rules (4.6). **(B)**
   1. **What happens with no system open?**
      The app asks which system to open the plan with: the one the plan file names, or another
      picked with a file picker. If the named system isn't there, only picking one is offered.
      Then the system opens and the plan opens over it. **(A)**
   2. **What happens with a system open?**
      If the plan file names the open system, the plan opens over it without asking. If it names
      another system, the app asks which system to open the plan with: the open one, the one the
      plan file names, or another picked with a file picker. If the named system isn't there, only
      the open one or picking another is offered. Picking a system other than the open one closes
      the open one and opens the picked one, then the plan over it. *(Q2)* **(C)**
   3. **What happens to unsaved work?**
      As today: the app asks to save it first, whether the plan replaces another plan or opens
      over another system. **(A)**
   4. **What if the plan file can't be read, or the plan can't be opened?**
      As today: the reason is shown, and whatever was open stays open. **(A)**
   5. **Does it join the system's recent plans?**
      As today: a plan file kept outside the system's plans folder joins its recent plans when
      opened. **(A)**
   6. **What happens when the architect double-clicks a plan file?**
      The same as picking it in Open…. With a system open, today it always opens over that system
      without asking; it now asks when the plan file names another system, as 4.2 says. *(Q3)*
      **(B)**

### Command-line app

5. **Will agents get anything new?**
   No. The command-line app already opens a system with `--system` and a plan file with
   `--plan`; it has no File menu. **(A)**

## Domain model

| Concept | Status |
|---|---|
| [System File](../../docs/domain/storage/system-file.md) | documented |
| [Plan File](../../docs/domain/storage/plan-file.md) | documented |
| [Plan](../../docs/domain/planning/plan.md), and the open plan | documented |
| [System](../../docs/domain/map/system.md), and the open system | documented |
| [System Folder](../../docs/domain/storage/system-folder.md), and its plans folder | documented |
| [Recent Plans](../../docs/domain/planning/recent-plans.md) | documented |
| [Map Window](../../docs/domain/workspace/map-window.md), main and other windows | documented |
| Unsaved work | documented, under [System Folder](../../docs/domain/storage/system-folder.md) |
| File → Open…, Ctrl+O, Plan → Open Plan…, the file picker | in the product (Open… renamed from Open system, Ctrl+O already runs it); menus and actions, not domain concepts |

**Find Open…** (1)
- Relationships: the item is *in* the File menu of the main window; Ctrl+O runs it *from* any map
  window.
- Business policies: available **whenever** code isn't being generated.

**Pick the file** (2)
- Relationships: the architect picks a system file or a plan file *from* the computer's files.
- Business policies: **only** a `.vas` or `.vap` file is opened; any other is refused with the
  reason.

**Open a system file** (3)
- Relationships: the system file opens its system *from* its system folder.
- Business policies: unsaved work is saved or dropped **first**, as the architect chooses.
- Business events: **when** the system opens, no plan is open.

**Open a plan file** (4)
- Relationships: the plan file's plan opens *over* a system: the open one, the one the file names,
  or another the architect picks.
- Business policies: **with no system open**, the app asks which system to use. **With a system
  open**, it opens over it without asking **only if** the plan file names that system; **otherwise**
  it asks: the open system, the named one, or another. Picking from File → Open… and
  double-clicking follow the **same** rules; Plan → Open Plan… always opens over the open system.
  Unsaved work is saved or dropped **first**. A file kept outside the plans folder joins recent
  plans.
- Business events: **when** the plan opens, every map window shows it. **If** it can't be opened,
  what was open stays open.

## Domain changes

- **Redefines** [System File](../../docs/domain/storage/system-file.md) (from 1 and 2),
  `storage/system-file.md`:
  - **Concept doc, Description:** people pick it in the desktop app's File → Open… (Ctrl+O), not
    File → Open system.
  - **Concept doc, Rules:** replace "Only a `.vas` file can be opened. Picking any other file is
    refused, with a message saying system files end in `.vas`." with "File → Open… opens a `.vas`
    file as a system and a `.vap` file as a plan. Picking any other file is refused, with a message
    saying system files end in `.vas` and plan files in `.vap`."
  - **Related concept docs:** none change.
  - **`README.md`:** no change.
  - **`ontology.ttl`:** no change.
- **Redefines** [Plan File](../../docs/domain/storage/plan-file.md) (from 1 and 4),
  `storage/plan-file.md`:
  - **Concept doc, Description:** people open it from File → Open… (Ctrl+O), Plan → Open Plan…,
    by double-clicking it, or with the command-line app's `--plan`.
  - **Concept doc, Rules:** replace "With a system open, the plan opens against that system without
    asking." with "With a system open, opening a plan file from File → Open… or by double-clicking
    it opens it against that system without asking only if the plan file names that system;
    otherwise it asks which system to use: the open one, the one it names, or another picked with
    a file picker. If the named system isn't there, only the open one or picking another is
    offered. Plan → Open Plan… always opens against the open system."
  - **Related concept docs:** none change.
  - **`README.md`:** no change.
  - **`ontology.ttl`:** no change.

## Non-functional requirements

None.

## Open questions

- **Q1** (1.4): Does Plan → Open Plan… stay as it is, picking from the open system's plans, its
  recent plans or a file? Or is it removed, now that File → Open… opens plan files?
  - **Answer:** Keep it as it is.
- **Q2** (4.2): With a system already open, does a plan file picked in File → Open… open over the
  open system without asking, as double-clicking a plan file does today? Or does it ask which
  system to use, as it does with no system open, so a plan made from another system can bring that
  system up?
  - **Answer:** Ask only if different: open over the open system without asking if the plan file
    names it; ask only when it names another system.
- **Q3** (4.6): Should double-clicking a plan file follow the same rule as File → Open…? Today it
  always opens over the open system without asking.
  - **Answer:** Same rule.

## Completion checks

- [x] C1 every breakdown question has an answer, or an open question that asks for it.
- [x] C2 every domain concept in the breakdown is in the **Domain model**.
- [x] C3 every concept the request adds, renames, redefines or retires is in **Domain changes**,
  and nothing else is.
- [x] C4 every open question has an answer.
- [x] C5 nothing in the outcome cites or refers to code or parts of the codebase. Everything is in
  domain language.

Fixed while checking: added Unsaved work and Map Window to the Domain model (C2); System File and
Plan File are listed as redefined because their rules about which files open, and from where,
change (C3). After the user's feedback: Ctrl+O already runs Open system in every map window, so
1.1 and 1.2 now describe today's shortcut, and the question about where it works was dropped. After clarifying: Q2's answer raised Q3 about
double-clicking, which was asked and answered; Plan File's rule about opening with a system open
is replaced (C3).
