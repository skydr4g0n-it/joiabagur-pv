# Proposal

## Why

The point-of-sale create and edit form is a dialog that no longer fits the viewport, and its three switches describe behavior the sale and gift-card flows do not have. The component kinds Cadena and Hilo use the same words as a piece type and a material, so an administrator cannot tell the finding apart from the jewel.

## What Changes

- Move point-of-sale create and edit from the dialog on `/points-of-sale` to dedicated pages: `/points-of-sale/new` and `/points-of-sale/:id/edit`. Operator assignment, payment methods, and commission tiers stay as dialogs on the list.
- Replace the three switch titles and help texts with copy that matches the stored flags: administrator sale and gift-card availability, component choice at sale time, and manual price edit.
- Show kind Cadena as «Fornitura de colgante» and kind Hilo as «Fornitura de pulsera/tobillera» wherever the kind name is shown. Aros, Material, Piedra, and Otros keep their current labels. The classification review screen keeps every field visible for every piece type.
- Use those same two labels in the sale and transfer error that names the kind when several findings exist and none is the default, and in the sale empty-choice labels («Sin fornitura de colgante», «Sin fornitura de pulsera/tobillera», «Sin aros»).
- Update the existing user stories that still say Cadena or Hilo as the label the person reads (HU-EP8-001, HU-EP8-002, HU-EP8-005, HU-EP8-006, HU-EP8-007, HU-EP10-001, HU-EP10-009, HU-EP2-008, HU-EP3-006). No new historia. `Documentos/modelo-de-datos.md` keeps `Kind` values `Cadena` (3) and `Hilo` (4) and notes the display labels.

## Capabilities

### New Capabilities

- None.

### Modified Capabilities

- `point-of-sale-management`: Create and edit run on dedicated pages, and the three switches state what each flag does.
- `component-master`: The master screen shows the new kind labels. Stored kind values do not change.
- `frontend`: Review field titles, inventory subtitle, and the sale empty-choice labels use the new kind names. Review still shows every finding field.
- `catalog-classification-review`: The review field titles use the new kind names and stay visible for every piece type.
- `sales-management`: The no-default finding error names «Fornitura de colgante» instead of «Cadena». Which finding is chosen or decremented does not change.
- `inventory-management`: The same no-default error text changes on product transfer. Transfer rules do not change.

## Impact

- Frontend routes, the point-of-sale form, kind label map, classification review titles, component inventory copy, and sale empty-choice labels.
- `FindingAssociation` kind label used by sale and transfer errors. No API shape, enum value, or database change. `ProductComponent.Description` values stay as stored. Piece type `cadena` and material term `hilo` stay as stored.
- Playwright for the point-of-sale form and the sale empty choice; frontend unit tests that assert the old titles; the sale integration test that asserts the old error sentence.
- Existing historias listed above, and a display-label note in `Documentos/modelo-de-datos.md`.

## Out of scope

- Renaming the enum members `Cadena` and `Hilo` (including to `NeckStrand` and `BraceletStrand`).
- Hiding Cadena, Hilo, or Aros on the review screen according to piece type, or changing accept so a hidden kind is omitted or deleted.
- Changing which piece type decrements which kind at sale or transfer time, including tobillera and the piece type cadena.
- Renaming individual component descriptions such as «Cadena oro».
- Moving the operator, payment-method, or commission dialogs off the list page.
