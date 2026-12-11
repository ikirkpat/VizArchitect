# Request: Read TypeScript code with a TypeScript language adapter

**Source:** reported directly

> Add a TypeScript adapter alongside the C# adapter so that I can generate TypeScript code
> visualizations.
>
> For manual tests, use the MiRead system in sample_systems and
> $HOME/Projects/OAISD/MiRead-Temp/src/MiRead/ReactFrontend/ for the code.

**Terms used below**

- **TypeScript adapter**: a second language adapter, next to the C# one, that reads TypeScript
  code into a build unit's levels, links and method flows, the way the C# adapter reads C#.
- **Exported**: TypeScript's way of making something usable outside its file (`export`). TypeScript
  has no "public" the way C# does for top-level code; in this request, exported means public.
- **Top-level function / constant**: a function or value written directly in a file, not inside a
  class. In a React app these are most of the code: components (`function StudentList()`), hooks
  (`useStudents()`) and helpers.
- **TypeScript project file**: the file that tells TypeScript which files make up a project
  (`tsconfig.json`), which may point at other project files. A Node package is described by
  `package.json`.
- **Array iterating method**: a method that runs a callback for each item of an array, such as
  `map`, `forEach`, `filter`, `reduce`, `some`, `every` and `find`.
- **Manual test target**: the MiRead sample system's empty **Frontend** component, with a build unit
  whose code path is the React frontend's folder, `src/MiRead/ReactFrontend/`, inside the MiRead
  code location (its `package.json` or `tsconfig.json` work too). That frontend has about 330
  TypeScript files: about 410 exported functions, 190 exported constants, 260 exported interfaces
  and type aliases, 2 classes, no enums and no TypeScript namespaces. Its `tsconfig.json` only points
  at two other project files (`tsconfig.app.json` for the app's code, `tsconfig.node.json` for the
  build tool's settings), which are read together as the one build unit. About 120 of its files are
  tests or stories. Its packages must be installed and Node.js must be on the machine.

**Absolute terms:** none in the request.

## Breakdown

1. **How will the TypeScript adapter get into the product?**
   It ships with the app, like the C# adapter, named "TypeScript" with the ID `typescript` (OQ11).
   It needs Node.js on the architect's machine (OQ7). — **C**

2. **How will an architect or agent pick the TypeScript adapter for a build unit?**
   1. **How will an architect pick it in the desktop app?**
      From the "Language adapter (reads the code)" picker in the Add build unit and Edit build unit
      dialogs, which lists "TypeScript" next to "C#". — **B** (the picker exists; it lists only C#)
   2. **How will an agent pick it in the command-line app?**
      With `--adapter typescript` on `build-unit add` and `build-unit edit`; `build-unit list`
      shows `typescript` as the build unit's adapter. — **B** (the option exists; only `csharp` is
      accepted)
   3. **What does a TypeScript build unit's code path point to?**
      A folder, a `package.json` or a TypeScript project file (OQ1). Every TypeScript project file
      it points at, or that the folder or package holds, together with the project files those point
      at inside the build unit's folder, is read as one build unit (OQ1 follow-up). — **C**
   4. **How will a wrong code path be handled?**
      A code path that isn't there, isn't a folder, `package.json` or TypeScript project file, or
      holds no TypeScript project is refused with a reason the user can read, and nothing is
      generated, as for C#. — **C**

3. **How will a TypeScript build unit's code be read?**
   1. **How will reading start?**
      The same ways as for any build unit: Generate Code or Refresh from its menu, Refresh All,
      confirming after adding it or setting its code path, and `code generate` / `code refresh-all`
      in the command-line app. — **A**
   2. **What must be on the architect's machine?**
      Node.js must be installed, and the project's packages must be installed first, the way a C#
      project must be restored (OQ7). — **C**
   3. **Which files are read?**
      Every file the project includes: TypeScript files (`.ts`, `.tsx`), plain JavaScript files,
      type-only declaration files, tests, stories and generated files (OQ6). — **C**
   4. **How will progress be shown while it reads?**
      The same loading screen and command-line log as for C#, with the same stages (Loading project,
      Reading members, Finding calls, Finding inheritance, Reading method flows). — **B** (progress
      exists; only the C# adapter reports it)
   5. **What happens when the code can't be read?**
      Code that can't be found keeps the contents from before, marked "code not found". — **A**
      If Node.js isn't installed, the packages aren't installed, or the project can't be loaded,
      the build unit is refused: nothing is generated, and the user is told to check that Node.js
      is installed and the project's packages have been installed (OQ7). — **C**

4. **How will TypeScript code fill the map's levels below the build unit?**
   1. **What counts as public?**
      Anything exported from its own file, and, inside an exported class or interface, what isn't
      marked `private` or `protected` (OQ5). — **C**
   2. **What does grouping by folder show?**
      The project's folders, the files in each, the module of each file, the types inside each
      module and the members of each type. — **C**
   3. **What does grouping by namespace show?**
      Exactly what grouping by folder shows; the choice makes no difference for TypeScript (OQ4).
      — **C**
   4. **Where do top-level functions and constants go?**
      Each file that exports anything is shown as a **module**: a type labeled «module», named after
      its file. Its exported top-level functions and constants are its members (OQ2). — **C**
   5. **What other types are there, and where do they sit?**
      Exported classes, abstract classes, interfaces, enums and type aliases (labeled «type»), each
      shown inside its file's module, like a type held inside another type (OQ2 follow-up, OQ3). A
      TypeScript namespace declaration is shown as a «namespace» inside its module, holding its own
      exported functions, constants and types like a module of its own (OQ14). — **C**
   6. **What is a member in TypeScript?**
      In a module or namespace: its exported functions and constants. In a class: methods,
      properties, fields, constructors and static members, with a getter and setter of the same
      name counted as one property. In an interface or an object-shaped type alias: its properties
      and methods; a union or other shape of type alias has no members (OQ3). In an enum: its
      values. — **C**
   7. **How are default exports and re-exports shown?**
      A default export is shown under its own name (or its file's name if it has none). Something
      exported again from another file (a re-export, such as an `index.ts` that gathers a folder's
      exports) is shown once, where it's written. — **C**
   8. **How will each type and member know where it's written?**
      Its file and the line where it's declared, as for C#, so Open in Editor works; a module opens
      at the top of its file. — **C**

5. **How will links be found in TypeScript code?**
   1. **How will "calls" links be found?**
      When a member calls a function or method, creates an object, reads or writes a property or
      constant of another, or renders a component in JSX (`<StudentList />` calls `StudentList`)
      (OQ8). — **C**
   2. **How will "inherits" and "implements" links be found?**
      A class that `extends` another inherits it; an interface that `extends` another inherits
      it; a class that `implements` an interface implements it. — **C**
   3. **How will links to other build units of the system be found?**
      From all three: a project file's references to TypeScript projects outside the build unit's
      folder, imports of packages from the same workspace, and imports of files outside the build
      unit's folder but inside the code location (OQ10). As for C#, a build unit the code uses that
      doesn't exist yet is added with its details filled in, or reused by code path. — **C**
   4. **How will external packages be found?**
      Each Node package the code imports becomes an external package, one per name and version, the
      version being the one installed. Only the types and members the code touches are kept. —
      **C**
   5. **What are the platform libraries?**
      The language's built-in types (such as `Array`, `Promise`), the browser's (such as `document`,
      `fetch`) and Node's built-in modules (such as `fs`, `path`), hidden unless View → Show
      Platform Libraries is on. React and every other Node package are ordinary external packages
      (OQ9). — **C**
   6. **How will a TypeScript frontend's calls to a C# backend show?**
      Not from the code: the frontend calls the backend over the network, which no adapter can
      see. An architect draws that link by hand, as today. — **A**

6. **How will method flows be read from TypeScript code?**
   1. **Which members have a method flow?**
      Methods, properties whose getter or setter has code, a module's or namespace's exported
      functions, and its exported constants that hold a function (`const useStudents = () => …`).
      Interface and abstract methods, constructors, plain properties and fields, other constants
      and external members have none, as for C#. — **C**
   2. **What steps are read?**
      Member uses in the order they're written; decisions (`if … else if … else`, `switch`, `?:`,
      `?.`, `??`, `??=`); loops (`for`, `for … of`, `for … in`, `while`, `do … while`); try blocks
      (`try … catch … finally`); exits (`return`, `throw`, `break`); and inner functions (arrow
      functions, function expressions, functions written inside functions). — **C**
   3. **How will non-exported helpers show?**
      A helper that isn't exported has its steps shown in line where it's called, like a private
      C# helper. — **C**
   4. **How will JSX show in a flow?**
      Rendering `<StudentList />` is a member use of `StudentList`. Inside JSX, `{loading &&
      <Spinner />}` and `{a || <B />}` are decisions, though `&&` and `||` still aren't anywhere
      else (OQ8). — **C**
   5. **How will array iterating methods show?**
      A call to an array iterating method with a callback, such as `items.map(i => <Row … />)`, is
      a loop holding the callback's steps, everywhere, not only in JSX (OQ8, OQ13). — **C**
   6. **How will calls through an interface show?**
      As a decision over every implementation the system knows of, as for C#. — **B** (works for
      C# only)

7. **How will an architect view a TypeScript build unit?**
   Exactly as a C# one once it's read: drilling in and expanding, both groupings, platform
   libraries, package groups, method flows, highlights, and Open in Editor. — **A**

8. **How will a planner plan changes in a TypeScript build unit?**
   1. **Which kinds can be planned?**
      The kinds the TypeScript adapter reads: module, class, abstract class, interface, enum, type
      alias and namespace, and their members, listed in the plan palette and by `code kinds`. Each
      takes the details C#'s matching kind takes where TypeScript has them (such as a method's
      parameters and return type, or a class's base and interfaces), and nothing TypeScript-only
      (OQ12). — **B** (planning exists; kinds come only from the C# adapter)
   2. **How will a planned TypeScript item be named?**
      By its name; a planned function or method with its parameter types, as for C#. — **A**

9. **How will the command-line app's reference describe the new adapter?**
   Wherever it lists adapter IDs, it lists `typescript` next to `csharp`. — **B**

## Domain model

**Concepts**

| Concept | Status |
|---|---|
| Language Adapter | documented |
| Build Unit | documented |
| Code Location | documented |
| Namespace | documented |
| Code Folder | documented |
| Code File | documented |
| Module | new |
| Type | documented |
| Member | documented |
| Integration | documented |
| Integration Pattern | documented |
| External Package | documented |
| Package Group | documented |
| Method Flow | documented |
| Member Use | documented |
| Decision | documented |
| Loop | documented |
| Try Block | documented |
| Exit | documented |
| Inner Function | documented |
| Plan | documented |
| Code Editor | documented |

The TypeScript adapter is one more Language Adapter, not a new concept. Exported, top-level
function, TypeScript project file and array iterating method are terms of the language, kept in
**Terms used below**.

**Behavior**

- **Picking the adapter (2)**: an architect or agent picks the TypeScript Language Adapter for a
  Build Unit and sets its code path inside the Code Location. *Policy*: only a folder, a
  `package.json` or a TypeScript project file is accepted, and only if it holds a TypeScript
  project. *Policy*: the project files it points at, or holds, inside the build unit's folder are
  all one build unit. *Policy*: different build units of one system can use different adapters,
  so the MiRead frontend reads TypeScript while the rest reads C#.
- **Reading the code (3)**: the TypeScript adapter reads every file the Build Unit's project
  includes. *Event*: only when someone generates or refreshes the build unit. *Policy*: it only
  reads code, never changes it. *Policy*: only if Node.js and the project's packages are installed;
  otherwise nothing is generated and the user is told what to check.
- **Filling the levels (4)**: the adapter finds Code Folders and Code Files, one Module per file
  that exports anything, the Types inside each Module, and their Members. *Policy*: only exported
  items count, and, in classes and interfaces, only what isn't private or protected. *Policy*:
  grouping by namespace shows the same as grouping by folder. *Policy*: a type alias has members
  only when it's object-shaped.
- **Finding links (5)**: the adapter finds "calls", "inherits" and "implements" Integrations
  between Types and Members, "source reference" links to other Build Units, and External Packages
  the code uses. *Policy*: rendering a component in JSX is a call. *Policy*: a link to another
  build unit comes from a project reference, a workspace package or a file outside the build unit's
  folder. *Policy*: only touched types and members of an external package are kept. *Policy*: the
  language's, the browser's and Node's built-ins are platform libraries, hidden unless shown.
- **Reading method flows (6)**: the adapter reads each function's Method Flow: Member Uses,
  Decisions, Loops, Try Blocks, Exits and Inner Functions. *Policy*: non-exported helpers are read
  in line. *Policy*: rendering a component is a member use; `&&` and `||` inside JSX are decisions;
  a call to an array iterating method is a loop.
- **Viewing and planning (7, 8)**: the architect views the result, opens items in the Code Editor
  and plans changes in a Plan, with the kinds the TypeScript adapter offers and the details mapped
  from C#'s.

## Domain changes

- **Adds** Module (from 4.4, 4.5): a file of TypeScript code that exports anything, shown as a type
  labeled «module» named after its file, holding the file's exported functions and constants as
  members and its exported classes, interfaces, enums, type aliases and namespaces as types inside
  it.
  `/mich-docs-init-domain-concept "Module" Map/Code`
- **Redefines** Language Adapter (from 1, 2, 3, 5)
  - `adapters/language-adapter.md`:
    - **Definition**: "The C# adapter is the first and, for now, the only one" becomes "The C# and
      TypeScript adapters ship with the app."
    - **Also known as**: add the TypeScript adapter, ID `typescript`, name "TypeScript".
    - **Rules**: add the TypeScript adapter's rules: its code path is a folder, `package.json` or
      TypeScript project file, read with the project files it points at inside the build unit's
      folder as one build unit; a path that isn't one, or holds no TypeScript project, is refused
      with a reason; it needs Node.js and the project's packages installed, or the user is told to
      check them; it reads every file the project includes, tests, stories, generated, JavaScript
      and declaration files too; public means exported; rendering a component in JSX is a call;
      links to other build units come from project references, workspace packages and imports of
      files outside its folder; its platform libraries are the language's, the browser's and Node's
      built-ins.
    - **Watch out**: drop "the C# adapter is the only one".
    - **Related**: add **finds** [Module](../map/code/module.md).
  - **README.md**: the entry's "C# is the first" becomes "C# and TypeScript come with the app", and
    its list of what it finds adds modules.
  - **ontology.ttl**: add the arrow Language Adapter **finds** Module.
- **Redefines** Build Unit (from 2.3, 2.4, 3)
  - `map/build-unit.md`:
    - **Definition**: "such as a .NET project" becomes "such as a .NET project or a TypeScript
      project"; drop "Only C# is read for now; a build unit in another language has nothing below
      it."
    - **Rules**: next to "A C# build unit's code path must point to a project file", add "A
      TypeScript build unit's code path must point to a folder, a `package.json` or a TypeScript
      project file."
  - **README.md**, **ontology.ttl**: no change.
- **Redefines** Type (from 4.1, 4.5)
  - `map/code/type.md`:
    - **Definition**: the kinds become per language; add TypeScript's: module, class, abstract
      class, interface, enum, type alias and namespace. A TypeScript type sits inside its file's
      [Module](module.md), except the module itself, which sits in its Code File.
    - **Also known as**: add «module», «type» and «namespace».
    - **Rules**: in TypeScript, public means exported from its file. An object-shaped type alias
      holds its properties as members; any other type alias holds none.
    - **Watch out**: the «namespace» type of TypeScript is a type, not the
      [Namespace](namespace.md) grouping.
    - **Related**: add **is part of** [Module](module.md) — in TypeScript.
  - **README.md**: the entry's kind list adds module, type alias and namespace.
  - **ontology.ttl**: handled by adding Module (Module **is a** Type, **holds** Type).
- **Redefines** Member (from 4.6, 6.1)
  - `map/code/member.md`:
    - **Definition**: add a module's or namespace's exported functions and constants.
    - **Also known as**: add «function».
    - **Rules**: in TypeScript, members of classes and interfaces marked `private` or `protected`
      aren't shown; a getter and setter of the same name are one property. A module's functions and
      its constants holding a function can be scoped into to see their method flow.
  - **README.md**: the entry's list of member kinds adds functions and constants of a module.
  - **ontology.ttl**: no change.
- **Redefines** Namespace (from 4.3, 4.5)
  - `map/code/namespace.md`:
    - **Rules**: for a TypeScript build unit, grouping by namespace shows exactly what grouping by
      folder shows.
    - **Watch out**: a TypeScript namespace declaration is shown as a «namespace»
      [Type](type.md) inside its module, not as this grouping.
  - **README.md**, **ontology.ttl**: no change.
- **Redefines** Code File (from 4.2)
  - `map/code/code-file.md`:
    - **Definition**: in TypeScript, a file that exports anything holds one
      [Module](module.md), which holds its types.
    - **Rules**: "Only files that hold a public type are shown" also counts a TypeScript file with
      any export.
    - **Related**: add **holds** [Module](module.md).
  - **README.md**: no change.
  - **ontology.ttl**: add the arrow Code File **holds** Module (if the init skill doesn't).
- **Redefines** External Package (from 5.4, 5.5)
  - `map/external-package.md`:
    - **Definition**: "such as a NuGet package" becomes "such as a NuGet or Node package";
      platform libraries include the language's, the browser's and Node's built-ins for
      TypeScript.
    - **Rules**: a Node package's version is the one installed.
  - **README.md**, **ontology.ttl**: no change.
- **Redefines** Method Flow (from 6.1)
  - `map/code/flow/method-flow.md`:
    - **Definition** and **Rules**: "Only a method, a property with code behind its getter or
      setter, or an operator" adds "or a module's exported function or constant holding a
      function".
  - **README.md**: the entry adds module functions.
  - **ontology.ttl**: no change.
- **Redefines** Member Use (from 6.4)
  - `map/code/flow/member-use.md`:
    - **Rules**: rendering a component in JSX is a use of it.
  - **README.md**, **ontology.ttl**: no change.
- **Redefines** Decision (from 6.2, 6.4)
  - `map/code/flow/decision.md`:
    - **Rules**: "`&&` and `||` aren't decisions" adds "except inside TypeScript JSX, where
      `{a && <X />}` and `{a || <X />}` are".
  - **README.md**: the entry adds `&&` and `||` in JSX.
  - **ontology.ttl**: no change.
- **Redefines** Loop (from 6.2, 6.5)
  - `map/code/flow/loop.md`:
    - **Definition** and **Rules**: add TypeScript's `for … of` and `for … in`, and a call to an
      array iterating method with a callback, which holds the callback's steps.
  - **README.md**, **ontology.ttl**: no change.
- **Redefines** Inner Function (from 6.2)
  - `map/code/flow/inner-function.md`:
    - **Definition**: "a lambda, a local function or a query expression" adds "an arrow function
      or a function expression". A callback passed to an array iterating method isn't one; its
      loop holds its steps.
  - **README.md**: the entry adds arrow functions and function expressions.
  - **ontology.ttl**: no change.

## Non-functional requirements

- **C# keeps working exactly as it does.** (Implied by "alongside the C# adapter".) Existing C#
  build units, including MiRead's, read and show the same as today.
- **Reading never changes the code.** (From the Language Adapter's documented rule that adapters
  only read code.)

## Open questions

- **OQ1** (2.3, 2.4): What does a TypeScript build unit's code path point to: a TypeScript project
  file (`tsconfig.json`), a `package.json`, or a folder?
  - **Answer:** Any of them: a folder, a `package.json` or a TypeScript project file.
  - **Follow-up:** When the project file only points at others (as MiRead's does), or the folder or
    package holds several, what's read?
    - **Answer:** All of them, together, as one build unit. (Project files outside the build unit's
      folder are links to other build units instead, per OQ10.)
- **OQ2** (4.4, 4.5, 4.6, 6.1): Where do exported top-level functions and constants go?
  - **Answer:** Each file is shown as a «module» type holding them as members.
  - **Follow-up:** Where do the file's exported classes, interfaces, enums and type aliases go?
    - **Answer:** Inside the module, like a type held in another type. Every file with an export
      has a module.
- **OQ3** (4.5, 4.6): Are type aliases types, and are their fields members?
  - **Answer:** Each exported type alias is a type labeled «type». An object-shaped one's fields
    are its members; a union or other shape has none.
- **OQ4** (4.3): What does grouping by namespace show for a TypeScript build unit?
  - **Answer:** Exactly what grouping by folder shows.
- **OQ5** (4.1): Is "public" anything exported from its file, or only what the project exports?
  - **Answer:** Anything exported from its file, plus class members not marked private or
    protected.
- **OQ6** (3.3): Are tests, stories, generated files, JavaScript files and declaration files read?
  - **Answer:** Yes, all of them.
- **OQ7** (1, 3.2, 3.5): What must be on the machine, and what if packages aren't installed?
  - **Answer:** Node.js must be installed, and the project's packages must be installed first;
    otherwise the build unit is refused with a reason, like an unrestored C# project.
- **OQ8** (5.1, 6.4, 6.5): How is JSX read?
  - **Answer:** `<X />` is a call and a member use; `{a && <X />}` and `{a || <X />}` are decisions;
    `.map(…)` and similar are loops.
- **OQ9** (5.5): What are TypeScript's platform libraries?
  - **Answer:** The language's built-in types, the browser's and Node's built-in modules. React and
    every other Node package are ordinary external packages.
- **OQ10** (5.3): How are links to other build units found?
  - **Answer:** All three ways: project references, workspace packages and imports of files outside
    the build unit's folder.
- **OQ11** (1): Does the TypeScript adapter ship with the app or install separately?
  - **Answer:** It ships with the app.
- **OQ12** (8.1): What extra details does each TypeScript kind take when planned?
  - **Answer:** The details C#'s matching kinds take, where TypeScript has them; nothing
    TypeScript-only.
- **OQ13** (6.5): Are array iterating methods loops everywhere, or only when they render JSX?
  - **Answer:** Everywhere.
- **OQ14** (4.5): How is a TypeScript namespace declaration shown?
  - **Answer:** As a «namespace» inside its file's module, holding its own exported functions,
    constants and types like a module of its own.

## Completion checks

- [x] C1 every breakdown question has an answer, or an open question that asks for it.
- [x] C2 every domain concept in the breakdown is in the **Domain model**.
- [x] C3 every concept the request adds, renames, redefines or retires is in **Domain changes**,
  and nothing else is.
- [x] C4 every open question has an answer.
- [x] C5 nothing in the outcome cites or refers to code or parts of the codebase.

**Fixed while checking:** the answers to OQ1 and OQ10 seemed to clash: OQ1 reads every project file
something points at as one build unit, and OQ10 makes project references links to other build
units. They're kept apart by place: project files inside the build unit's folder are part of it,
and ones outside it are other build units. Module became a firm new concept (OQ2). Code File,
Method Flow, Member Use, Decision and Loop were added to **Domain changes**, since the answers
change their rules. Exit was taken out, since TypeScript's exits are the same as C#'s. OQ13 and
OQ14 were added and answered, since OQ8 and OQ4 left those cases open. TypeScript file names and
syntax are kept: they're the language's own words that architects use, not this product's code.
