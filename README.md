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
| `examples/product-skg-if-ddi4.jsonld` | The same response plus a `ddi_study` block: a DDI Lifecycle 4.0 `StudyUnit` |
| `contexts/ddi4-extension.jsonld` | Extension context that adds `ddi_study` and scopes the DDI 4 context inside it |
| `tests/` | Positive and negative JSON-LD test documents, and [validation results](tests/README.md) |
| `ISSUES.md` | Starting issues (also opened as GitHub issues) |

## How the extension works

```json
"@context": [
  "https://w3id.org/skg-if/context/1.1.0/skg-if.json",
  "https://w3id.org/skg-if/context/1.0.0/skg-if-api.json",
  "https://alireza1111.github.io/skg-if-ddi4-json-ld/contexts/ddi4-extension.jsonld"
]
```

- **DDI 4 context:** the extension uses the official DDI Lifecycle 4.0 public review
  JSON-LD context,
  [`lifecycle40.context.jsonld`](https://docs.ddialliance.org/DDI-Lifecycle/dev/output/lifecycle40.context.jsonld),
  from the [v4.0-pr release](https://github.com/ddialliance/ddimodel/releases/tag/v4.0-pr).
  Its namespace is `https://rdf-vocabulary.ddialliance.org/lifecycle#`.
- **Why it's scoped:** the SKG-IF context uses JSON-LD 1.1 with `"@protected": true`.
  The DDI 4 context also defines `description` and `name`, which are protected SKG-IF
  terms, so it **cannot be loaded next to SKG-IF at the top level**.
- **The solution:** the extension adds one new term, `ddi_study`, with a
  **property-scoped context** that loads the DDI 4 context. DDI terms then apply only
  inside that block. JSON-LD 1.1 allows a property-scoped context to override protected
  terms. **Confirmed with jsonld.js:** the scoped version expands cleanly, while the DDI
  context at the top level fails with "tried to redefine a protected term". See
  [tests/README.md](tests/README.md).
- **Study-level properties used** (from the DDI 4.0 PR model): `urn`, `agency`, `id`,
  `version`, `citation/title`, `abstract`, `kindOfData`, `analysisUnit` and
  `universeReference`.

## Delivery: profile in the Accept header

Following the discussion in #30, a client asks for the DDI 4 extension with a profile:

```
GET /products/{id}
Accept: application/ld+json; profile="<DDI 4 extension profile IRI>"
```

Without the profile, the server returns the plain SKG-IF response. The exact profile IRI
is still to be decided (issue 3).

## Open questions

1. Does the property-scoped context behave the same in processors other than
   jsonld.js (pyld, dotNetRDF, Titanium)?
2. Which profile IRI should signal the DDI 4 extension, and what do list responses
   (`/products`) return?
3. `ddi_study` maps to a placeholder IRI in this repo's namespace. Should it be a stable
   IRI (e.g. w3id.org), or an existing property?
4. Which study-level DDI 4 properties are worth carrying, given what the OSTrails
   DDI-C mapping already puts into SKG-IF?

## Status and caveats

- **Draft.** The extended example expands correctly in jsonld.js (JSON-LD Playground).
  Other processors and an RDF comparison with the plain response are still to do (issue 1).
- The DDI 4 context is the **public review** version and may change before the final
  release.
- The extension context URL above assumes GitHub Pages is enabled for this repo.

## References

- SKG-IF: https://skg-if.github.io
- OSTrails DDI mapping: https://docs.ostrails.eu/en/next/commons/skg/mappings/ddi.html
- CESSDA SKG-IF API: https://skg-if.cessda.eu/ ([source](https://github.com/cessda/cessda.cdc.skg-if.api))
- FSD SKG-IF API: https://api.fsd.tuni.fi/skg-if
- DDI Lifecycle 4.0 public review: https://github.com/ddialliance/ddimodel/releases/tag/v4.0-pr
- DDI Lifecycle 4.0 PR outputs (context, Turtle, SHACL, DCTAP): https://docs.ddialliance.org/DDI-Lifecycle/dev/output/
