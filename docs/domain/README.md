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

- Integration
  - [Integration](integration/integration.md) — a link a user makes by hand from a source integration point on one build unit or system to a target integration point on another, following a pattern.
  - [Integration Pattern](integration/integration-pattern.md) — how two parts work together: the source point → target point pairs it connects, and whether it blocks loops; "package reference" and "calls out to" come built in.
  - [Source Integration Point](integration/source-integration-point.md) — where a link starts on an item; "package manager" and "source reference" are on every build unit; "system dependency" is on every system.
  - [Target Integration Point](integration/target-integration-point.md) — where a link ends on an item; "package" and "source code" are on every build unit; "system dependency target" is on every system.
- Map
  - [Actual State](map/actual-state.md) — what a system looks like now, as opposed to what a plan proposes.
  - [Build Unit](map/build-unit.md) — a part of a component that stands for one unit of code the language builds, added by hand with an optional path to its code.
  - [Component](map/component.md) — a deployable part of a system, added by hand on the System level of the map and drilled into to see its build units.
  - [External System](map/external-system.md) — a system the open system doesn't own but interacts with, such as an outside service or another team's system, added by hand in the world view and kept with the open system, with nothing below it.
  - [System](map/system.md) — a user-defined system, set up by hand to plan changes against, shown as a box in the world view and drilled into to see its components.
- Storage
  - [Code Location](storage/code-location.md) — where a system's code lives, kept on one machine as a full path or shared with the system as a path relative to its folder.
  - [System Folder](storage/system-folder.md) — the folder that holds one system's details, actual state and plans, and that people share to give someone the system.

## Ontology Graph

`ontology.ttl` holds the same concepts in OWL: each concept is a class, "is a" is a subclass, and every other relationship is a labeled arrow from one concept to another. It deliberately uses only these simple parts of OWL, so it reads as a plain diagram even for people who don't know OWL. The `mich-docs-init-domain-concept` skill and the domain-docs sync keep it up to date, following the rules in `.claude/skills/mich-docs-init-domain-concept/ontology-format.md`.

To render the `ontology.ttl` file as a graph, import it into a free web service like https://service.tib.eu/webvowl that renders OWL documents (`.ttl`) files. For that specific web service, you can edit it in the browser and save it by exporting it and overwriting the original file with the export.

It is strongly recommended not to use unions in the `.ttl` file. Some renderers like the one in the example above have difficulties with that feature.