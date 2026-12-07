# Design

## Context

Catalog classification already stores a pending draft on `ProductCatalogClassification` (piece type plus material and stone label JSON, and a single chain and thread label) and publishes by creating `ProductComponent` rows at accept time. `ProductComponent.Kind` is `Material`, `Piedra`, `Cadena`, or `Hilo`, but the master screen does not show it. Description uniqueness already includes inactive rows and rejects them. See proposal.md for why this changes.

List endpoints stay at 50 rows per page. The catalog has on the order of 500 products.

## Goals / Non-Goals

**Goals:**

- Review and accept speak in component ids.
- Analysis guarantees an active component id before the draft is pending.
- Accept adds and removes only the four classification kinds.
- The master screen can set `Kind`, including `Otros`.
- «Seleccionar todos los filtrados» reuses the existing catalog query.

**Non-Goals:**

- A new catalog query API.
- Changing page size, the edit-page button, or the Kind of an existing Perla master.
- Hiding Cadena or Hilo when the piece type disallows them. The server still rejects that combination.

## Decisions

### D1 — Draft stores component ids

`MaterialsJson` and `StonesJson` become JSON arrays of component ids. Replace `ChainTerm` and `ThreadTerm` with `ChainComponentIdsJson` and `ThreadComponentIdsJson` (JSON arrays of ids). The review payload returns `{ id, description, origin }` where `origin` is `assigned` or `suggested`. Description is read from the master at read time.

Accept body:

- `jewelryPieceTypeId`
- `materialIds`, `stoneIds`, `chainIds`, `threadIds`

A legacy draft whose JSON values are not ids is rewritten once on read: each label is resolved with the same create-or-reactivate rule as analysis, then the draft stores ids. A string accept body returns 400.

**Alternative:** Keep labels on the draft and resolve at accept. Rejected: the picker would still need ids, and a label can collide with a component of another kind.

### D2 — Masters are ensured during analyze

In the same transaction as the draft update, for each proposed canonical term:

1. Case-insensitive description match with the same kind, active: reuse.
2. Same description and kind, inactive: set `IsActive` and reuse.
3. No row: insert active, null prices, that kind, canonical description.
4. Same description, different kind: fail that product only. Do not insert. Do not change the other row’s kind.

Reject does not delete masters created in step 3.

**Alternative:** Create on accept. Rejected: the tag would not be a real component until publish.

### D3 — Accept diffs assignments by kind

Load the product’s assignments with each component’s kind. For Material, Piedra, Cadena, and Hilo, delete rows whose id is not in the matching id list, and insert missing rows with quantity 1 and the master’s cost and sale price, or 0 when null. Leave every other assignment, and leave quantity and prices on rows that stay. Piece-type eligibility still applies to Cadena and Hilo (collar is no longer an eligible code; colgante remains).

### D4 — Piece types stay in the lookup

The vocabulary API returns only anillo, pendientes, colgante, pulsera, tobillera, cadena, gemelos, and llavero. Rows for collar, broche, diadema, and cinturon stay so an old product can still display Broche, Diadema, or Cinturón. A migration sets any product pointing at collar to colgante. Synonyms `collar` and `gargantilla` map to colgante. `perla` is removed from material terms only. Stone synonyms `pearl` and `perlas` stay.

**Alternative:** Delete the four piece-type rows. Rejected: Broche, Diadema, and Cinturón must remain displayable.

### D5 — Kind Otros and create-to-reactivate

Add `ProductComponentKind.Otros = 5`. Do not renumber existing values. The master table gains a Kind column. The create and edit dialogs use a required select: Material, Piedra, Cadena, Hilo, Otros.

`ProductComponentService.CreateAsync`: active description match throws «La descripción ya existe». Inactive match updates that row’s `IsActive`, `Kind`, and prices and returns it. Update still throws when the new description belongs to a different id, active or inactive.

Component search for the review picker accepts a kind and returns active matches only. Assignment autocomplete stays unfiltered by kind when the caller omits it.

### D6 — Select all filtered products by paging

The catalog grid stays at 50 rows. «Seleccionar todos los filtrados» repeats the current catalog query, page by page, and collects ids in the current sort. It stops at 5000 ids. If the filter has more than 5000 matches, the UI selects the first 5000 and says so. «Empezar clasificación» posts that id list once. `AnalyzeClassificationBatchRequest.MaxBatchSize` becomes 5000. The AI enrich batch cap stays 50.

### D7 — Tag colors

Assigned tags use the secondary badge. Suggested tags, including ones the reviewer adds from search, use the primary badge. The description paragraph is removed from the review card.

## Sequence

```mermaid
sequenceDiagram
    participant Admin
    participant Web
    participant API
    participant DB
    Admin->>Web: Empezar clasificacion
    Web->>API: POST analyze (up to 5000 ids)
    API->>DB: Match or insert component by kind and description
    API->>DB: Upsert draft with component ids
    API-->>Web: analyzed, skipped, failed
    Admin->>Web: Open review
    Web->>API: GET queue
    API->>DB: Draft ids plus current assignments
    API-->>Web: Tags with origin assigned or suggested
    Admin->>Web: Aceptar y publicar
    Web->>API: POST accept (ids by kind)
    API->>DB: Insert missing and delete cleared kinds
    API-->>Web: Product piece type updated
```

## Risks / Trade-offs

- [A material master named Perla blocks a stone proposal for Perla] → That product fails analyze with the existing different-kind error. Kind is not rewritten.
- [Reject leaves a master with null prices] → It stays active and can be deactivated in the master screen.
- [Accept can remove a classification component and change the product cost] → The reviewer clears the tag on purpose. Otros rows and override prices on kept rows stay.
- [One synchronous request of 5000 products can run long] → The live catalog is about 500 products. The cap is 5000 so one click covers a full filter without a second button.
- [Select-all issues several paged reads] → No new list endpoint, and each page stays within the 50-row rule.

## Migration Plan

1. Ship an EF migration that adds `Otros`, swaps chain and thread columns to id JSON, points collar products at colgante, and updates vocabulary seeds (drop material `perla`, retarget collar synonyms).
2. Deploy API and frontend together. Old string accept bodies are rejected.
3. Pending drafts convert from labels to ids on the next queue read.
4. Rollback of the app does not restore collar on products already moved to colgante. Restoring that pointer needs a data fix.

## Open Questions

None.
