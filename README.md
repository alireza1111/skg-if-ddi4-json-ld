# SKG-IF products with optional DDI 4 JSON-LD

An EDDI 2026 hackathon experiment for the challenge
[Implement SKG-IF for a data repository](https://github.com/orgs/ddi-developers/discussions/30).

**The idea:** SKG-IF responses are JSON-LD. An extended JSON-LD context could let the
same SKG-IF *products* response optionally carry full study-level metadata in DDI 4,
next to the required SKG-IF properties. Plain SKG-IF clients keep working as before.
DDI-aware clients get richer metadata through a standardised API.

> I'm taking part remotely and asynchronously, so issues, comments and pull requests
> are the best way to reach me. Everyone is welcome, on site or remote. Pick any issue
> or split the work however suits you.

## What's here

| Path | What it is |
|---|---|
| `examples/product-skg-if.jsonld` | A plain SKG-IF product response, modelled on the structure the CESSDA SKG-IF API returns (fictional data) |
| `examples/product-skg-if-ddi4.jsonld` | The same response plus a `ddi_study` block in DDI 4 |
| `contexts/ddi4-extension.jsonld` | Draft extension context that maps `ddi_study` and the DDI 4 terms inside it |
| `ISSUES.md` | Starting issues (also opened as GitHub issues) |

## How the extension works (draft)

```json
"@context": [
  "https://w3id.org/skg-if/context/1.1.0/skg-if.json",
  "https://w3id.org/skg-if/context/1.0.0/skg-if-api.json",
  "https://alireza1111.github.io/skg-if-ddi4-json-ld/contexts/ddi4-extension.jsonld"
]
```

- The SKG-IF context uses JSON-LD 1.1 with `"@protected": true`. An extension **cannot
  redefine** any SKG-IF term, such as `titles` or `description`. It can only add new terms.
- The extension adds a single new term, `ddi_study`. It has a **property-scoped context**
  that sets `@vocab` to the DDI Lifecycle RDF namespace, so DDI terms are interpreted as
  DDI only inside that block.
- SKG-IF terms are snake_case (`titles`, `manifestations`) and DDI 4 terms are PascalCase
  (`Abstract`, `Label`), so the two vocabularies are unlikely to clash in practice.

## Open questions

1. **Context combination:** is a property-scoped context the right pattern? Do
   protected SKG-IF terms still apply inside `ddi_study`, and is that what we want?
2. **Delivery:** should DDI 4 always be included, or only on request (a query parameter
   such as `?profile=ddi4`, or `Accept: application/ld+json; profile="..."`)?
3. **DDI 4 as JSON-LD:** the DDI 4.0 beta 2 examples in
   [ddi-developers/docs](https://ddi-developers.github.io/docs/examples/ddi-l/) are
   plain JSON and Turtle, not JSON-LD. Which namespace and class/property names should
   the context use?
4. **The linking property:** `ddi_study` currently maps to a placeholder IRI in this
   repo's namespace. Should it be a stable IRI (e.g. w3id.org), or an existing property?

## Status and caveats

- **Draft.** The examples are valid JSON, but haven't yet been checked with a JSON-LD
  processor. That's issue 1.
- The DDI 4 class and property names in the example (`StudyUnit`, `Abstract`,
  `KindOfData`, `Universe`, `AnalysisUnit`) are illustrative and need checking against
  the DDI 4 model.
- The DDI namespace `http://rdf-vocabulary.ddialliance.org/lifecycle#` is taken from the
  DDI 4.0 beta 2 Turtle example, which writes it with a doubled `##`, and needs confirming.
- The context URL above assumes GitHub Pages is enabled for this repo.

## References

- SKG-IF: https://skg-if.github.io
- OSTrails DDI mapping: https://docs.ostrails.eu/en/next/commons/skg/mappings/ddi.html
- CESSDA SKG-IF API: https://skg-if.cessda.eu/ ([source](https://github.com/cessda/cessda.cdc.skg-if.api))
- FSD SKG-IF API: https://api.fsd.tuni.fi/skg-if
- DDI Lifecycle 4 examples: https://ddi-developers.github.io/docs/examples/ddi-l/
