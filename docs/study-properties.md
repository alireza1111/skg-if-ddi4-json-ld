# Which DDI 4 study-level properties to carry (issue #4)

**Status: draft recommendation.**

## Principle

`ddi_study` should carry what **SKG-IF can't express, or loses**, not repeat what is already in the
SKG-IF part of the response. The reference for "already in SKG-IF" is the
[OSTrails DDI-C 2.5 → SKG-IF mapping](https://docs.ostrails.eu/en/next/commons/skg/mappings/ddi.html),
which CESSDA and FSD follow. The DDI 4 properties come from the `StudyUnit` shape in the
[DDI 4.0 public review DCTAP](https://docs.ddialliance.org/DDI-Lifecycle/dev/output/lifecycle40.dctap.csv).

## What the OSTrails mapping already puts into SKG-IF

| DDI 2.5 (`/codeBook/stdyDscr/...`) | SKG-IF product | Information lost |
|---|---|---|
| `citation/titlStmt/IDNo` | `identifiers` | |
| `citation/titlStmt/titl`, `parTitl` | `titles` | |
| `stdyInfo/abstract` | `abstracts` | |
| `citation/rspStmt/AuthEnty`, `othId`, `prodStmt/producer`, `method/dataColl/dataCollector` | `contributions` (+ affiliations) | |
| `stdyInfo/sumDscr/collDate`, `prodStmt/prodDate`, `distStmt/distDate` | `manifestations[].dates` | |
| `dataAccs/useStmt/conditions`, `restrctn` | `manifestations[].access_rights` | |
| `citation/prodStmt/grantNo` | `funding` (Grant) | |
| `othrStdyMat/relPubl`, `relMat`, `otherMat`, `serStmt` | related products | |
| `stdyInfo/subject/keyword`, `topcClas` | `topics` | |
| `sumDscr/anlyUnit`, `sumDscr/dataKind`, `method/dataColl/timeMeth`, `sampProc`, `collMode`, `resInstru` | `topics` (flattened) | **yes: their role.** A topic "Individual" no longer says it is the *unit of analysis*. |

**Not mapped at all:** universe, geographic coverage, temporal coverage (`timePrd`, as opposed to
collection dates), and the study's methodology beyond the flattened topics.

## Recommendation

| DDI 4 `StudyUnit` property | Carry? | Why |
|---|---|---|
| `urn`, `agency`, `id`, `version` | **yes (required)** | Required by DDI 4; they identify the study in DDI terms and let a client fetch the full DDI metadata. |
| `analysisUnit`, `kindOfData` | **yes** | In SKG-IF they become anonymous topics. In DDI 4 they keep their role, and `controlledVocabularyUri` can point at the DDI Alliance controlled vocabularies. |
| `universeReference` | **yes, by reference** | Not in SKG-IF at all. |
| `coverage` (temporal, spatial, topical) | **yes, next** | Not in SKG-IF at all (only collection dates are). Most useful addition for discovery. Its parts are identifiable DDI objects, so it is the biggest block to model; left for a follow-up. |
| `citation/title`, `abstract` | **optional** | Duplicates `titles`/`abstracts`, but keeps the `StudyUnit` self-contained for DDI clients. Kept in the example, minimal. |
| `fundingInformation` | **no** | SKG-IF `funding` (Grant entities) already covers it, linked rather than embedded. |
| `dataCollectionReference` | **reference only** | A full `DataCollection` is large (methodology, instruments). A reference lets DDI clients fetch it without bloating every product response. |
| `purpose`, `typeOfStudyUnit`, `embargo` | **optional** | Not in SKG-IF; small; include when the repository has them. |
| Everything else (`logicalProductReference`, `physicalInstanceReference`, `studyBudget`, ...) | **no** | Variable- and file-level detail belongs in full DDI, not in an SKG-IF product response. |

## Embedded or referenced?

- **Embed** small, study-specific values: `citation`, `abstract`, `analysisUnit`, `kindOfData`, `coverage`.
- **Reference** (IRI or URN) identifiable DDI objects that are large or shared between studies:
  `Universe`, `DataCollection`, `Population`, `Agent`.

This keeps product responses small, and list responses (`/products`, where every product carries
`ddi_study`, see [delivery.md](delivery.md)) bounded.

## Current example

[`examples/product-skg-if-ddi4.jsonld`](../examples/product-skg-if-ddi4.jsonld) carries `urn`, `agency`, `id`,
`version`, `citation/title`, `abstract`, `kindOfData`, `analysisUnit`, `universeReference` and
`dataCollectionReference`, which matches the rows above except `coverage`. The tests check that every term used
is defined in the DDI 4 context, and that the `StudyUnit` conforms to the DDI 4.0 PR SHACL shapes
([tests/README.md](../tests/README.md)).

Two modelling rules from those shapes apply to anything added later:

- nested objects carry their DDI type (`"@type": "CitationType"`, `"KindOfDataType"`, `"CodeValueType"`, …);
- an ordered property such as `dataCollectionReference` is accompanied by its `…List` companion with the same
  members (`"dataCollectionReferenceList": [...]`, an RDF list in the DDI 4 context).
