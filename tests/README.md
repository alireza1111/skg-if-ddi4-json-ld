# Validation results

Two JSON-LD 1.1 processors check the examples automatically:

| Suite | Processor | Run |
|---|---|---|
| [`run.mjs`](run.mjs) | jsonld.js 9 (Node) | `cd tests && npm install && npm test` |
| [`dotnet/`](dotnet/Program.cs) | dotNetRDF 3.5 (.NET 10) | `dotnet run --project tests/dotnet` |
| [`shacl.py`](shacl.py) | pySHACL 0.40, against the DDI 4.0 PR shapes | `pip install pyshacl`, then in `tests`: `node run.mjs --write-nt extended.nt` and `python shacl.py extended.nt` |

Both fetch the SKG-IF and DDI 4.0 public review contexts over the network, and read this repo's
extension context from the working copy, so local edits are tested before they reach GitHub Pages.

## Results (2026-12-04): all checks pass

| Check | Issue | jsonld.js | dotNetRDF |
|---|---|---|---|
| DDI 4 context at the top level is rejected (protected-term error) | #2 | ✓ | ✓ |
| The **real** example `examples/product-skg-if-ddi4.jsonld` expands / parses | #1 | ✓ | ✓ |
| `ddi_study` expands to `…/ns#ddiStudy`; everything inside it is in the DDI 4 namespace, typed `lifecycle:StudyUnit` | #1 | ✓ | ✓ |
| Every term used inside `ddi_study` is defined in the DDI 4 context (catches typos the DDI `@vocab` would hide) | #1 | ✓ | |
| Inside `ddi_study`, the protected terms `name`/`description` take their DDI 4 meaning; outside, SKG-IF (`foaf:name`) | #1 | ✓ | |
| RDF: extended = all plain triples + only DDI 4 triples (21 + 22 = 43), compared canonically (RDFC-1.0) / as subgraph | #1 | ✓ | ✓ |
| SHACL: the `StudyUnit` conforms to the DDI 4.0 public review shapes (pySHACL, on the jsonld.js RDF) | #1 | ✓ | |
| Plain JSON client: dropping `ddi_study` gives exactly the plain response | #6 | ✓ | |
| JSON-LD client using only the SKG-IF contexts: same compacted result, plus one `ddiStudy` key | #6 | ✓ | |

A mutation check (changing one SKG-IF value in the extended example) makes the RDF and #6 checks fail, as it should.

The JSON-LD Playground (jsonld.js) gave the same results by hand on 2026-12-03:
`negative-top-level-ddi-context.jsonld` fails with "tried to redefine a protected term", and
`positive-inline-extension.jsonld` (the extended example with the extension context inlined) expands cleanly.

## Findings

### 1. Processors differ on remote contexts in a property-scoped context

The first version of the extension loaded the DDI 4 context as a URL in `ddi_study`'s scoped context:

```json
"ddi_study": { "@id": "skgddi:ddiStudy", "@context": "https://docs.ddialliance.org/…/lifecycle40.context.jsonld" }
```

- **jsonld.js** accepts it.
- **dotNetRDF** rejects it: `InvalidScopedContext`, caused by `ProtectedTermRedefinition` for `access`.

Both follow a reading of the spec. JSON-LD 1.1 says a property-scoped context can override protected terms,
but the Context Processing algorithm (4.1.2, step 5.2.6) does not pass the "override protected" flag on when it
loads a **remote** context. This is an open spec issue,
[w3c/json-ld-api#708](https://github.com/w3c/json-ld-api/issues/708). Working Group participants there describe it
as an omission in the algorithm, with a fix proposed for JSON-LD 1.2.

**Fix used here, which works in both processors:** start the scoped context with `null`.

```json
"ddi_study": {
  "@id": "skgddi:ddiStudy",
  "@context": [null, "https://docs.ddialliance.org/DDI-Lifecycle/dev/output/lifecycle40.context.jsonld"]
}
```

A property-scoped context may clear the active context (`null`) even when it has protected terms. After that,
nothing protected is left for the remote DDI 4 context to redefine. Inside `ddi_study` only DDI 4 terms apply,
which is what we want anyway.

### 2. Identifier scheme `"DOI"` is not an SKG-IF term

`identifiers[].scheme` is a vocabulary-typed term, and the SKG-IF context defines the schemes in lowercase
(`doi` → `datacite:doi`, also `orcid`, `ror`, `handle`, …). `"DOI"` matches nothing:
jsonld.js resolves it against `@base` (`https://example.org/skg-if/DOI`) and dotNetRDF drops the triple.
The examples now use `"doi"`. The CESSDA SKG-IF API currently returns `"DOI"`, so the same applies there.

### 3. What the DDI 4.0 SHACL shapes require beyond the DCTAP

The first SHACL run failed. Two rules in `lifecycle40.shacl.ttl` are easy to miss when writing DDI 4 JSON-LD by hand:

- **Every node that uses DDI properties must declare its DDI type** ("A subject using a model predicate must
  declare a concrete model type"). Nested objects therefore need `@type`: `citation` → `CitationType`,
  `kindOfData` → `KindOfDataType`, `analysisUnit` → `CodeValueType`.
- **Ordered properties come in pairs.** For each of the 106 ordered properties (for a `StudyUnit`:
  `dataCollectionReference`), the shapes require exactly one `…List` companion (`dataCollectionReferenceList`,
  an RDF list), and `sh:equals` requires its members to equal the values of the plain property. The list may
  be empty but must be present, even though `dataCollectionReference` itself is optional in the DCTAP.

The example now follows both rules and conforms. The second rule may be worth raising in the DDI 4.0 public review.

dotNetRDF's SHACL validator could not be used here: it overflows the stack on the DDI 4 shapes (about 110,000 lines).

## Not yet tested

- Other processors (pyld, Titanium, rdflib).
