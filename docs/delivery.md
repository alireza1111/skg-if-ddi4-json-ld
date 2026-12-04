# Delivery: DDI 4 extension via an Accept profile (issue #3)

**Status: draft proposal.** Implemented in the proof of concept in
[`poc/dotnet/SkgIfDdi4.Api`](../poc/dotnet/SkgIfDdi4.Api), with every case in
[`products.http`](../poc/dotnet/SkgIfDdi4.Api/products.http).

## Profile IRI

```
https://alireza1111.github.io/skg-if-ddi4-json-ld/profiles/ddi4/0.1
```

- **Separate from the context URL.** The profile names the response contract
  (SKG-IF plus a `ddi_study` block holding a DDI 4 `StudyUnit`). The extension
  context is how that is built, and can change without changing the profile.
- **Versioned.** `0.1` while the DDI 4.0 context is in public review.
- **Resolvable.** It should resolve to a page describing the profile once GitHub
  Pages is enabled. A w3id.org IRI can replace it later (see README, open question 3).

## Content negotiation

Follows the `profile` parameter of `application/ld+json` (JSON-LD 1.1, section 9:
a space-separated list of IRIs; unknown profiles are ignored).

| Request `Accept` | Status | Response | `Content-Type` |
|---|---|---|---|
| none, `*/*`, `application/*` | 200 | plain SKG-IF | `application/json` |
| `application/json` | 200 | plain SKG-IF | `application/json` |
| `application/ld+json` | 200 | plain SKG-IF | `application/ld+json` |
| `application/vnd.skgif.ld+json` | 200 | plain SKG-IF | `application/vnd.skgif.ld+json` |
| `application/vnd.skgif.ld+json; profile="<DDI profile>"` | 200 | SKG-IF + `ddi_study` | `application/vnd.skgif.ld+json; profile="<DDI profile>"` |
| `application/ld+json; profile="<DDI profile>"` | 200 | SKG-IF + `ddi_study` | `application/ld+json; profile="<DDI profile>"` |
| `application/ld+json; profile="<other> <DDI profile>"` | 200 | SKG-IF + `ddi_study` | as above |
| `application/ld+json; profile="<unknown>"` | 200 | plain SKG-IF (fallback) | `application/ld+json` |
| only types we can't produce (e.g. `text/html`) | 406 | `application/problem+json` | |

- **Plain responses keep `application/json` by default.** The SKG-IF OpenAPI spec declares
  `application/json`, and existing SKG-IF APIs (e.g. CESSDA) send it whatever the `Accept` header says.
  Plain SKG-IF is served as `application/ld+json` only when the client asks for that type.
- **SKG-IF media type.** The SKG-IF API docs define `application/vnd.skgif.ld+json` for
  [content negotiation](https://skg-if.github.io/api/#content-negotiation). The profile parameter works the
  same on it as on `application/ld+json`, and the response uses the type the client asked for.
- **q-values** are honoured: the highest-quality acceptable range wins. On a tie,
  a range with a profile wins over one without.
- **`Vary: Accept`** is sent on every response, including errors, so caches
  never serve one variant for the other.
- **`Link: <DDI profile>; rel="profile"`** (RFC 6906) is also sent on extended responses.

## List responses (`/products`)

With the profile, **every product in the page carries its `ddi_study` block**,
and the top-level `@context` includes the extension context. `meta` is the same
in both variants and follows `MetaSearch` in the
[SKG-IF OpenAPI spec 1.0.0](https://w3id.org/skg-if/api/skg-if-openapi.yaml):
`entity_type: search_result_page`, `prev_page`/`next_page`, and `part_of` with
`total_items`, `first_page` and `last_page`. Paging uses `page` and `page_size`
(default 10, max 100), which keeps the payload bounded.

Alternative considered: list pages stay plain, and only `/products/{id}` carries DDI.
That is smaller, but a client then needs one extra request per product, and the
profile would mean different things on different endpoints.

## Not covered (yet)

- W3C *Content Negotiation by Profile* (`Accept-Profile` / `Content-Profile`
  headers) and a `?profile=` query parameter for browser testing.
- `filter` (the proof of concept answers 422, as the OpenAPI spec allows for
  unimplemented filters) and `api_items` in `meta`.
