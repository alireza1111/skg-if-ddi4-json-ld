---
title: "SKG-IF + DDI 4 profile, version 0.1"
---

# SKG-IF + DDI 4 profile, version 0.1

**Profile IRI:** `https://alireza1111.github.io/skg-if-ddi4-json-ld/profiles/ddi4/0.1`

**Status:** draft, made for the [EDDI 2026 hackathon](https://github.com/orgs/ddi-developers/discussions/30).
It builds on the DDI Lifecycle 4.0 **public review** context, which may change before the final release.

## What a client gets

A client that sends

```
Accept: application/ld+json; profile="https://alireza1111.github.io/skg-if-ddi4-json-ld/profiles/ddi4/0.1"
```

(or the same profile on SKG-IF's own type, `application/vnd.skgif.ld+json`) to an SKG-IF `/products` or `/products/{id}` endpoint receives the normal SKG-IF response, plus:

1. the extension context
   [`contexts/ddi4-extension.jsonld`](https://alireza1111.github.io/skg-if-ddi4-json-ld/contexts/ddi4-extension.jsonld)
   in the top-level `@context`, and
2. on each product, a `ddi_study` property holding a DDI Lifecycle 4.0 `StudyUnit`.

Inside `ddi_study`, the
[DDI 4.0 public review context](https://docs.ddialliance.org/DDI-Lifecycle/dev/output/lifecycle40.context.jsonld)
applies (namespace `https://rdf-vocabulary.ddialliance.org/lifecycle#`). Outside it, every SKG-IF term keeps its
SKG-IF meaning. A client that ignores `ddi_study` sees exactly the plain SKG-IF response.

The server confirms the profile in the response:

```
Content-Type: application/ld+json; profile="https://alireza1111.github.io/skg-if-ddi4-json-ld/profiles/ddi4/0.1"
Link: <https://alireza1111.github.io/skg-if-ddi4-json-ld/profiles/ddi4/0.1>; rel="profile"
Vary: Accept
```

Without the profile, or with an unknown one, the server returns plain SKG-IF.

## Requirements on a conforming response

- It is a valid SKG-IF response. Removing `ddi_study` (and the extension context) leaves a valid plain SKG-IF response.
- Each `ddi_study` value has `"@type": "StudyUnit"` and the required DDI 4 identification properties
  `urn`, `agency`, `id` and `version`.
- Other properties come from the DDI 4.0 `StudyUnit` (see the
  [DDI 4.0 public review DCTAP](https://docs.ddialliance.org/DDI-Lifecycle/dev/output/lifecycle40.dctap.csv)).
- The `ddi_study` content conforms to the
  [DDI 4.0 public review SHACL shapes](https://docs.ddialliance.org/DDI-Lifecycle/dev/output/lifecycle40.shacl.ttl).
  In practice: nested objects carry their DDI type, and ordered properties come with their `…List` companion.
- The extension context starts `ddi_study`'s scoped context with `null`, so the DDI 4 context loads in
  processors that follow the JSON-LD 1.1 algorithm literally
  ([w3c/json-ld-api#708](https://github.com/w3c/json-ld-api/issues/708)).

## More

- Delivery rules: [docs/delivery.md](https://github.com/alireza1111/skg-if-ddi4-json-ld/blob/main/docs/delivery.md)
- Example response: [examples/product-skg-if-ddi4.jsonld](https://github.com/alireza1111/skg-if-ddi4-json-ld/blob/main/examples/product-skg-if-ddi4.jsonld)
- Repository and discussion: [alireza1111/skg-if-ddi4-json-ld](https://github.com/alireza1111/skg-if-ddi4-json-ld)
