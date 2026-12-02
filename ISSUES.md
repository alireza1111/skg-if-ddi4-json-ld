# Starting issues

Copy each section into a GitHub issue (title = heading).

---

## 1. Validate the examples with a JSON-LD processor

Run both files in `examples/` through a JSON-LD 1.1 processor (e.g. the JSON-LD Playground, pyld, jsonld.js or dotNetRDF).

- [ ] `product-skg-if-ddi4.jsonld` expands without errors (no protected-term violations)
- [ ] `ddi_study` expands to the intended IRI, and the DDI terms inside it expand to the DDI namespace
- [ ] Compared as RDF (e.g. canonical N-Quads), the extended response contains **all** triples of the plain response, plus only the DDI triples
- [ ] Document the result in the README

## 2. Combine the SKG-IF and DDI 4 contexts without term collisions

The SKG-IF context is `@protected`. Decide and document the pattern:

- property-scoped context on `ddi_study` (current draft)
- prefix only (`ddi:Abstract`)
- type-scoped context on a DDI type

Include a negative test showing that redefining an SKG-IF term fails.

## 3. Decide how DDI 4 is delivered

Options:

- always included
- query parameter, e.g. `?profile=ddi4`
- content negotiation with `Accept: application/ld+json; profile="<IRI>"`

Consider list responses (`/products`) as well as single products, plus payload size and caching.

## 4. Draft the DDI 4 JSON-LD context and example

- Confirm the DDI Lifecycle 4 RDF namespace
- Check the class and property names used in the example against the DDI 4 model
- Pick a minimal set of study-level properties, e.g. abstract, kind of data, universe, analysis unit, temporal/spatial coverage
- Compare with what the OSTrails DDI-C 2.5 mapping already covers in SKG-IF, to avoid duplication

## 5. Proof-of-concept endpoint

A minimal `/products` and `/products/{id}` endpoint that serves the examples, ideally generated from the SKG-IF OpenAPI spec. Any language is welcome. I'm interested in a .NET version, but Python, Java and others are fine too.

## 6. Check that plain SKG-IF clients are unaffected

Point an existing SKG-IF consumer, or a simple script that reads only SKG-IF terms, at the extended response and confirm its results are identical to the plain response.
