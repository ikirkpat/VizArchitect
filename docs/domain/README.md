# Ontology

This directory contains ontology documentation for the product. The documentation primarily exists as a set of `.md` files but there is an `ontology.ttl` file to represent it as a graph as well.

Each domain concept has its own `.md` file, named after the concept and written from `concept.md.template`. Concepts are grouped into folders by domain area, and an area that's part of a larger one is a folder inside the larger area's folder: the Benchmark Assessment concept in the `Assessment/Benchmarks` area is `assessment/benchmarks/benchmark-assessment.md`.

## Concepts

<!-- One bullet per domain area, nested to match the folders. Under each area, list its concepts first and then its child areas, each in alphabetical order:
- Area name
  - [Concept name](area-name/concept-name.md) — what the concept is, in one phrase.
  - Child area name
    - [Concept name](area-name/child-area-name/concept-name.md) — what the concept is, in one phrase.
-->

- Adapters
  - [Language Adapter](adapters/language-adapter.md) — the part of the product, picked for each build unit, that reads one language's code into the namespaces or folders, files, types and members below the build unit, finds the links between them, notes where each type and member is written, and reads each method's flow, and in TypeScript each file's module; C# and TypeScript come with the app.
- Integration
  - [Integration](integration/integration.md) — a link a user makes by hand, or that's found in the code, from a source integration point on one build unit or system to a target integration point on another, or between two regions, following a pattern; "calls", "inherits" and "implements" links join types and members.
  - [Integration Pattern](integration/integration-pattern.md) — how two parts work together: the source point → target point pairs it connects, whether it blocks loops, and the pattern its links roll up into; "package reference", "calls out to", "calls", "inherits", "implements", "references", "references code in", "depends on" and "results in calls to" come built in.
  - [Source Integration Point](integration/source-integration-point.md) — where a link starts on an item; "package manager" and "source reference" are on every build unit; "system dependency" is on every system; "reference" is on every type and member, "derived" and "type" on every type; "referrer" is on every code-level item, build unit, external package, package group and component; "dependent region" and "calling region" are on every region.
  - [Target Integration Point](integration/target-integration-point.md) — where a link ends on an item; "package" and "source code" are on every build unit; "system dependency target" is on every system; "target" is on every type and member, "base" and "interface" on every type; "referenced" is on every code-level item, build unit, external package, package group and component; "needed region" and "called region" are on every region.
- Map
  - [Actual State](map/actual-state.md) — what a system looks like now, as opposed to what a plan proposes.
  - [Build Unit](map/build-unit.md) — a part of a component that stands for one unit of code the language builds, added by hand (or automatically when other code uses it) and movable to another component at any time, with a path to its code that its language adapter reads into its namespaces or folders, files, types and members.
  - [Component](map/component.md) — a deployable part of a system, added by hand on the System level of the map and drilled into to see its build units.
  - [External Package](map/external-package.md) — code a build unit uses that the open system doesn't own, one per package and version, shown in gray with only the types and members the system's code touches, or a plan says it will.
  - [External System](map/external-system.md) — a system the open system doesn't own but interacts with, such as an outside service or another team's system, added by hand in the world view and kept with the open system, with nothing below it.
  - [Package Group](map/package-group.md) — a named set of external packages an architect or agent puts together by hand, drawn as one gray box (closed at first) that lines into its packages roll up to, so the map can treat them as one unit.
  - [Region](map/region.md) — a named, colored part of a system's architecture, such as a layer, added by hand to hold nodes and other regions; solid, hollow so it can surround another, or a sub-region fitted into the one around it, with its position, rotation and size saved for each map level.
  - [System](map/system.md) — a user-defined system, set up by hand to plan changes against, shown as a box in the world view and drilled into to see its components.
  - Code
    - [Code File](map/code/code-file.md) — one file of a build unit's code, holding the types written in it, shown when a map window is grouped by folder.
    - [Code Folder](map/code/code-folder.md) — a folder of a build unit's code on disk, which can hold other folders and files, shown when a map window is grouped by folder.
    - [Folded Box](map/code/folded-box.md) — one box drawn on a code level in place of a run of open boxes that each show only the next, listing each level on its own indented line and showing the last level's contents, each line still acting as its level's own box.
    - [Member](map/code/member.md) — something public or internal inside a type, such as a method, property, field, constructor, event, indexer, operator or enum value, or a TypeScript module's function or constant, which can call and be called and has nothing below it on the map, though a method, property with code, operator or module function can be scoped into to see its method flow.
    - [Module](map/code/module.md) — a TypeScript file that exports anything, shown as a «module» type named after the file, holding its exported functions and constants as members and its exported types inside it.
    - [Namespace](map/code/namespace.md) — a logical group of types that a build unit's code declares, which can hold other namespaces, shown when a map window is grouped by namespace.
    - [Type](map/code/type.md) — a public or internal class, abstract class, struct, interface, record, enum or delegate (or in TypeScript a module, type alias or namespace) in a build unit's code or touched in an external package, which holds members and can call, be called, inherit and implement.
    - Flow
      - [Decision](map/code/flow/decision.md) — one whole `if … else if … else` chain, `switch`, `?:`, `?.` or `??` in a method's code, or `&&` / `||` in TypeScript JSX, or a call to an interface or overridable method, with a branch per condition or implementation.
      - [Exit](map/code/flow/exit.md) — a spot where a method leaves early, through `return`, `throw` or `break`.
      - [Inner Function](map/code/flow/inner-function.md) — a lambda, local function or query expression, or a TypeScript arrow function or function expression, shown only in method flows as a member of the type it's written in, named with its declaring method as a prefix.
      - [Loop](map/code/flow/loop.md) — a part of a method's code that repeats, holding the steps inside it.
      - [Member Use](map/code/flow/member-use.md) — one spot in a method's code where it calls a method or operator, creates an object, or reads or writes a property, field or event, in the order it's written.
      - [Method Flow](map/code/flow/method-flow.md) — what happens when a method, property with code, operator or TypeScript module function runs, shown by scoping into it: its steps fanning out in written order, each used member expanding into its own flow until it reaches an external member or arrows back to one further up the same path; editable in a plan.
      - [Try Block](map/code/flow/try-block.md) — a `try … catch … finally` in a method's code, with the normal path, each catch and the `finally` as its branches.
