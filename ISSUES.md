# Starting issues

Opened as GitHub issues [#1](https://github.com/alireza1111/skg-if-ddi4-json-ld/issues/1) to [#6](https://github.com/alireza1111/skg-if-ddi4-json-ld/issues/6), [listed here](https://github.com/alireza1111/skg-if-ddi4-json-ld/issues). Section numbers match the issue numbers.

---

## 1. Validate the examples with a JSON-LD processor

Run both files in `examples/` through a JSON-LD 1.1 processor (e.g. the JSON-LD Playground, pyld, jsonld.js or dotNetRDF).

- [x] `product-skg-if-ddi4.jsonld` expands without a protected-term error, even though the DDI 4 context redefines `description` and `name` inside `ddi_study`
- [x] `ddi_study` expands to the intended IRI, and the terms inside it expand to `https://rdf-vocabulary.ddialliance.org/lifecycle#`
- [ ] Compared as RDF (e.g. canonical N-Quads), the extended response contains **all** triples of the plain response, plus only the DDI triples
- [ ] Optional: validate the `StudyUnit` against the DDI 4.0 PR SHACL shapes (`lifecycle40.shacl.ttl`)
- [x] Document the result (`tests/README.md`; jsonld.js only so far)
- [ ] Repeat with at least one other processor (pyld, dotNetRDF or Titanium)

## 2. Confirm the context pattern, and add a negative test

The SKG-IF context is `@protected`, and the DDI 4 context defines `description` and `name`, which SKG-IF also protects.

- [x] Loading the DDI 4 context at the top level fails, as a negative test (`tests/negative-top-level-ddi-context.jsonld`)
- [x] The property-scoped context on `ddi_study` works (`tests/positive-inline-extension.jsonld`)
- Note any processor that behaves differently

## 3. Profile-based delivery in the Accept header

As suggested in #30, deliver the DDI 4 extension only when the client asks for it:

`Accept: application/ld+json; profile="<IRI>"`

- Decide the profile IRI (the extension context URL, a w3id.org IRI, or something else)
- Decide what `/products` list responses return with the profile
- Response headers: `Content-Type` with the profile, plus `Vary: Accept`
- What happens with an unknown profile (fall back to plain SKG-IF?)

## 4. Choose the study-level DDI 4 properties

The current example uses `citation/title`, `abstract`, `kindOfData`, `analysisUnit` and `universeReference` from the DDI 4.0 PR `StudyUnit`.

- Compare with what the OSTrails DDI-C 2.5 mapping already puts into SKG-IF, to avoid duplication
- Consider `coverage` (temporal, spatial, topical), `fundingInformation` and `dataCollectionReference`
- Decide whether referenced objects (e.g. `Universe`) are embedded or only referenced

## 5. Proof-of-concept endpoint

A minimal `/products` and `/products/{id}` endpoint that serves the examples and honours the Accept profile (issue 3), ideally generated from the SKG-IF OpenAPI spec. Any language is welcome. I'm interested in a .NET version, but Python, Java and others are fine too.

## 6. Check that plain SKG-IF clients are unaffected

Point an existing SKG-IF consumer, or a simple script that reads only SKG-IF terms, at the extended response and confirm its results are identical to the plain response.
