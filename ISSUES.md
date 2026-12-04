# Starting issues

Opened as GitHub issues [#1](https://github.com/alireza1111/skg-if-ddi4-json-ld/issues/1) to [#6](https://github.com/alireza1111/skg-if-ddi4-json-ld/issues/6), [listed here](https://github.com/alireza1111/skg-if-ddi4-json-ld/issues). Section numbers match the issue numbers.

---

## 1. Validate the examples with a JSON-LD processor

Run both files in `examples/` through a JSON-LD 1.1 processor (e.g. the JSON-LD Playground, pyld, jsonld.js or dotNetRDF).

- [x] `product-skg-if-ddi4.jsonld` expands without a protected-term error, even though the DDI 4 context redefines `description` and `name` inside `ddi_study`
- [x] `ddi_study` expands to the intended IRI, and the terms inside it expand to `https://rdf-vocabulary.ddialliance.org/lifecycle#`
- [x] Compared as RDF (e.g. canonical N-Quads), the extended response contains **all** triples of the plain response, plus only the DDI triples (21 + 22 = 43; RDFC-1.0 in jsonld.js, subgraph check in dotNetRDF)
- [x] Optional: validate the `StudyUnit` against the DDI 4.0 PR SHACL shapes (`lifecycle40.shacl.ttl`) (pySHACL, `tests/shacl.py`)
- [x] Document the result (`tests/README.md`)
- [x] Repeat with at least one other processor (pyld, dotNetRDF or Titanium) (dotNetRDF, `tests/dotnet`)

## 2. Confirm the context pattern, and add a negative test

The SKG-IF context is `@protected`, and the DDI 4 context defines `description` and `name`, which SKG-IF also protects.

- [x] Loading the DDI 4 context at the top level fails, as a negative test (`tests/negative-top-level-ddi-context.jsonld`)
- [x] The property-scoped context on `ddi_study` works (`tests/positive-inline-extension.jsonld`)
- [x] Note any processor that behaves differently (dotNetRDF rejected a remote context in the scoped context; fixed with `[null, <DDI context>]`, see [w3c/json-ld-api#708](https://github.com/w3c/json-ld-api/issues/708))

## 3. Profile-based delivery in the Accept header

As suggested in #30, deliver the DDI 4 extension only when the client asks for it:

`Accept: application/ld+json; profile="<IRI>"`

- [x] Decide the profile IRI (the extension context URL, a w3id.org IRI, or something else): `https://alireza1111.github.io/skg-if-ddi4-json-ld/profiles/ddi4/0.1`, resolving to a profile page
- [x] Decide what `/products` list responses return with the profile: every product carries `ddi_study`; `meta` follows the SKG-IF OpenAPI `MetaSearch`
- [x] Response headers: `Content-Type` with the profile, plus `Vary: Accept` (and `Link: <profile>; rel="profile"`)
- [x] What happens with an unknown profile (fall back to plain SKG-IF?): yes, 200 with plain SKG-IF; see `docs/delivery.md`

## 4. Choose the study-level DDI 4 properties

The current example uses `citation/title`, `abstract`, `kindOfData`, `analysisUnit` and `universeReference` from the DDI 4.0 PR `StudyUnit`.

- [x] Compare with what the OSTrails DDI-C 2.5 mapping already puts into SKG-IF, to avoid duplication (`docs/study-properties.md`)
- [x] Consider `coverage` (temporal, spatial, topical), `fundingInformation` and `dataCollectionReference`: coverage next, funding stays in SKG-IF, data collection by reference (now in the example)
- [x] Decide whether referenced objects (e.g. `Universe`) are embedded or only referenced: small values embedded, identifiable DDI objects referenced

## 5. Proof-of-concept endpoint

A minimal `/products` and `/products/{id}` endpoint that serves the examples and honours the Accept profile (issue 3), ideally generated from the SKG-IF OpenAPI spec. Any language is welcome. I'm interested in a .NET version, but Python, Java and others are fine too.

- [x] .NET version: `poc/dotnet/SkgIfDdi4.Api`, with every request case in `products.http`
- [x] List `meta` and paging follow the SKG-IF OpenAPI 1.0.0 spec (`MetaSearch`); plain responses use `application/json` like the spec
- [ ] Generated from the OpenAPI spec: not done; the endpoint is hand-written (two routes) and checked against the spec by hand

## 6. Check that plain SKG-IF clients are unaffected

Point an existing SKG-IF consumer, or a simple script that reads only SKG-IF terms, at the extended response and confirm its results are identical to the plain response.

- [x] Plain JSON client: dropping `ddi_study` gives exactly the plain response (`tests/run.mjs`)
- [x] JSON-LD client using only the SKG-IF contexts: same compacted result, plus one `ddiStudy` key
- [x] RDF: the extended graph contains the whole plain graph (both processors)
