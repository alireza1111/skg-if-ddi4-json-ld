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
| `contexts/ddi4-extension.jsonld` | Extension context that adds `ddi_study` and scopes the DDI 4 context inside it ([published](https://alireza1111.github.io/skg-if-ddi4-json-ld/contexts/ddi4-extension.jsonld)) |
| `profiles/ddi4/0.1/` | The page the profile IRI resolves to ([published](https://alireza1111.github.io/skg-if-ddi4-json-ld/profiles/ddi4/0.1)) |
| `docs/delivery.md` | Delivery via a profile in the `Accept` header (issue #3) |
| `docs/study-properties.md` | Which DDI 4 study-level properties to carry, compared with the OSTrails mapping (issue #4) |
| `poc/dotnet/SkgIfDdi4.Api` | Proof-of-concept `/products` API in ASP.NET Core, with every request case in `products.http` (issue #5) |
| `tests/` | Automated checks with two JSON-LD processors (jsonld.js, dotNetRDF) and the [results](tests/README.md) (issues #1, #2, #6) |
| `ISSUES.md` | Starting issues, opened as GitHub issues #1–#6 |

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
  **property-scoped context** that first clears the SKG-IF terms (`null`) and then loads
  the DDI 4 context:

  ```json
  "ddi_study": {
    "@id": "skgddi:ddiStudy",
    "@context": [null, "https://docs.ddialliance.org/DDI-Lifecycle/dev/output/lifecycle40.context.jsonld"]
  }
  ```

  DDI terms then apply only inside that block, and SKG-IF terms are unchanged outside it.
  The `null` makes this work in processors that follow the JSON-LD 1.1 algorithm to the
  letter on remote contexts (dotNetRDF), not only in jsonld.js; see
  [w3c/json-ld-api#708](https://github.com/w3c/json-ld-api/issues/708) and
  [tests/README.md](tests/README.md).
- **Study-level properties used** (from the DDI 4.0 PR model): `urn`, `agency`, `id`,
  `version`, `citation/title`, `abstract`, `kindOfData`, `analysisUnit`,
  `universeReference` and `dataCollectionReference` (with its `…List` companion). The
  `StudyUnit` conforms to the DDI 4.0 PR SHACL shapes. Why these, and what to add next:
  [docs/study-properties.md](docs/study-properties.md).

## Delivery: profile in the Accept header

Following the discussion in #30, a client asks for the DDI 4 extension with a profile:

```
GET /products/{id}
Accept: application/ld+json; profile="https://alireza1111.github.io/skg-if-ddi4-json-ld/profiles/ddi4/0.1"
```

The same works with SKG-IF's own type, `application/vnd.skgif.ld+json; profile="…"`. The response then carries
the requested type with the profile in `Content-Type`. Without the
profile, or with an unknown one, the server returns plain SKG-IF; every response has
`Vary: Accept`. List responses (`/products`) carry `ddi_study` on every product. Details:
[docs/delivery.md](docs/delivery.md).

Try it: `dotnet run --project poc/dotnet/SkgIfDdi4.Api --urls http://localhost:5080`,
then send the requests in [`products.http`](poc/dotnet/SkgIfDdi4.Api/products.http).

## Open questions

1. `ddi_study` maps to a placeholder IRI in this repo's namespace, and the profile IRI is
   on GitHub Pages. Should both move to stable IRIs (e.g. w3id.org)?
2. The DDI 4 context URL is the public review (`dev/`) one. Pin a copy, or follow the
   final release when it is published?
3. Should W3C *Content Negotiation by Profile* (`Accept-Profile`) be supported next to
   the `Accept` profile parameter?

Answered: processor behaviour (two processors agree, with the `null` fix), the profile IRI
and list responses ([delivery.md](docs/delivery.md)), and the choice of properties
([study-properties.md](docs/study-properties.md)).

## Status and caveats

- **Draft, working end to end:** published extension context and profile page, two
  processors passing the same checks, an RDF comparison showing the extended response
  contains every plain triple, SHACL conformance with the DDI 4.0 PR shapes, and a
  proof-of-concept API.
- The DDI 4 context is the **public review** version and may change before the final
  release.
- The examples use fictional data.

## References

- SKG-IF: https://skg-if.github.io
- SKG-IF OpenAPI spec: https://w3id.org/skg-if/api/skg-if-openapi.yaml
- OSTrails DDI mapping: https://docs.ostrails.eu/en/next/commons/skg/mappings/ddi.html
- CESSDA SKG-IF API: https://skg-if.cessda.eu/ ([source](https://github.com/cessda/cessda.cdc.skg-if.api))
- FSD SKG-IF API: https://api.fsd.tuni.fi/skg-if
- DDI Lifecycle 4.0 public review: https://github.com/ddialliance/ddimodel/releases/tag/v4.0-pr
- DDI Lifecycle 4.0 PR outputs (context, Turtle, SHACL, DCTAP): https://docs.ddialliance.org/DDI-Lifecycle/dev/output/
- JSON-LD remote contexts in property-scoped contexts: https://github.com/w3c/json-ld-api/issues/708