- Planning
  - [Plan](planning/plan.md) — a named set of proposed changes to one system, kept in a plan file (in its system folder by default, or anywhere a planner saves it) as a difference from its actual state, which a planner starts, changes and deletes and a reviewer opens to see the system as if the changes were built and to comment on it.
  - [Plan Change](planning/plan-change.md) — one thing a plan adds, removes, modifies, renames or moves on the map, or changes in a method's flow, marked by its plan status, shown in that status's color on the map and in the plan's change list, and flagged when it no longer lines up with the actual state.
  - [Recent Plans](planning/recent-plans.md) — the plan files kept outside a system's plans folder that this machine opened, started, saved or copied most recently for that system, up to 10, listed with the system's plans by both apps.
  - Feedback
    - [Comment](planning/feedback/comment.md) — the note that starts a thread, made on one or more nodes and connections of a plan, or inside the node or world view being viewed.
    - [Note](planning/feedback/note.md) — a piece of feedback written in a plan, a comment or a reply, holding its Markdown text, its author (an email or login name, and whether an agent or a person wrote it), when it was written and when it was last edited.
    - [Reply](planning/feedback/reply.md) — a note added to the end of a thread, answering the notes before it.
    - [Thread](planning/feedback/thread.md) — a conversation kept in a plan, made of one comment and its replies in the order they were written, shown only while at least one of its comment's nodes or connections can still be found.
- Storage
  - [Code Artifacts Folder](storage/code-artifacts-folder.md) — the folder on one machine that holds one system's code artifacts while the system is set to This machine only, found by the path to its system file in that machine's own list, picked by default and changeable in Edit System.
  - [Code Artifacts Storage](storage/code-artifacts-storage.md) — a system's choice of where everything read from its code, and its package groups, is saved: on each machine only, or in the system's files for everyone who gets its folder.
  - [Code Location](storage/code-location.md) — where a system's code lives, kept on one machine as a full path or shared with the system as a path relative to its folder.
  - [Edit Lock](storage/edit-lock.md) — which app may change a system right now: one app at a time holds it, and while one does, every other app can only read the system and add, edit or delete notes on a plan.
  - [Plan File](storage/plan-file.md) — the `.vap` file that holds one plan and its threads, kept in its system folder's plans folder or anywhere a planner saves it, pointing by a relative path to the system file it belongs to, which is only the default system to open it with.
  - [System File](storage/system-file.md) — the one `.vas` ("VizArchitect System") file at the top of a system folder, named after the system's ID, that describes the system and that people open to open it.
  - [System Folder](storage/system-folder.md) — the folder that holds one system's system file, details, actual state (its code artifacts only when set to This system's files) and the plans saved in it, worked on by the desktop and command-line apps, one at a time, and that people share to give someone the system.
- Tools
  - [Code Editor](tools/code-editor.md) — the app on the architect's machine where they read and change code, picked once per machine (or the computer's default app until they do), which the product opens a build unit's, code file's, type's or member's file in, at the line where it's written.
- Workspace
  - [Architectural Shape View](workspace/architectural-shape-view.md) — the layer of the map that shows regions and their connections, turned on or off for each map window; never saved.
  - [Change List View Mode](workspace/change-list-view-mode.md) — how a map window's plan change list lays out its entries: Structured (the tree that follows the map), Compact (that tree with runs of single entries folded onto one line with their path) or Minimal (a flat list of only the entries the plan changes itself); kept per window, with the last one picked remembered on the machine.
  - [Map Tab](workspace/map-tab.md) — one view of the open system inside a map window, scoped into a single node or the world view and named after it, with its own back/forward history, selection, pan and zoom; never saved.
  - [Map Window](workspace/map-window.md) — a desktop app window onto the open system holding an ordered row of map tabs and its own View choices, per-box view actions and plan changes panel; the primary window has File and Edit and its closing exits the app, a secondary one is split off from another.

## Ontology Graph

`ontology.ttl` holds the same concepts in OWL: each concept is a class, "is a" is a subclass, and every other relationship is a labeled arrow from one concept to another. It deliberately uses only these simple parts of OWL, so it reads as a plain diagram even for people who don't know OWL. The `mich-docs-init-domain-concept` skill and the domain-docs sync keep it up to date, following the rules in `.claude/skills/mich-docs-init-domain-concept/ontology-format.md`.

To render the `ontology.ttl` file as a graph, import it into a free web service like https://service.tib.eu/webvowl that renders OWL documents (`.ttl`) files. For that specific web service, you can edit it in the browser and save it by exporting it and overwriting the original file with the export.

It is strongly recommended not to use unions in the `.ttl` file. Some renderers like the one in the example above have difficulties with that feature.