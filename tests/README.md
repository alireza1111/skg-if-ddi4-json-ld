# Validation results

Tested on 2026-12-03 in the [JSON-LD Playground](https://json-ld.org/playground/), which runs jsonld.js (JSON-LD 1.1), with these remote contexts:

- SKG-IF `https://w3id.org/skg-if/context/1.1.0/skg-if.json` (JSON-LD 1.1, `@protected: true`)
- SKG-IF API `https://w3id.org/skg-if/context/1.0.0/skg-if-api.json`
- DDI Lifecycle 4.0 public review `https://docs.ddialliance.org/DDI-Lifecycle/dev/output/lifecycle40.context.jsonld`

## Positive test: `positive-inline-extension.jsonld`

This is the extended example with the extension context inlined, because the extension context isn't published on GitHub Pages yet.

**Result: expands without errors.**

- SKG-IF terms keep their SKG-IF meaning outside `ddi_study`: `name` becomes `foaf:name`, `description` becomes `dcterms:description`, `titles` becomes `dcterms:title`, and the product is typed `fabio:Work` and `fabio:Dataset`.
- `ddi_study` expands to `https://alireza1111.github.io/skg-if-ddi4-json-ld/ns#ddiStudy`.
- Inside `ddi_study`, every term expands into `https://rdf-vocabulary.ddialliance.org/lifecycle#`, including the type: `@type: StudyUnit` becomes `lifecycle#StudyUnit`, and the properties are `abstract`, `agency`, `analysisUnit/stringValue`, `citation/title`, `id`, `kindOfData/stringValue`, `universeReference` (an IRI), `urn` and `version`.

## Negative test: `negative-top-level-ddi-context.jsonld`

This loads the DDI 4 context at the top level, next to the SKG-IF contexts.

**Result: fails, as expected:**

```
jsonld.SyntaxError: Invalid JSON-LD syntax; tried to redefine a protected term.
```

The DDI 4 context defines `description` and `name`, which the SKG-IF context protects.

## Conclusion

The DDI 4 context can't be combined with SKG-IF at the top level, but it works as a **property-scoped context** on a single new term (`ddi_study`). JSON-LD 1.1 lets a property-scoped context override protected terms inside that property only.

## Not yet tested

- Other processors (pyld, dotNetRDF, Titanium, rdflib)
- RDF comparison: whether the extended response contains all triples of the plain response
- Validation of the `StudyUnit` against the DDI 4.0 PR SHACL shapes
