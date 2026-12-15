# Design

## Context

See proposal.md for why. Create and edit already share `PointOfSaleFormDialog` on the list page. The list is an admin route at `/points-of-sale`. `pointOfSaleService.getPointOfSale`, `createPointOfSale`, and `updatePointOfSale` already exist. Kind is stored as an int (`Cadena` = 3, `Hilo` = 4) and the API sends that int. Display strings live in `PRODUCT_COMPONENT_KIND_LABEL` and in `FindingAssociation.KindLabel`. The sale empty choice lives in `finding-price.ts` (`Sin cadena`, `Sin hilo`, `Sin aros`). Review field titles are hardcoded in `classification-review.tsx`. The inventory subtitle and search placeholder are hardcoded in `inventory/components.tsx`.

## Goals / Non-Goals

**Goals:**

- One full-page form for create and edit, still admin-only, still the same payload.
- One display string per kind, used by every screen and by the no-default error.

**Non-Goals:**

- A new endpoint, a migration, or a change to `KindForPiece`.
- Hiding review fields. Accept still receives every kind the screen shows.

## Decisions

### Dedicated pages, same form body

Extract the dialog body into a page component used by `/points-of-sale/new` and `/points-of-sale/:id/edit`. Register both under the existing admin route group, with the static `new` segment beside the list route. Edit loads with `getPointOfSale`. A missing id shows an error and a link back to the list, and does not submit. Save and cancel both return to `/points-of-sale`. Create still omits the active switch and still sends the code. Edit still disables the code and does not send it.

The list's Editar and Nuevo Punto de Venta navigate. Asignar Operadores, Métodos de Pago, and Comisiones stay dialogs on the list.

Alternative considered: keep the dialog and make it scroll inside the viewport. Rejected because the requested outcome is a page, and the form already matches the product edit page pattern.

```mermaid
sequenceDiagram
    participant Admin
    participant List as /points-of-sale
    participant Form as /points-of-sale/:id/edit
    participant API as Point of sale API
    Admin->>List: Editar
    List->>Form: navigate with id
    Form->>API: GET point of sale
    API-->>Form: name, code, flags
    Admin->>Form: save
    Form->>API: PUT without code
    API-->>Form: updated point of sale
    Form->>List: navigate
```

### Flag copy is presentation

The switches stay bound to `allowAdminSale`, `allowComponentSelection`, and `allowManualPriceEdit`. Only the title and help text change, to the sentences in the point-of-sale-management delta. No client or server rule changes.

### One label map, enum unchanged

`PRODUCT_COMPONENT_KIND_LABEL` becomes the only frontend source for kind names:

| Stored kind | Label |
|---|---|
| Cadena (3) | Fornitura de colgante |
| Hilo (4) | Fornitura de pulsera/tobillera |
| Aros (6) | Aros |
| Material, Piedra, Otros | unchanged |

Review titles, the master kind column and select, and the inventory subtitle and placeholder read that map. `finding-price.ts` empty choices become «Sin fornitura de colgante», «Sin fornitura de pulsera/tobillera», and «Sin aros». `FindingAssociation.KindLabel` returns the same Cadena and Hilo sentences so sale and transfer errors stay aligned with the screen. `KindForPiece` is unchanged.

Alternative considered: rename the enum members. Rejected. The wire value is the integer, the rest of the enum is Spanish, and `BraceletStrand` leaves out tobillera.

Piece type `cadena`, material term `hilo`, and each component's `Description` stay as stored. The material vocabulary and the piece-type vocabulary are not the kind label.

### Docs follow the labels, not a new story

Update the existing historias named in the proposal and add a display-label note next to the Kind row in `Documentos/modelo-de-datos.md`. Do not add a historia or change `epicas.md` links.

## Risks / Trade-offs

- [Review still shows Cadena on an anillo] → Accepted. Hiding it would make accept delete those assignments. The new titles are the clarification.
- [«Fornitura de pulsera/tobillera» is long for a select and a table column] → Accepted. It is the agreed name. The master description limit of 35 characters does not apply to the kind label.
- [Sale and transfer specs quote the old error] → The deltas change only that sentence. Tests that assert the old sentence must follow `KindLabel`.
- [E2E selects «Sin cadena»] → `sale-component-selection.spec.ts` must select «Sin fornitura de colgante».

## Migration Plan

No data migration and no API change. Deploy frontend and backend together so the error sentence and the screens change in one release. Rollback is a revert of those label strings and the two routes.

## Open Questions

None.
