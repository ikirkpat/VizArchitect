# Ontology Format

How to write domain concepts into `docs/domain/ontology.ttl`, the OWL version of the domain docs,
written in Turtle. The file exists so people can see the domain as a graph, for example in
[WebVOWL](https://service.tib.eu/webvowl). Most people who open it don't know OWL, so it uses only
a small, plain subset: **concepts are boxes, relationships are labeled arrows, and "is a" is the
only kind of hierarchy.** If something can't be said in that subset, leave it to the concept's
Markdown doc.

## What to use

| Domain docs | OWL | Notes |
|---|---|---|
| A concept | `owl:Class` | With an `rdfs:label` and an `rdfs:comment`. |
| **is a** | `rdfs:subClassOf` | Between two named classes. |
| Any other relationship (**has many**, **has one**, **belongs to**, **is part of**, **replaces**, ...) | `owl:ObjectProperty` | With an `rdfs:label`, one `rdfs:domain`, and one `rdfs:range`, each a named class. |

Use only these, plus the `owl:Ontology` header and `rdfs:label`/`rdfs:comment` annotations.

## What not to use

Don't use any of these, even where they'd be more precise:

- **Unions**, intersections, and complements (`owl:unionOf`, `owl:intersectionOf`,
  `owl:complementOf`). Free renderers such as WebVOWL draw them badly or not at all.
- **Restrictions** of any kind: `owl:Restriction`, `owl:someValuesFrom`, `owl:allValuesFrom`,
  `owl:hasValue`, and cardinalities. Say how many in the property's label instead ("has many").
- `owl:equivalentClass`, `owl:disjointWith`, `owl:inverseOf`, property chains, and property
  characteristics (`owl:FunctionalProperty`, `owl:TransitiveProperty`, ...).
- **Blank nodes** (`[ ... ]`) and **RDF lists** (`( ... )`).
- **Data properties** (attributes like a name or a date), **individuals**, and **imports**. The
  graph shows concepts and how they relate, not their fields or their data.
- **Domain areas** as classes. Areas are folders in the docs, not concepts; they're comments in
  this file (see [Layout](#layout)).

## Naming

- **Classes** — the concept's name from its doc, in UpperCamelCase: Benchmark Assessment →
  `:BenchmarkAssessment`. Its `rdfs:label` is the name as the doc writes it.
- **Object properties** — the relationship and its target, in lowerCamelCase:
  `:hasBenchmarkResults`, `:belongsToAssessmentWindow`. If that name is already used with a
  different domain, put the domain class's name in front: `:benchmarkAssessmentHasResults`. Its
  `rdfs:label` is the relationship in plain words, as the docs say it: `"has many"`,
  `"belongs to"`, `"replaces"`. That's the text shown on the arrow.
- **Comments** — a class's `rdfs:comment` is one sentence saying what the concept is, taken from
  its doc. Don't add comments to properties unless the label alone would mislead.

## One arrow per relationship

The docs list each relationship on both concepts (**has many** on one side, **belongs to** on the
other). The ontology draws it **once**, so the graph doesn't show two arrows between the same
boxes:

- For a whole-and-part or owner-and-owned relationship, draw it from the whole or owner to the
  part: `:BenchmarkAssessment :hasBenchmarkResults :BenchmarkResult`, not also
  `:BenchmarkResult :belongsToBenchmarkAssessment ...`.
- For any other relationship, draw it in the direction its docs state it most naturally
  (`:NewPlan` **replaces** `:OldPlan`).
- **is a** is always `rdfs:subClassOf`, never a property.

Only relate classes that are in the file. When a related concept isn't documented yet, leave the
relationship out; it's added when that concept is documented.

## Layout

Keep the file in this order, so a person reading the text can find things:

1. The prefixes and the `owl:Ontology` header, as the file starts.
2. **Concepts**, grouped by domain area. Start each area with a comment naming it the way the
   domain README does, with slashes for a child area (`# Assessment/Benchmarks`). Order the areas
   as the README does, and the classes in each area alphabetically.
3. **Relationships**: every object property, alphabetical by name.

Keep the namespace and prefixes the file already uses. If the file doesn't exist yet, create it
starting from this header:

```turtle
@prefix : <http://example.org/domain#> .
@prefix owl: <http://www.w3.org/2002/07/owl#> .
@prefix rdf: <http://www.w3.org/1999/02/22-rdf-syntax-ns#> .
@prefix rdfs: <http://www.w3.org/2000/01/rdf-schema#> .

<http://example.org/domain> a owl:Ontology ;
    rdfs:label "Domain Ontology" .

# ---------------------------------------------------------------------------------------------
# Concepts
# ---------------------------------------------------------------------------------------------

# ---------------------------------------------------------------------------------------------
# Relationships
# ---------------------------------------------------------------------------------------------
```

## Example

From another project; use it for form, never for content.

```turtle
# ---------------------------------------------------------------------------------------------
# Concepts
# ---------------------------------------------------------------------------------------------

# Assessment
:Assessment a owl:Class ;
    rdfs:label "Assessment" ;
    rdfs:comment "Any test given to students to measure what they know." .

# Assessment/Benchmarks
:BenchmarkAssessment a owl:Class ;
    rdfs:subClassOf :Assessment ;
    rdfs:label "Benchmark Assessment" ;
    rdfs:comment "A short test given to every student three times a year to check they're on track for their grade." .

:BenchmarkResult a owl:Class ;
    rdfs:label "Benchmark Result" ;
    rdfs:comment "One student's score on one benchmark assessment." .

# ---------------------------------------------------------------------------------------------
# Relationships
# ---------------------------------------------------------------------------------------------

:hasBenchmarkResults a owl:ObjectProperty ;
    rdfs:label "has many" ;
    rdfs:domain :BenchmarkAssessment ;
    rdfs:range :BenchmarkResult .
```

## Changing the file

- **Adding a concept** — add its class under its area, creating the area's comment if it's new,
  then its **is a** links and its relationships to concepts already in the file.
- **Renaming a concept** — rename its class everywhere it appears (its definition, every
  `rdfs:subClassOf`, `rdfs:domain`, and `rdfs:range`), update its `rdfs:label`, and rename any
  property whose name includes the old name.
- **Changing a concept** — update its `rdfs:comment`, and add, remove, or change its **is a**
  links and relationships to match its doc.
- **Moving a concept to another area** — move its class under the new area's comment.
- **Removing a concept** — remove its class, every `rdfs:subClassOf` naming it, and every
  property whose domain or range is it. Remove an area's comment when it has no classes left.

## Checking the file

- It parses as Turtle. If a parser is available (`python3 -c "import rdflib"`, `riot`, or
  `rapper`), parse it; otherwise check that every statement ends with `.` and every prefix used is
  declared.
- It uses nothing from [What not to use](#what-not-to-use).
- Every class has a matching concept doc, and every relationship matches a relationship in the
  docs of both concepts.
