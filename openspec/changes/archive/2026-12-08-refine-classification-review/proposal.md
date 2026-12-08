# Proposal

## Why

Reviewers classify jewelry from a free-text form that shows an unlabeled description, offers piece types they do not use, and can type terms that are not real components. The catalog action also cannot select every product that matches the current filter, because analyze stops at 50 ids.

## What Changes

- Remove the description block from `/products/classification-review`. Keep the SKU and the link to the product sheet.
- Stop offering Collar, Cinturón, Diadema, and Broche in the piece-type select. Treat Collar and gargantilla as Colgante. Products already stored as Collar become Colgante. Products already stored as Broche, Diadema, or Cinturón keep that stored value; those types stay out of the select.
- Replace the materials, stones, chain, and thread text fields with tag pickers labeled Materiales, Piedras, Cadena, and Hilo. Each picker lists only active components of that `Kind`, including components the analysis just created. The reviewer cannot commit free text.
- Show components already assigned to the product and components suggested by the current analysis. Use two visual treatments: already assigned, and suggested but not yet assigned. A suggestion that is already assigned uses only the assigned treatment. A component the reviewer adds from search uses the suggested treatment.
- On accept, for Material, Piedra, Cadena, and Hilo, the product’s assignments of those kinds become the selected set: add missing rows and remove assignments of those kinds that the reviewer cleared. Leave quantity and prices of assignments that remain. Do not add, remove, or edit assignments whose kind is Otros.
- **BREAKING:** The review accept contract identifies components by id, not by typed vocabulary strings.
- **BREAKING:** Accept may delete assignments of Material, Piedra, Cadena, and Hilo. It still does not edit quantity or prices of assignments that stay.
- Analysis creates a missing component (canonical description, matching kind, null prices) before review so every tag has an id. If the reviewer rejects the draft, that master remains active. If the same description already exists inactive with the same kind, analysis reactivates it instead of inserting another row.
- Remove `perla` from the material vocabulary. It remains a stone term, including synonyms `pearl` and `perlas`. Do not change `Kind` on any existing master.
- Add `Otros` to `ProductComponent.Kind`. Keep Material, Piedra, Cadena, and Hilo. Show and edit `Kind` on the component master list and in the create/edit dialog.
- On manual create, compare the description case-insensitively against active and inactive masters. An active match still returns «La descripción ya existe». An inactive match reactivates that row and applies the kind and prices submitted on the form. Editing a description onto another existing row still rejects the duplicate.
- Rename the catalog selection entry to «Clasificación automática» and the run action to «Empezar clasificación». In selection mode, add «Seleccionar todos los filtrados», which selects every product matching the current search, classification filter, and inactive filter, including other pages. The product edit action stays «Analizar clasificación».
- **BREAKING:** One analyze request accepts up to 5000 product ids. The catalog grid stays paginated at 50 rows per page.

## Capabilities

### New Capabilities

- None.

### Modified Capabilities

- `catalog-classification-review`: Tag review by component id, two-state chips, description hidden, accept replaces the four classification kinds.
- `catalog-classification`: Piece-type set and synonyms, perla only as a stone, analyze batch size 5000, components created or reactivated during analyze.
- `component-master`: Kind visible and editable, value Otros, create reactivates an inactive description match.
- `component-assignment`: Classification accept may remove assignments of the four classification kinds and must leave Otros and surviving rows unchanged.
- `frontend`: Review labels and tag UI, catalog button copy, select-all-filtered, kind on the component master screen.
- `product-management`: Catalog action names and select-all-filtered behavior.

## Impact

- Review UI: `frontend/src/pages/products/classification-review.tsx`. Catalog actions: `frontend/src/pages/products/catalog.tsx`. Component master: `frontend/src/pages/products/components/`.
- Analyze and accept APIs, `ProductComponentKind`, vocabulary seed, and piece-type migration in the .NET API.
- `Documentos/modelo-de-datos.md` (`ProductComponent.Kind`, piece types) and `Documentos/Historias/HU-EP1-010.md` (same story; no new historia). `Documentos/epicas.md` already links HU-EP1-010.
- Out of scope: renaming Material to Metal; moving resina or cuero to Otros; changing Kind of an existing Perla master; an Otros box on the review screen; renaming the edit-page analyze button; LLM enrichment; raising the catalog page size above 50; deleting Broche, Diadema, or Cinturón lookup rows that products still reference.
