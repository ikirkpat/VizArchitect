# Request: A `.vas` system file, and open a system by its file

**Source:** reported directly

> rename the "system.json" folder to "system.vas". Same content, just a file extension change. VAS
> will stand for "VizArchitect System"

Clarified (OQ2): opening a system switches fully from picking its folder to picking its `.vas`
file.

**Terms used below**

- **System file**: the one file at the top of a system folder that describes the system and marks
  the folder as a system folder. Today it's `system.json` (the "root index file"). With this
  request it ends in `.vas` and is named after the system's ID, such as `orders-api.vas` (OQ3, OQ4).
  The request says "folder", but means this file.
- **`.vas`**: the new extension, short for "VizArchitect System".

**Absolute terms:** none found ("all", "any", "every", "none", "no", "always", "never" don't
appear), so no clarification was needed.

## Breakdown

Marks: **A** already in the product, **B** in the product but needs to change, **C** not in the
product.

1. **How will a new system's file get its name?**
   1. **In the desktop app?** At the first File → Save, the user picks an empty (or new) folder, as
      today, and the system file is written into it named after the system's ID, such as
      `orders-api.vas` (OQ4). **B** (today it's always `system.json`)
   2. **In the command-line app?** `system create <folder>` still takes a folder; the system file is
      written into it named after the system's ID (OQ6). **B**
2. **What does the file hold?** Exactly what `system.json` holds today: the system's details, its
   links to other systems, and its shared code location, in the same readable text form. Only the
   name changes. **A**
3. **What happens to the file's name when the system's ID changes?** At the next save, the file is
   renamed to match the new ID, as other items' files follow their IDs (OQ5). The command-line app
   saves straight away, so its file is renamed by the change command. **B** (today the name never
   changes)
4. **Do any other files in the folder change their names?** No. Only the system file is renamed;
   the files for components, build units, external systems, code, external packages (and plans, once
   request 012 is built) keep their names. **A**
5. **How will someone open a system?**
   1. **In the desktop app?** File → Open system asks for a system file (showing `.vas` files),
      not a folder. The system folder is the folder that file is in (OQ2). **B**
   2. **In the command-line app?** Every command takes `--system <file>` instead of `--folder
      <folder>`. Left out, the command uses the one `.vas` file in the current folder, and is
      refused (with the usual `folder` failure, saying why) if there's none or more than one (OQ6).
      **B**
   3. **What makes a folder a system folder?** It holds exactly one `.vas` file. A folder with more
      than one can't be opened, and the user is told why (from OQ3). **B**
   4. **What about folders saved before this change, which have `system.json`?** Nothing special:
      no release has been published, so they're treated like any folder without a system file, and
      people rename the file by hand (OQ1). **A** (the existing "not a system folder" error)
   5. **Can the desktop app open a system file it's started with?** Yes: started with a system
      file as its first argument (as an operating system's "open with" does, or
      `dotnet run --project src/Apps/VizArchitect.App.Desktop -- shop.vas`), it opens that system
      as soon as its window shows. A file that can't be opened shows the usual message box, and the
      app starts with no system open. Only the first argument is used (OQ7). **C**
   6. **What does the desktop app show while a system opens?** A loading state, like the one shown
      while code is generated: "Opening {system name}…" over the window, using the system's name
      read from its system file, until the system is shown or the error box appears (OQ8). It shows
      for File → Open system and for a system file the app is started with. **C**
6. **How will someone be told a file or folder can't be opened as a system?** With the error the
   apps give today (the desktop's message box, the command-line app's `folder` failure), naming
   what's wrong: the file picked isn't a `.vas` file, the folder has no `.vas` file, or it has more
   than one. The command-line app's reference docs say the same. **B**
7. **How will a folder be checked before a new system is saved into it?** As today: it must be
   empty or not exist; a folder that already holds a `.vas` file is refused, and the user is told
   why. **B** (it recognizes the new file)
8. **How will the apps notice another app's saves?** As today: they watch every file in the
   system folder, so a change to the `.vas` file (or its rename) is noticed. **A**

## Domain model

### Concepts

| Concept | Status |
|---|---|
| System File | **new** (until now, the system folder's unnamed "root index file") |
| System Folder | documented |
| System (and its ID) | documented |
| Desktop user / agent (the people and agents who open and save systems) | documented as the product's users |

### Behavior

**Save a new system** (1, 2)
- Relationships: an app writes the System's details into a System File inside the System Folder.
- Policies: the System File is named `<system ID>.vas`; its contents are the same as `system.json`'s
  were. The folder **must** be empty or new. **Only** the system's file changes name; other files
  keep theirs.
- Events: **at** the first save in the desktop, or **when** the command-line app creates a system.

**Change the system's ID** (3)
- Relationships: the System File's name follows the System's ID.
- Events: **at** the next save after the ID changes (straight away in the command-line app), the
  file is renamed.

**Open a system** (5, 6, 8)
- Relationships: a user opens a System by its System File; the System Folder is the folder holding
  it.
- Policies: **only** a `.vas` file can be opened. A folder is a system folder **only if** it holds
  exactly one `.vas` file. In the command-line app, `--system` names the file; **if** it's left out,
  the one `.vas` file in the current folder is used, and **if** there's none or several, the
  command is refused. Folders with only `system.json` aren't system folders.

## Domain changes

| Change | Concept | From | Doc updates |
|---|---|---|---|
| Adds | System File (`Storage`): the one `.vas` ("VizArchitect System") file at the top of a system folder, named after the system's ID, that describes the system and that people open to open it. | 1, 3, 5 | `/mich-docs-init-domain-concept "System File" Storage` |
| Redefines | System Folder | 1, 5, 7 | See below. |
| Redefines | System | 3 | See below. |

**System Folder** (`storage/system-folder.md`):
- **Concept doc**:
  - The description's "the user comes back to the system later by opening the folder from the File
    menu" becomes "the user comes back to the system later by opening its system file from the File
    menu".
  - The rule "A folder is recognized as a system folder by its root index file, which describes the
    system. A folder without one can't be opened as a system." becomes "A folder is recognized as a
    system folder by its system file: exactly one `.vas` file, named after the system's ID. A folder
    with none, or with more than one, can't be opened as a system."
  - The rule "The app never reopens the last folder on its own…" becomes "Opening the system file
    doesn't read the code, so it stays fast. The app never reopens the last system on its own; it
    starts with no system open."
  - The places in this doc, and in the System, Actual State and Code Location docs, that say where
    each detail is kept name the system file instead of `system.json`.
- **Related concept docs**: add "**holds one** [System File](system-file.md) — named after the
  system's ID" to this doc's **Related**.
- **`README.md`**: the entry becomes "the folder that holds one system's system file, details,
  actual state and plans, worked on by the desktop and command-line apps, one at a time, and that
  people share to give someone the system."
- **`ontology.ttl`**: the arrow from System Folder to System File is added with the System File init.

**System** (`map/system.md`):
- **Concept doc**: the rule "The ID, name and description can all be changed later. When the ID
  changes, the system's components move with it." adds "and its system file is renamed to match at
  the next save." The description's "the person picks the system folder that will hold it from then
  on" stays.
- **Related concept docs**: add "**is described by** [System File](../storage/system-file.md)".
- **`README.md`**: no change.
- **`ontology.ttl`**: the arrow is added with the System File init.

## Non-functional requirements

None.

## Open questions

- **OQ1** (5.4): What should happen to system folders saved before this change, which have
  `system.json` and no `.vas` file?
  - **Answer:** Ignore migration: no release has been published, and they'll be renamed by hand.
    Treat such a folder as a normal error (it isn't a system folder).
- **OQ2** (5.1, 5.2): Should people also be able to open a system by picking its system file, not
  only its folder?
  - **Answer:** Fully switch opening to the file, not the folder.
- **OQ3** (5.3, from OQ2): Must the file always be named `system.vas`, or can it be any name ending
  in `.vas`?
  - **Answer:** Any `*.vas` name; still one `.vas` file per folder.
- **OQ4** (1.1, from OQ3): At a system's first save in the desktop, how does the user say where it
  goes?
  - **Answer:** Pick a folder, as today; the file is named after the system's ID automatically.
- **OQ5** (3, from OQ4): When the system's ID changes later, should the file be renamed to match?
  - **Answer:** Yes, at the next save.
- **OQ6** (1.2, 5.2, from OQ2): How does the command-line app name the system it works on?
  - **Answer:** `--folder` becomes `--system <file>`. Left out, it uses the one `.vas` file in the
    current folder, refused if there's none or several. `system create <folder>` still takes a
    folder and names the file after the ID.

- **OQ7** (5.5, added after the first build): Should the desktop app open a system file given as
  its first argument when it starts, like "open with"?
  - **Answer:** Yes, as an extra task in this request. Defaults taken: a file that can't be opened
    shows Core's message in the usual error box and the app starts empty; only the first argument is
    used; registering `.vas` with the operating system waits until the app is packaged.

- **OQ8** (5.6, added after the first build): Which name does "Opening {name}…" show, since the
  system's name is inside the file being opened?
  - **Answer:** The system's name (not the file name), read from the system file first.

## Completion checks

- [x] C1 every breakdown question has an answer, or an open question that asks for it.
- [x] C2 every domain concept in the breakdown is in the **Domain model**.
- [x] C3 every concept the request adds, renames, redefines or retires is in **Domain changes**,
  and nothing else is.
- [x] C4 every open question has an answer.
- [x] C5 nothing in the outcome cites or refers to code or parts of the codebase. Everything is in
  domain language.

**Fixed while checking:** read "folder" in the request as the system file, since `system.json` is a
file; added breakdown 7 (checking a folder before a new save) and 8 (noticing other apps' saves),
which also depend on the file; made System File a new concept, since people now open it directly
and it has its own naming rule (OQ2 to OQ5); added System as redefined, since its ID now renames
the file (OQ5); added OQ3 to OQ6, which the answer to OQ2 raised.
